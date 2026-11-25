using CyberApp.APIClient;
using CyberApp.APIClient.Clients;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.Services;

/// <summary>
/// Holds the signed-in user, stores the access/refresh tokens and enforces the inactivity timeout on the client
/// (the server enforces the same timeout independently). Activity = any API call or page navigation.
/// </summary>
public sealed class AuthenticationService : IAuthenticationService
{
    private readonly AuthControllerClient _authClient;
    private readonly ITokenStore _tokenStore;
    private List<string> _roles = [];
    private DateTime _lastActivityUtc = DateTime.UtcNow;
    private TimeSpan _timeout = TimeSpan.FromMinutes(15);
    private IDispatcherTimer? _timer;
    private bool _ending;

    public AuthenticationService(AuthControllerClient authClient, ITokenStore tokenStore)
    {
        _authClient = authClient;
        _tokenStore = tokenStore;
        BaseClient.RequestSent += NotifyActivity;
        // BaseClient raises this from a background thread (it uses ConfigureAwait(false)): hop to the UI thread first.
        BaseClient.SessionExpired += () => MainThread.BeginInvokeOnMainThread(
            () => _ = EndSessionAsync("Your session has expired. Please sign in again.", callServer: false));
    }

    public bool IsAuthenticated { get; private set; }
    public string? Username { get; private set; }
    public bool MustChangePassword { get; private set; }
    public string? EndReason { get; set; }
    public event Action? SessionEnded;

    public bool HasRole(string role) => _roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));

    public void NotifyActivity() => _lastActivityUtc = DateTime.UtcNow;

    public async Task RestoreSessionAsync()
    {
        if (IsAuthenticated || string.IsNullOrEmpty(await _tokenStore.GetRefreshTokenAsync()))
            return;

        try
        {
            var me = await _authClient.MeAsync();
            if (me is null)
            {
                await _tokenStore.ClearTokenAsync();
                return;
            }

            Apply(me.UserName, me.Roles, me.InactivityTimeoutMinutes, me.MustChangePassword);
        }
        catch (ApiException)
        {
            // The server rejected the session (and the refresh token): start from the login screen.
            await _tokenStore.ClearTokenAsync();
        }
        catch (Exception)
        {
            // API unreachable or any other problem: stay signed out, tokens are kept for the next start.
        }
    }

    public async Task<LoginResponseDto> SignInAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _authClient.LoginAsync(request, cancellationToken);
        if (!response.RequiresTwoFactor)
            await ApplyAsync(response);
        return response;
    }

    public async Task<LoginResponseDto> CompleteTwoFactorAsync(string twoFactorToken, string code, CancellationToken cancellationToken = default)
    {
        var response = await _authClient.LoginTwoFactorAsync(
            new TwoFactorLoginRequest { TwoFactorToken = twoFactorToken, Code = code }, cancellationToken);
        await ApplyAsync(response);
        return response;
    }

    public async Task RegisterAsync(SignUpRequest request, CancellationToken cancellationToken = default) =>
        await ApplyAsync(await _authClient.RegisterAsync(request, cancellationToken));

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default) =>
        _ = await _authClient.VerifyEmailAsync(request, cancellationToken);

    /// <summary>The server voids the old session on a password change and answers with a fresh one.</summary>
    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default) =>
        await ApplyAsync(await _authClient.ChangePasswordAsync(request, cancellationToken));

    public Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        _authClient.ForgotPasswordAsync(request, cancellationToken);

    public Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        _authClient.ResetPasswordAsync(request, cancellationToken);

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _authClient.LogoutAsync(cancellationToken);
        }
        catch (Exception)
        {
            // The local session is cleared even if the API cannot be reached.
        }
        finally
        {
            await ClearAsync();
        }
    }

    // ------------------------------------------------------------------ internals

    private async Task ApplyAsync(LoginResponseDto response)
    {
        await _tokenStore.SetTokensAsync(response.AccessToken, response.RefreshToken);
        Apply(response.UserName, response.Roles, response.InactivityTimeoutMinutes, response.MustChangePassword);
    }

    private void Apply(string userName, List<string> roles, int inactivityMinutes, bool mustChange)
    {
        Username = userName;
        _roles = roles;
        MustChangePassword = mustChange;
        IsAuthenticated = true;
        _ending = false;
        EndReason = null;
        _timeout = TimeSpan.FromMinutes(Math.Max(1, inactivityMinutes));
        NotifyActivity();
        StartTimer();
    }

    private void StartTimer()
    {
        _timer ??= CreateTimer();
        _timer?.Start();
    }

    private IDispatcherTimer? CreateTimer()
    {
        var timer = Application.Current?.Dispatcher.CreateTimer();
        if (timer is null)
            return null;

        timer.Interval = TimeSpan.FromSeconds(5);
        timer.Tick += (_, _) =>
        {
            if (IsAuthenticated && DateTime.UtcNow - _lastActivityUtc > _timeout)
                _ = EndSessionAsync($"You were signed out after {(int)_timeout.TotalMinutes} minute(s) of inactivity.", callServer: true);
        };
        return timer;
    }

    private async Task EndSessionAsync(string reason, bool callServer)
    {
        if (_ending || !IsAuthenticated)
            return;

        _ending = true;
        if (callServer)
        {
            try { await _authClient.LogoutAsync(); } catch (Exception) { /* the server voids it by itself anyway */ }
        }

        await ClearAsync();
        EndReason = reason;
        MainThread.BeginInvokeOnMainThread(() => SessionEnded?.Invoke());
    }

    private async Task ClearAsync()
    {
        _timer?.Stop();
        IsAuthenticated = false;
        MustChangePassword = false;
        Username = null;
        _roles = [];
        await _tokenStore.ClearTokenAsync();
    }
}
