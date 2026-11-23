using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

public sealed class VerifyEmailPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly Entry _email = UiTheme.Entry("name@example.com", keyboard: Keyboard.Email);
    private readonly Entry _code = UiTheme.Entry("Verification code");

    public VerifyEmailPage(IAuthenticationService authentication) : base("Verify email")
    {
        _authentication = authentication;

        Header("Account", "Verify your email", "Paste the confirmation code sent by CyberApp.");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("Email", _email));
        form.Children.Add(UiTheme.Field("Verification code", _code));
        form.Children.Add(UiTheme.Action("Verify email", VerifyAsync));
        Body.Children.Add(UiTheme.Card(form));
    }

    private async Task VerifyAsync()
    {
        if (string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_code.Text))
        {
            Banner.ShowError("Enter both the email address and the verification code.");
            return;
        }

        if (await RunAsync(() => _authentication.VerifyEmailAsync(new VerifyEmailRequest { Email = Clean(_email.Text), Code = Clean(_code.Text) })))
            Banner.ShowSuccess("Your email address has been verified. You can sign in now.");
    }
}
