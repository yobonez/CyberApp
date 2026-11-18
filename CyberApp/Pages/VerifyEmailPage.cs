using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

public sealed class VerifyEmailPage : ContentPage
{
    private readonly IAuthenticationService _authentication;
    private readonly Entry _email = UiTheme.Entry("Email address", keyboard: Keyboard.Email);
    private readonly Entry _code = UiTheme.Entry("Verification code");
    private readonly Label _status = UiTheme.StatusLabel();

    public VerifyEmailPage(IAuthenticationService authentication)
    {
        _authentication = authentication;
        var verify = new Button { Text = "Verify email", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        verify.Clicked += VerifyClicked;

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(_email);
        form.Children.Add(_code);
        form.Children.Add(_status);
        form.Children.Add(verify);

        var layout = UiTheme.PageLayout();
        layout.Children.Add(UiTheme.Heading("Verify your email"));
        layout.Children.Add(UiTheme.Caption("Paste the email confirmation code sent by CyberApp."));
        layout.Children.Add(UiTheme.Card(form));
        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Verify email";
    }

    private async void VerifyClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_code.Text))
        {
            _status.Text = "Enter both the email address and verification code.";
            return;
        }

        try
        {
            await _authentication.VerifyEmailAsync(new VerifyEmailRequest
            {
                Email = _email.Text.Trim(),
                Code = _code.Text
            });
            _status.TextColor = UiTheme.Primary;
            _status.Text = "Your email address has been verified. You can now sign in.";
        }
        catch (Exception exception)
        {
            _status.TextColor = UiTheme.Danger;
            _status.Text = exception.Message;
        }
    }
}
