using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

/// <summary>Administrator: list, create, edit (role / name), block, reset password / 2FA and delete users.</summary>
public sealed class AdminPage : FormPage
{
    private static readonly string[] Roles = ["Reader", "Redactor", "Administrator"];

    private readonly AdminControllerClient _admin;
    private readonly VerticalStackLayout _users = new() { Spacing = 10 };
    private readonly Entry _userName = UiTheme.Entry("user name");
    private readonly Entry _email = UiTheme.Entry("name@example.com", keyboard: Keyboard.Email);
    private readonly Picker _role = new() { Title = "Role", TextColor = UiTheme.Text, BackgroundColor = UiTheme.SurfaceAlt, TitleColor = UiTheme.Muted };

    public AdminPage(AdminControllerClient admin) : base("Users")
    {
        _admin = admin;
        _role.ItemsSource = Roles;
        _role.SelectedIndex = 0;

        Header("Administration", "Users", "Create accounts, change roles, block, reset passwords or delete users.");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.SectionTitle("New user"));
        form.Children.Add(UiTheme.Field("User name", _userName));
        form.Children.Add(UiTheme.Field("Email", _email));
        form.Children.Add(UiTheme.Field("Role", _role, "A one-time password (4 words, valid 24 h, usable once) is e-mailed. The user must choose their own password at first sign-in."));
        form.Children.Add(UiTheme.Action("Create user", CreateAsync));
        Body.Children.Add(UiTheme.Card(form));

        Body.Children.Add(UiTheme.SectionTitle("All users"));
        Body.Children.Add(_users);
        EnablePullToRefresh(LoadAsync);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var list = await _admin.GetUsersAsync();
            _users.Children.Clear();
            if (list.Count == 0)
                _users.Children.Add(UiTheme.Empty("No users."));
            foreach (var user in list)
                _users.Children.Add(CreateCard(user));
        });
    }

    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(_userName.Text) || string.IsNullOrWhiteSpace(_email.Text))
        {
            Banner.ShowError("Enter both a user name and an email address.");
            return;
        }

        await ActAsync(() => _admin.CreateUserAsync(new AdminCreateUserRequest
        {
            UserName = Clean(_userName.Text),
            Email = Clean(_email.Text),
            Role = Roles[Math.Max(0, _role.SelectedIndex)]
        }), "User created. The one-time password was sent by email.", () => { _userName.Text = _email.Text = string.Empty; });
    }

    private View CreateCard(AdminUserDto user)
    {
        var body = new VerticalStackLayout { Spacing = 8 };
        body.Children.Add(new Label { Text = user.UserName, TextColor = UiTheme.Text, FontSize = 17, FontAttributes = FontAttributes.Bold });
        body.Children.Add(UiTheme.Caption(user.Email));

        var badges = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        void AddBadge(string text, Color color) { var b = UiTheme.Badge(text, color); b.Margin = new Thickness(0, 0, 6, 6); badges.Children.Add(b); }
        AddBadge(user.Role.ToUpperInvariant(), UiTheme.Accent);
        if (user.IsSystemAccount) AddBadge("FIXED ADMIN", UiTheme.Primary);
        if (user.IsBlocked) AddBadge("BLOCKED", UiTheme.Danger);
        if (user.IsLockedOut) AddBadge("LOCKED (TOO MANY LOGINS)", UiTheme.Warning);
        if (user.TwoFactorEnabled) AddBadge("2FA", UiTheme.Success);
        if (user.MustChangePassword) AddBadge("MUST CHANGE PASSWORD", UiTheme.Warning);
        body.Children.Add(badges);

        var actions = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        void AddAction(string text, Func<Task> handler, UiTheme.ButtonKind kind = UiTheme.ButtonKind.Secondary)
        {
            var button = UiTheme.Action(text, handler, kind);
            button.HeightRequest = 36;
            button.FontSize = 12;
            button.Padding = new Thickness(12, 0);
            button.Margin = new Thickness(0, 0, 8, 8);
            actions.Children.Add(button);
        }

        if (!user.IsSystemAccount)
        {
            if (user.IsBlocked || user.IsLockedOut)
                AddAction("Unblock", () => ActAsync(() => _admin.UnblockUserAsync(user.Id), $"{user.UserName} unblocked."));
            if (!user.IsBlocked)
                AddAction("Block", () => ActAsync(() => _admin.BlockUserAsync(user.Id), $"{user.UserName} blocked and signed out."));
            AddAction("Change role", () => ChangeRoleAsync(user));
        }

        AddAction("Rename", () => RenameAsync(user));
        AddAction("Reset password", () => ActAsync(() => _admin.ResetPasswordAsync(user.Id), $"A new one-time password was e-mailed to {user.UserName}."));
        if (user.TwoFactorEnabled)
            AddAction("Reset 2FA", () => ActAsync(() => _admin.ResetTwoFactorAsync(user.Id), $"Two-factor authentication of {user.UserName} was reset."));
        if (!user.IsSystemAccount)
            AddAction("Delete", () => DeleteAsync(user), UiTheme.ButtonKind.Danger);

        body.Children.Add(actions);
        return UiTheme.Card(body);
    }

    private async Task ChangeRoleAsync(AdminUserDto user)
    {
        var role = await DisplayActionSheet($"Role of {user.UserName}", "Cancel", null, Roles);
        if (role is null || role == "Cancel" || role == user.Role)
            return;

        await ActAsync(() => _admin.UpdateUserAsync(user.Id, new AdminUpdateUserRequest { UserName = user.UserName, Email = user.Email, Role = role }),
            $"{user.UserName} is now {role}. Their sessions were signed out.");
    }

    private async Task RenameAsync(AdminUserDto user)
    {
        var name = await DisplayPromptAsync("Rename user", "New user name", "Save", "Cancel", initialValue: user.UserName, maxLength: 64);
        if (string.IsNullOrWhiteSpace(name) || name == user.UserName)
            return;

        await ActAsync(() => _admin.UpdateUserAsync(user.Id, new AdminUpdateUserRequest { UserName = name.Trim(), Email = user.Email, Role = user.Role }),
            "User renamed.");
    }

    private async Task DeleteAsync(AdminUserDto user)
    {
        if (await DisplayAlertAsync("Delete user", $"Delete {user.UserName}? Their articles and comments are deleted too. This cannot be undone.", "Delete", "Cancel"))
            await ActAsync(() => _admin.DeleteUserAsync(user.Id), $"{user.UserName} deleted.");
    }

    /// <summary>Runs an admin action, reloads the list and reports the outcome in the banner.</summary>
    private async Task ActAsync(Func<Task> action, string success, Action? onSuccess = null)
    {
        if (!await RunAsync(action))
            return;

        onSuccess?.Invoke();
        await LoadAsync();
        Banner.ShowSuccess(success);
    }
}