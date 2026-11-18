# CyberApp API configuration

The API now verifies Turnstile responses for `POST /api/Auth` and `POST /api/Auth/register`.
Configure both Cloudflare keys before starting the API. Do not commit the secret key.

Using .NET user secrets from the `CyberApp.API` directory:

```bash
dotnet user-secrets set "Turnstile:SiteKey" "YOUR_CLOUDFLARE_SITE_KEY"
dotnet user-secrets set "Turnstile:SecretKey" "YOUR_CLOUDFLARE_SECRET_KEY"
```

Or use environment variables:

```text
Turnstile__SiteKey=YOUR_CLOUDFLARE_SITE_KEY
Turnstile__SecretKey=YOUR_CLOUDFLARE_SECRET_KEY
```

The anonymous challenge page is `GET /api/Static/turnstile`; it loads the widget initializer from
`GET /api/Static/turnstile-script`. The page is intended to be hosted in the MAUI app's WebView.

## MAUI API address

Update `CyberApp/Infrastructure/ApiSettings.cs` for a deployed API or a physical device. The current
Android default targets the Android emulator host (`10.0.2.2`) and the local ASP.NET Core HTTPS profile.
The app accepts the local development certificate only in Debug builds; release builds use normal
certificate validation.

The solution-level `README.md` documents the other required API settings and the current logging-only email service.
