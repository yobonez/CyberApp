using System.Net;
using System.Text;
using CyberApp.APIClient;
using CyberApp.APIClient.Clients;
using CyberApp.Shared.Requests;

namespace CyberApp.Tests.Unit;

/// <summary>The app's automatic "access token expired -> use the refresh token -> retry" behaviour.</summary>
public class BaseClientRefreshTests
{
    private sealed class MemoryTokenStore(string? access, string? refresh) : ITokenStore
    {
        public string? Access { get; private set; } = access;
        public string? Refresh { get; private set; } = refresh;

        public Task<string?> GetTokenAsync() => Task.FromResult(Access);
        public Task<string?> GetRefreshTokenAsync() => Task.FromResult(Refresh);

        public Task SetTokensAsync(string accessToken, string refreshToken)
        {
            Access = accessToken;
            Refresh = refreshToken;
            return Task.CompletedTask;
        }

        public Task ClearTokenAsync()
        {
            Access = Refresh = null;
            return Task.CompletedTask;
        }
    }

    private enum RefreshBehaviour { Succeed, Reject, NetworkError }

    /// <summary>Fake API: "/me" only accepts the refreshed access token; "/refresh" behaves as configured.</summary>
    private sealed class FakeApi(RefreshBehaviour refresh) : HttpMessageHandler
    {
        private int _refreshCalls;
        public int RefreshCalls => _refreshCalls;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(10, cancellationToken); // let parallel callers overlap
            var path = request.RequestUri!.AbsolutePath;

            if (path == "/api/Auth/refresh")
            {
                Interlocked.Increment(ref _refreshCalls);
                return refresh switch
                {
                    RefreshBehaviour.Succeed => Json(HttpStatusCode.OK, """{"accessToken":"new-access","refreshToken":"new-refresh","userName":"jan"}"""),
                    RefreshBehaviour.Reject => Json(HttpStatusCode.Unauthorized, """{"code":"auth.session_expired","detail":"The session has expired."}"""),
                    _ => throw new HttpRequestException("network down")
                };
            }

            if (path == "/api/Auth")
                return Json(HttpStatusCode.Unauthorized, """{"code":"auth.invalid_credentials","detail":"Login lub hasło niepoprawne"}""");

            return request.Headers.Authorization?.Parameter == "new-access"
                ? Json(HttpStatusCode.OK, """{"id":"1","userName":"jan","email":"jan@example.test","roles":["Reader"]}""")
                : Json(HttpStatusCode.Unauthorized, """{"code":"auth.token_expired","detail":"Authentication is required."}""");
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
            new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    private static (AuthControllerClient Client, MemoryTokenStore Store, FakeApi Api) Create(RefreshBehaviour behaviour)
    {
        var api = new FakeApi(behaviour);
        var store = new MemoryTokenStore("expired-access", "old-refresh");
        var client = new AuthControllerClient(new HttpClient(api) { BaseAddress = new Uri("https://api.test/") }, store);
        return (client, store, api);
    }

    [Fact]
    public async Task Expired_access_token_is_refreshed_once_and_the_call_is_retried()
    {
        var (client, store, api) = Create(RefreshBehaviour.Succeed);

        var me = await client.MeAsync();

        Assert.Equal("jan", me!.UserName);
        Assert.Equal(1, api.RefreshCalls);
        Assert.Equal("new-access", store.Access);
        Assert.Equal("new-refresh", store.Refresh);   // the rotated refresh token is kept
    }

    [Fact]
    public async Task Parallel_calls_with_an_expired_token_trigger_a_single_refresh()
    {
        var (client, _, api) = Create(RefreshBehaviour.Succeed);

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.MeAsync()));

        Assert.All(results, r => Assert.Equal("jan", r!.UserName));
        Assert.Equal(1, api.RefreshCalls);   // a second refresh would present a rotated token = "reuse" = logout
    }

    [Fact]
    public async Task Rejected_refresh_signs_the_user_out()
    {
        var (client, store, _) = Create(RefreshBehaviour.Reject);
        var raised = false;
        void OnExpired() => raised = true;
        BaseClient.SessionExpired += OnExpired;
        try
        {
            var exception = await Assert.ThrowsAsync<ApiException>(() => client.MeAsync());
            Assert.Equal("auth.session_expired", exception.Code);
            Assert.True(raised);
            Assert.Null(store.Access);
            Assert.Null(store.Refresh);
        }
        finally
        {
            BaseClient.SessionExpired -= OnExpired;
        }
    }

    [Fact]
    public async Task Network_error_during_refresh_keeps_the_user_signed_in()
    {
        var (client, store, _) = Create(RefreshBehaviour.NetworkError);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.MeAsync());

        Assert.Equal("expired-access", store.Access);
        Assert.Equal("old-refresh", store.Refresh);
    }

    [Fact]
    public async Task A_401_from_the_login_endpoint_means_wrong_credentials_not_refresh()
    {
        var (client, store, api) = Create(RefreshBehaviour.Succeed);

        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            client.LoginAsync(new LoginRequest { Email = "jan@example.test", Password = "wrong", TurnstileToken = "ok" }));

        Assert.Equal("auth.invalid_credentials", exception.Code);
        Assert.Equal(0, api.RefreshCalls);
        Assert.Equal("expired-access", store.Access);
    }
}
