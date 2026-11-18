# CyberApp

CyberApp is split into an ASP.NET Core API, application/domain/infrastructure projects, a shared contracts project, a typed API-client library, and a .NET MAUI client.

## Projects

- `CyberApp.API` – HTTP endpoints, authentication/authorization, Turnstile challenge assets.
- `CyberApp.Application` – application services, contracts and options (the project file is `CyberApp.ApplicationService.csproj`).
- `CyberApp.Domain` – domain entities.
- `CyberApp.Infrastructure` – Entity Framework Core, Identity, repositories and persistence.
- `CyberApp.Shared` – API request and response contracts.
- `CyberApp.APIClient` – `BaseClient` plus auth, article, comment, admin and static controller clients.
- `CyberApp` – .NET MAUI app.

## API configuration

The API validates its configuration at startup. Supply the existing database, JWT and password-policy settings as well as the Cloudflare Turnstile keys. Use user secrets from the `CyberApp.API` directory; never commit the Turnstile secret or JWT signing key.

```bash
dotnet user-secrets set "Connection:DbVersion" "YOUR_MYSQL_SERVER_VERSION"
dotnet user-secrets set "Connection:DbCredentials" "YOUR_MYSQL_CONNECTION_STRING"
dotnet user-secrets set "PasswordValidation:BlockKeyboardSequences" "YOUR_EXISTING_PASSWORD_POLICY_VALUE"
dotnet user-secrets set "Jwt:Issuer" "YOUR_ISSUER"
dotnet user-secrets set "Jwt:Audience" "YOUR_AUDIENCE"
dotnet user-secrets set "Jwt:ExpirationInMinutes" "10"
dotnet user-secrets set "Jwt:SecretKey" "YOUR_RANDOM_SECRET_OF_AT_LEAST_64_CHARACTERS"
dotnet user-secrets set "Turnstile:SiteKey" "YOUR_CLOUDFLARE_SITE_KEY"
dotnet user-secrets set "Turnstile:SecretKey" "YOUR_CLOUDFLARE_SECRET_KEY"
```

`Jwt:ExpirationInMinutes` must be between 1 and 15. The API's `EmailService` is currently a logging implementation: verification and password-reset messages are written to the API logs, not delivered through SMTP. Connect a real mail provider before relying on email delivery in production.

Start the API with the HTTPS development profile:

```bash
dotnet run --project CyberApp.API --launch-profile https
```

The API applies pending migrations and seeds roles/users in Development. The Turnstile challenge page is `GET /api/Static/turnstile`; its configuration-aware initializer is served by `GET /api/Static/turnstile-script`. Login and registration submit a token that the API validates with Cloudflare Siteverify.

## MAUI client

The Android emulator default API URL is `https://10.0.2.2:7081/`. Change `CyberApp/Infrastructure/ApiSettings.cs` for a deployed API or a physical device. The MAUI project currently targets Android on Linux; iOS, Mac Catalyst and Windows targets are enabled when building on their corresponding host platforms.

Build the Android app on a machine with the .NET MAUI Android workload and Android SDK installed:

```bash
dotnet build CyberApp/CyberApp.csproj -f net10.0-android
```

The client includes login/registration with Turnstile, email verification and password recovery forms, an article feed/detail/comments flow, article drafting/editing for redactors, administrator user management, and account settings. Tokens are stored using MAUI SecureStorage and attached by `BaseClient` to authenticated API requests.

The API accepts its local development TLS certificate in MAUI Debug builds only. Release builds use standard certificate validation.
