# CyberApp

ASP.NET Core API + .NET MAUI client for the three security exercises (identity, bot protection, audit/monitoring). Implemented for **variant 3**.

## Projects

- `CyberApp.API` – controllers, JWT + session validation, middleware, password validators.
- `CyberApp.Application` – services, options, interfaces (`CyberApp.ApplicationService.csproj`).
- `CyberApp.Domain` – entities. `CyberApp.Infrastructure` – EF Core/MySQL, Identity, repositories, **CSV audit log**, seeder.
- `CyberApp.Shared` – DTOs / requests / error codes. `CyberApp.APIClient` – typed HTTP client used by the app.
- `CyberApp` – MAUI app. `CyberApp.Tests` – unit + integration tests. `CyberApp.BotSimulator` – bot script for exercise 2.

## Variant 3 at a glance

| Area | Variant 3 requirement | Where |
|---|---|---|
| Password policy | min. 15 chars; no keyboard sequences / ascending runs (switchable by an API admin) | `API/PasswordValidators/AdvancedPasswordSequenceValidator.cs`, `SecuritySettings` |
| Roles | Administrator, Redactor, Reader | `Shared/Claims/RoleNames.cs` |
| One-time password | 4 random words (`koń-rower-zima-lampa`), valid 24 h, single use | `Application/Helpers/OneTimePasswordGenerator.cs`, `UserService.LoginAsync` |
| Log format | CSV file, SHA-1 of every row in its own column | `Infrastructure/Auditing/CsvAuditLogStore.cs` |
| Detection rule | login between 22:00 and 06:00 (+ ≥5 failed logins / 5 min) | `Application/Services/AlertService.cs` |
| Alert channel | message in the admin panel (+ Discord webhook) | `AdminAlertsController`, `DiscordWebhookService` |

## Where the exercise topics live

- **Login, lockout, bot field:** `Application/Services/UserService.cs` (`LoginAsync`), `Infrastructure/Services/LoginAttemptService.cs`.
- **Sessions, refresh tokens, inactivity timeout:** `Infrastructure/Services/SessionService.cs`, JWT events in `API/DependencyInjection.cs`.
- **Forced password change:** `API/Middleware/PasswordChangeEnforcementMiddleware.cs`, `UserService.ChangePasswordAsync`.
- **Password history / NIST bad passwords:** `API/PasswordValidators/PasswordHistoryValidator.cs`, `NistBadPasswordValidator.cs`, `Resources/bad-passwords.txt`.
- **TOTP 2FA:** `UserService` (2FA methods) + `Infrastructure/Services/IdentityService.cs` (ASP.NET Identity authenticator provider).
- **Honeytokens / Canarytokens:** `Application/Services/HoneytokenService.cs`, `API/Controllers/CanaryController.cs`, `Seeder`.
- **Audit log, viewer, export, verification:** `CsvAuditLogStore`, `AuditLogService`, `AdminAuditLogsController`.
- **Error handling without leaking details:** `API/Middleware/GlobalExceptionHanlder.cs`, `Shared/Errors/ErrorCodes.cs`.

## API configuration

Secrets go into user secrets from the `CyberApp.API` directory (never commit them):

```bash
dotnet user-secrets set "Connection:DbVersion" "8.0.36-mysql"
dotnet user-secrets set "Connection:DbCredentials" "Server=localhost;Database=cyberapp;User=root;Password=..."
dotnet user-secrets set "Jwt:Issuer" "YOUR_ISSUER"
dotnet user-secrets set "Jwt:Audience" "YOUR_AUDIENCE"
dotnet user-secrets set "Jwt:ExpirationInMinutes" "10"
dotnet user-secrets set "Jwt:SecretKey" "YOUR_RANDOM_SECRET_OF_AT_LEAST_64_CHARACTERS"
dotnet user-secrets set "Turnstile:SiteKey" "YOUR_CLOUDFLARE_SITE_KEY"
dotnet user-secrets set "Turnstile:SecretKey" "YOUR_CLOUDFLARE_SECRET_KEY"
# optional
dotnet user-secrets set "Discord:Enabled" "true"
dotnet user-secrets set "Discord:WebhookUrl" "https://discord.com/api/webhooks/..."
dotnet user-secrets set "Honeytokens:CanaryArticleUrl" "https://canarytokens.com/.../your-web-bug-token"
dotnet user-secrets set "Honeytokens:WebhookSecret" "a-long-random-string"
dotnet user-secrets set "PublicUrl:BaseUrl" "https://your-public-host"
```

`PasswordValidation:BlockKeyboardSequences` no longer exists: the switch is now in the database and changed by an administrator
through `PUT /api/Admin/settings`.

Other sections have defaults in `appsettings.json`: `PasswordValidation`, `LoginProtection` (15 min lock, per-IP limit), `OneTimePassword`,
`Session`, `AuditLog` (`FilePath`, default `logs.csv`), `Alerts` (thresholds, night window, `TimeZoneId`), `Honeytokens`, `ClientIp`.
`ClientIp:TrustForwardedHeaders` must stay `false` unless the API runs behind a reverse proxy you control (otherwise clients can fake their IP).

### Database

In Development the API applies migrations and seeds data at startup. To apply them manually:

```bash
dotnet ef database update --project CyberApp.Infrastructure --startup-project CyberApp.API
```

The `SecurityHardening` migration **drops the old `logins` table** (login auditing moved to the CSV file).

Seeded accounts (Development): `admin@test.pl` / `!Harbour-Quartz-Lantern-2025` (fixed ADMIN), `redaktor@test.pl` / `!Maselko200100300700`,
`karol@test.pl` / `!Haselko200100300700`. The honeytoken account `backup.admin@cyberapp.local` is created too – do not use it, it raises an alert.

```bash
dotnet run --project CyberApp.API --launch-profile https
```

E-mails (verification, reset, one-time passwords, the planted "leak") are written to the API log by `EmailService`; connect a real provider for production.

## Roles and permissions (least privilege)

| Capability | Reader | Redactor | Administrator |
|---|:-:|:-:|:-:|
| Read published articles, categories | ✔ | ✔ | ✔ |
| Comment (and delete own comments) | ✔ | ✔ | ✔ |
| Create / edit / delete own articles | – | ✔ | ✔ (any article) |
| Manage users (create, edit, block, reset, delete) | – | – | ✔ |
| Security settings, alerts, audit log (view, export, verify) | – | – | ✔ |
| Change own password, 2FA | ✔ | ✔ | ✔ |

The fixed ADMIN account and the last administrator can never be deleted, blocked or demoted; nobody can block/delete/re-role themselves.

## Tests

```bash
dotnet test CyberApp.Tests                      # unit tests (no database needed)
CYBERAPP_TEST_DB="Server=localhost;User=cyber;Password=cyberpass" dotnet test CyberApp.Tests   # + integration tests on a throw-away MySQL database
```

The integration tests boot the real API with fake CAPTCHA / e-mail / Discord services and cover lockout, honeypot field, sessions and
refresh, one-time password, password history/NIST/sequence rules, TOTP, admin actions, alerts, honeytokens and audit-log tampering.

## Bot simulation (exercise 2)

Run the API with Cloudflare's always-passing *test* Turnstile keys (`1x00000000000000000000AA` / `1x0000000000000000000000000000000AA`), then:

```bash
dotnet run --project CyberApp.BotSimulator -- --url https://localhost:7081 --admin-password "!Harbour-Quartz-Lantern-2025"
```

It plays five attacks against your own instance and prints which protection fired (with audit-log evidence).

## MAUI client

The Android emulator default API URL is set in `CyberApp/Infrastructure/ApiSettings.cs`; change it for a deployed API or a physical device.
The client shows the lockout countdown, a hidden honeypot field in the login form, the TOTP step, the mandatory password change,
signs out after the configured inactivity, and has an admin area (users, security alerts + settings, audit log with verify/export).
Debug builds accept the local development certificate; release builds use normal validation.

```bash
dotnet build CyberApp/CyberApp.csproj -f net10.0-android
```
