using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Pages;

public sealed class ForgotPasswordPage : ContentPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly Entry _email = UiTheme.Entry("Email address", keyboard: Keyboard.Email);
    private readonly Label _status = UiTheme.StatusLabel();

    public ForgotPasswordPage(IAuthenticationService authentication, IServiceProvider services)
    {
        _authentication = authentication;
        _services = services;
        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(_email);
        form.Children.Add(_status);
        var send = new Button { Text = "Send reset link", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        send.Clicked += SendClicked;
        form.Children.Add(send);
        var reset = new Button { Text = "I have a reset code", BackgroundColor = Colors.Transparent, TextColor = UiTheme.Primary };
        reset.Clicked += async (_, _) => await Navigation.PushAsync(_services.GetRequiredService<ResetPasswordPage>());
        form.Children.Add(reset);

        var layout = UiTheme.PageLayout();
        layout.Children.Add(UiTheme.Heading("Reset your password"));
        layout.Children.Add(UiTheme.Caption("Enter the email address associated with your account. If it exists, the API will send a password reset link."));
        layout.Children.Add(UiTheme.Card(form));
        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Forgot password";
    }

    private async void SendClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_email.Text))
        {
            _status.Text = "Enter your email address.";
            return;
        }

        try
        {
            await _authentication.ForgotPasswordAsync(new ForgotPasswordRequest { Email = _email.Text.Trim() });
            _status.TextColor = UiTheme.Primary;
            _status.Text = "If the account exists, a reset email has been sent.";
        }
        catch (Exception exception)
        {
            _status.TextColor = UiTheme.Danger;
            _status.Text = exception.Message;
        }
    }
}
