using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

public sealed class AdminPage : ContentPage
{
    private readonly AdminControllerClient _admin;
    private readonly VerticalStackLayout _users = new() { Spacing = 8 };
    private readonly Entry _username = UiTheme.Entry("Username");
    private readonly Entry _email = UiTheme.Entry("Email address", keyboard: Keyboard.Email);
    private readonly Picker _role = new() { Title = "New account role", TextColor = UiTheme.Text, BackgroundColor = UiTheme.SurfaceAlt };
    private readonly Label _status = UiTheme.StatusLabel();

    public AdminPage(AdminControllerClient admin)
    {
        _admin = admin;
        _role.Items.Add("Reader");
        _role.Items.Add("Redactor");
        _role.SelectedIndex = 0;

        var add = new Button { Text = "Create user", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        add.Clicked += AddUserClicked;
        var form = new VerticalStackLayout { Spacing = 10 };
        form.Children.Add(_username);
        form.Children.Add(_email);
        form.Children.Add(_role);
        form.Children.Add(add);

        var layout = UiTheme.PageLayout();
        layout.Children.Add(UiTheme.Heading("Administration"));
        layout.Children.Add(UiTheme.Caption("Manage reader and redactor accounts. Temporary passwords are delivered by email by the API."));
        layout.Children.Add(UiTheme.Card(form));
        layout.Children.Add(_status);
        layout.Children.Add(_users);

        var refresh = new RefreshView { Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background } };
        refresh.Refreshing += async (_, _) =>
        {
            await LoadUsersAsync();
            refresh.IsRefreshing = false;
        };
        Content = refresh;
        BackgroundColor = UiTheme.Background;
        Title = "Admin";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadUsersAsync();
    }

    private async Task LoadUsersAsync()
    {
        _users.Children.Clear();
        _status.Text = "Loading users…";
        try
        {
            var readers = await _admin.GetReadersAsync();
            var redactors = await _admin.GetRedactorsAsync();
            _status.Text = $"{readers.Count} readers · {redactors.Count} redactors";
            AddUserGroup("Readers", readers);
            AddUserGroup("Redactors", redactors);
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
            _status.TextColor = UiTheme.Danger;
        }
    }

    private void AddUserGroup(string heading, IEnumerable<UserDto> users)
    {
        _users.Children.Add(UiTheme.Heading(heading, 19));
        foreach (var user in users)
        {
            var userName = user.Username ?? "(no username)";
            _users.Children.Add(new Label
            {
                Text = $"{userName}  ·  {user.Email}",
                TextColor = UiTheme.Text,
                FontSize = 14,
                Padding = new Thickness(8, 6)
            });
        }
    }

    private async void AddUserClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_email.Text))
        {
            _status.Text = "Enter both username and email address.";
            return;
        }

        var request = new AddUserRequest { UserName = _username.Text.Trim(), Email = _email.Text.Trim() };
        try
        {
            if (_role.SelectedItem?.ToString() == "Redactor")
                await _admin.AddRedactorAsync(request);
            else
                await _admin.AddReaderAsync(request);

            _username.Text = string.Empty;
            _email.Text = string.Empty;
            _status.TextColor = UiTheme.Primary;
            _status.Text = "User created. The temporary password will be sent by email.";
            await LoadUsersAsync();
        }
        catch (Exception exception)
        {
            _status.TextColor = UiTheme.Danger;
            _status.Text = exception.Message;
        }
    }
}
