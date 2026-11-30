# FOOD RAW

FOOD RAW is an educational ASP.NET Core MVC restaurant ordering and management project on .NET 10. It preserves the existing FOOD RAW branding and uses SQLite, EF Core, and ASP.NET Core Identity.

## Verified functionality

The four roles are Customer (browse, cart, checkout, private order history), Restaurant Owner (owned-restaurant menu management and order lifecycle), Administrator (users/roles and restaurants), and Hygiene Inspector (validated fictional reports and history). Public registration creates Customer accounts only. All state-changing forms use anti-forgery tokens and server-side validation.

Checkout reloads menu availability and prices in a SQLite transaction, validates quantities from 1–50, groups items into exactly one order per restaurant, stores immutable order-item prices, and uses a customer checkout key to prevent duplicate submissions. Order transitions are `Pending → Accepted → Completed` or `Pending → Rejected`; owner updates are conditional on status and an integer SQLite concurrency token.

## Security and initialization

Roles are created in every environment. Fictional demo users, their password, demo restaurants, and clearly marked fictional reports are created only when `ASPNETCORE_ENVIRONMENT=Development`. Demo password: `DemoPass!2026`; never use it outside local development.

For the first administrator outside Development, set secrets before the first launch (do not commit them):

```bash
export FOODRAW_ADMIN_EMAIL='admin@example.test'
export FOODRAW_ADMIN_PASSWORD='use-a-unique-long-password'
```

Identity uses a five-attempt, 15-minute lockout policy. Administrator role changes refresh the current session, and the application prevents removing the last administrator. Password hashes and sensitive user fields are never shown.

## WSL2 build, test, and run

```bash
cd /mnt/c/Users/<windows-user>/Desktop/foodraw-restaurant-management
dotnet restore FoodRaw.sln
dotnet build FoodRaw.sln --no-restore
dotnet test FoodRaw.sln --no-restore
cd FoodRaw
ASPNETCORE_ENVIRONMENT=Development dotnet run --no-launch-profile
# Production: do not let launchSettings.json select Development.
ASPNETCORE_ENVIRONMENT=Production dotnet run --no-launch-profile
```

The application applies committed EF Core migrations and creates `FoodRaw/foodraw.db` on startup. Always use `--no-launch-profile` for production validation, or explicitly configure a Production launch profile: `launchSettings.json` is a developer convenience and its Development profile can activate demo accounts. A production-style startup must use the administrator environment variables above and `ASPNETCORE_ENVIRONMENT=Production`.

## Automated verification

The final WSL2 validation used .NET 10.0.115: restore completed with all projects up to date, `dotnet build FoodRaw.sln` succeeded with 0 warnings and 0 errors, `dotnet test FoodRaw.sln` passed 18/18 tests, and `dotnet format --verify-no-changes` passed. Tests include isolated in-memory SQLite database initialization, multi-restaurant checkout and totals, simultaneous checkout idempotency, actual order insertion, current-price snapshots, invalid quantities/unavailable items, conditional concurrent status updates, authentication, administrator authorization, failed role assignment rollback, last-administrator protection, order lifecycle rules, and hygiene score bounds. The concurrency test uses two callers against a shared-cache SQLite database and verifies one persisted order; SQLite locking can make the losing call report a transient busy result, so this is not a multi-process load test. The authorization test verifies controller role metadata rather than a full browser middleware pipeline, and the authentication test exercises Identity password/lockout behavior rather than a complete cookie round trip. A production startup check reached the listening state with `ASPNETCORE_ENVIRONMENT=Production dotnet run --no-launch-profile`. The solution is [FoodRaw.sln](./FoodRaw.sln) and includes both projects.

The NuGet audit command used was:

```bash
dotnet list FoodRaw/FoodRaw.csproj package --vulnerable --include-transitive
```

It reported no vulnerable packages. `SQLitePCLRaw.lib.e_sqlite3` is explicitly pinned to 2.1.12 and `System.Security.Cryptography.Pkcs` to 11.0.0; no vulnerability warnings were suppressed.

## Screenshots

These existing captures are genuine local project screenshots:

![Landing page](screenshots/landing-page.png)
![Login](screenshots/login.png)
![Restaurants](screenshots/restaurants.png)
![Menu](screenshots/menu.png)
![Registration](screenshots/registration.png)
![Multi-restaurant cart](screenshots/cart-multiple-restaurants.png)
![Customer order history](screenshots/customer-order-history.png)
![Restaurant owner dashboard](screenshots/owner-dashboard.png)
![Administrator dashboard](screenshots/admin-dashboard.png)
![User and role management](screenshots/user-role-management.png)
![Hygiene inspector dashboard](screenshots/inspector-dashboard.png)

These captures were taken from the running WSL2 application. A dedicated successful-checkout confirmation, owner menu form, and expanded inspection-history capture remain manual follow-ups; no screenshots are fabricated.

## Directory structure

```text
FoodRaw/                         application
  Controllers/                   authorization and HTTP workflows
  Data/                          entities, context, seed data, migrations
  Models/                        validated input models
  Services/                      checkout service
  Views/                         Razor UI
  wwwroot/                       Bootstrap and static assets
tests/FoodRaw.Tests/             xUnit domain and SQLite integration tests
screenshots/                     existing genuine captures
FoodRaw.sln                      application + test solution
```

Generated databases, build output, IDE caches, user files, logs, and test results are excluded by [.gitignore](./.gitignore). No open-source license was added. The included Bootstrap, jQuery, jQuery Validation, and jQuery Validation Unobtrusive assets carry MIT license files in their respective `wwwroot/lib` directories; those license files are preserved. The repository does not add or redistribute other third-party visual assets beyond the existing project screenshots, which remain project-owned captures.

## Known limitations and publication status

There is no payment gateway, delivery tracking, external food-safety certification, production deployment configuration, or automated browser screenshot suite. Administrator restaurant creation/editing and owner menu editing forms are implemented; production deployment and browser-level regression coverage still require manual review. The repository is technically build/test ready and the dependency audit is clean, but it is not production-ready and should be manually reviewed before GitHub publication. Nothing has been pushed to GitHub.
