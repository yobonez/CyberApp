using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

public sealed class ResetPasswordPage : ContentPage
{
    private readonly IAuthenticationService _authentication;
    private readonly Entry _email = UiTheme.Entry("Email address", keyboard: Keyboard.Email);
    private readonly Entry _code = UiTheme.Entry("Reset code");
    private readonly Entry _password = UiTheme.Entry("New password", password: true);
    private readonly Label _status = UiTheme.StatusLabel();

    public ResetPasswordPage(IAuthenticationService authentication)
    {
        _authentication = authentication;
        var submit = new Button { Text = "Set new password", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        submit.Clicked += ResetClicked;

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(_email);
        form.Children.Add(_code);
        form.Children.Add(_password);
        form.Children.Add(_status);
        form.Children.Add(submit);

        var layout = UiTheme.PageLayout();
        layout.Children.Add(UiTheme.Heading("Choose a new password"));
        layout.Children.Add(UiTheme.Caption("Enter the email address, reset token from the link and a new password."));
        layout.Children.Add(UiTheme.Card(form));
        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Reset password";
    }

    private async void ResetClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_code.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            _status.Text = "Complete all fields.";
            return;
        }

        try
        {
            await _authentication.ResetPasswordAsync(new ResetPasswordRequest
            {
                Email = _email.Text.Trim(),
                ResetCode = _code.Text,
                NewPassword = _password.Text
            });
            _status.TextColor = UiTheme.Primary;
            _status.Text = "Password reset successfully. Return to sign in.";
        }
        catch (Exception exception)
        {
            _status.TextColor = UiTheme.Danger;
            _status.Text = exception.Message;
        }
    }
}
