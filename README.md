# VillaHub — API + MVC Web Client

Short-stay villa rental platform for three roles: **Admin**, **Owner**, and **Customer**.
Built with ASP.NET Core 8, EF Core, SQL Server, JWT authentication, OTP verification, Clean Architecture, and an ASP.NET Core MVC web client that consumes the API over HTTP.

## Features

- **Authentication:** register (Customer/Owner only), email verification with a 6-digit OTP, resend OTP (60-second Web cooldown), login, refresh-token rotation, logout, forgot/reset password. Blocked users get 403.
- **Real email delivery:** `SmtpEmailService` (MailKit) sends branded HTML + plain-text emails for OTP verification, password reset, booking confirmed, and booking rejected. In Development without SMTP it falls back to console logging and a development-only code hint; in Production without SMTP it fails loudly in the logs and never exposes codes.
- **Strict two-layer validation:** FluentValidation in the API and DataAnnotations + jQuery unobtrusive validation in the Web client enforce strict email, strong-password rules, phone format, and full-name rules. The Web app also shows a live password-strength meter and checklist on Register and Reset Password.
- **Polished Web UI:** custom responsive design system (no default Bootstrap styling), home hero with search, villa cards with real Unsplash photos/prices/ratings, gallery + amenity icons + reviews + sticky booking card with live pricing, split-screen auth pages, OTP keypad, and customer/owner dashboards with status badges.
- **Users:** view and update own profile.
- **Villas:** public search (city, price range, guests, sorting, pagination), public details with rating stats, Owner/Admin create, update, soft-delete, and image management (jpg/png/webp, max 5 MB, one main image).
- **Amenities:** public list used when creating villas.
- **Bookings:** customers create bookings (price calculated on the server), view their bookings, and cancel; owners list bookings for their villas and confirm/reject/cancel; admin can view any booking. Double-booking is blocked at creation and again at owner confirmation. Owners confirming/rejecting trigger best-effort guest emails.
- **Favorites:** customers add, remove, and list their favorite villas. Adding twice is idempotent.
- **Reviews:** one review per eligible booking, public paginated reviews per villa, average rating and review count included in villa details/search.
- **Admin:** search/filter/paginate users, block/unblock users, list all bookings with status filter, dashboard stats (users, villas, bookings by status, total revenue).
- **Consistent API:** unified `{ success, data, message, errors }` response with correct HTTP status codes.

## Architecture

| Project | Responsibility |
| --- | --- |
| `src/VillaHub.Domain` | Entities, enums, base types. No EF Core or external packages. |
| `src/VillaHub.Application` | DTOs, interfaces, services (business rules), FluentValidation validators, shared validation rules, email templates, mappings, result types. No DbContext or SQL. |
| `src/VillaHub.Infrastructure` | EF Core `AppDbContext`, Fluent API configurations, migrations, repositories, unit of work, JWT token service, BCrypt hashing, SMTP email via MailKit + development log fallback, local file storage, admin seeder, Development-only demo data seeder. |
| `src/VillaHub.API` | Controllers, `Program.cs`, middleware, Swagger, configuration. Thin layer only. |
| `src/VillaHub.Web` | ASP.NET Core MVC web client. Calls the API over HTTP with `HttpClient`, stores JWT access/refresh tokens in Session, uses a custom responsive CSS design system and client-side validation, and has no DbContext or project reference to Domain/Infrastructure. |
| `src/VillaHub.UnitTests` | xUnit + Moq + EF Core InMemory tests for business rules, validation rules, email fallback hints, and unverified-login behavior. |

Dependencies point inward: `API -> Application, Infrastructure`; `Infrastructure -> Application`; `Application -> Domain`; `Domain` depends on nothing. The Web client talks to the API only over HTTP (`ApiSettings:BaseUrl`) and has no project references to the API or other backend projects.

## Tech stack

- .NET 8, ASP.NET Core Web API
- Entity Framework Core 8 + SQL Server
- FluentValidation
- MailKit `4.18.2` for SMTP email delivery (explicitly approved dependency for real email)
- BCrypt.Net-Next for password hashing, SHA-256 for OTP/refresh token hashes
- JWT Bearer authentication (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- Swashbuckle / Swagger UI
- ASP.NET Core MVC web client, custom responsive CSS design system, server-side `HttpClient`, Session
- jQuery unobtrusive validation for client-side DataAnnotations checks (no Bootstrap UI dependency in the redesigned views)
- xUnit, Moq, EF Core InMemory
- Docker multi-stage build + Docker Compose (API + SQL Server 2022)

## Key business rules

- A booking conflicts with an existing **Confirmed** booking on the same villa when `newStart < existingEnd && newEnd > existingStart`. Checked on create and on confirm. Check-out day is not a booked night.
- Total price is always `nights x PricePerNight`, calculated on the server.
- Every Owner action also checks that the villa/booking belongs to that owner.
- Villas are soft-deleted (`IsActive = false`); users are blocked, not deleted.
- A review requires the booking's customer and either `Status == Completed` or a `Confirmed` booking whose `CheckOut` time has passed. Only one review per booking (duplicate returns 409).
- Money uses `decimal(18,2)`, dates are UTC, all tables have `CreatedAt`/`UpdatedAt`.

## Run locally

Prerequisites: .NET 8 SDK and SQL Server (LocalDB/Express/full).

1. Restore packages:

   ```powershell
   dotnet restore
   ```

2. Configure secrets (never commit real values). The API project has a `UserSecretsId`, so user-secrets work in Development:

   ```powershell
   dotnet user-secrets set "Jwt:Key" "<random-string-at-least-32-chars>" --project src/VillaHub.API
   dotnet user-secrets set "Admin:Email" "admin@example.com" --project src/VillaHub.API
   dotnet user-secrets set "Admin:Password" "<strong-admin-password>" --project src/VillaHub.API
   ```

   To send real emails, also set the `EmailSettings:*` secrets (see [Email delivery (SMTP)](#email-delivery-smtp) below). `appsettings.json` contains empty placeholders only for `EmailSettings:*` and placeholder values for `Jwt:Key` and `Admin:*`; never commit real credentials. The default `ConnectionStrings:DefaultConnection` uses local SQL Server with Windows authentication (`Trusted_Connection=True`, no password). Override it with user-secrets or an environment variable if needed:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=VillaHubDb;Trusted_Connection=True;TrustServerCertificate=True" --project src/VillaHub.API
   ```

3. Run the API:

   ```powershell
   dotnet run --project src/VillaHub.API --launch-profile VillaHub.API
   ```

   On startup the API applies pending EF migrations and seeds the admin user if `Admin:Email` and `Admin:Password` are set to non-placeholder values. In **Development only**, `DemoDataSeeder` also ensures 12 amenities and 6 polished demo villas (with Unsplash photos and sample reviews/bookings) exist. It is additive and idempotent: each demo villa is skipped when its title already exists, and an earlier random password for an existing demo account is upgraded to the documented Development password. No EF migration is required for the demo data.

   Development demo accounts are created as verified accounts, all with the password `DemoPass1!`:

   - Owner: `owner.demo@villahub.demo`
   - Customers: `omar.demo@villahub.demo`, `sara.demo@villahub.demo`

4. Open Swagger: <https://localhost:53479/swagger> — health check: <https://localhost:53479/api/health>.
   Use the HTTPS URL; the HTTP endpoint redirects.

5. Run the Web client in a second terminal (keep the API running):

   ```powershell
   dotnet run --project src/VillaHub.Web --launch-profile VillaHub.Web
   ```

   Open the Web app: <https://localhost:54479> (HTTP port 54480 redirects to HTTPS).

   The Web client reads the API URL from `src/VillaHub.Web/appsettings.json`:

   ```json
   {
     "ApiSettings": {
       "BaseUrl": "https://localhost:53479"
     }
   }
   ```

   The Web client calls the API from the server with `HttpClient`, so no CORS configuration is needed in the API.

### Web client pages

| Page | Route | Access |
| --- | --- | --- |
| Home + villa search/filter (city, min/max price, guests) | `/` | Public |
| Villa details (images, amenities, reviews, average rating, booking form) | `/Villas/Details/{id}` | Public |
| Login | `/Account/Login` | Public |
| Register | `/Account/Register` | Public |
| Verify OTP + resend OTP | `/Account/VerifyOtp` | Public |
| My Bookings + cancel | `/Bookings/My` | Customer |
| Owner: My Villas + Create/Edit villa | `/Owner/Villas`, `/Owner/CreateVilla`, `/Owner/EditVilla/{id}` | Owner |
| Owner: Bookings + Confirm/Reject | `/Owner/Bookings` | Owner |
| Logout (clears session) | `POST /Account/Logout` | Authenticated |

The Web client stores the JWT access and refresh tokens in server-side Session (HttpOnly session cookie), attaches `Authorization: Bearer <access token>` to API calls, and tries one refresh-token rotation on `401`. Success/error feedback uses TempData alerts, and API validation errors are shown with Bootstrap alerts and validation messages. Demo accounts created during local testing are not committed to the repository.

Optional manual migration command:

```powershell
dotnet ef database update --project src/VillaHub.Infrastructure --startup-project src/VillaHub.API
```

### Configuration (environment variables)

| Variable | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string |
| `Jwt__Key` | JWT signing key (at least 32 characters) |
| `Jwt__Issuer`, `Jwt__Audience` | Token issuer and audience |
| `Jwt__ExpiryMinutes` | Access token lifetime in minutes (default 15) |
| `Admin__Email`, `Admin__Password` | Seed admin account; skipped when empty or placeholder |
| `FileStorage__RootPath`, `FileStorage__RequestPath` | Villa image storage location and request path |

In Development, emails (including OTP codes) are not sent; `LogEmailService` writes them to the console as `DEV EMAIL | To: ... | ... code is 123456`. Use the console output to get OTP codes.

## Run with Docker

Prerequisites: Docker Desktop (Linux containers).

Files: `Dockerfile` (multi-stage .NET 8 build), `docker-compose.yml` (API + SQL Server 2022), `.env.example`.

1. Create your local env file and replace every placeholder:

   ```powershell
   Copy-Item .env.example .env
   ```

   Set at least `SQLSERVER_SA_PASSWORD` (strong password: upper, lower, digit, symbol) and `JWT_KEY` (32+ characters). `ADMIN_EMAIL`/`ADMIN_PASSWORD` are optional; leave the placeholders to skip seeding admin.

2. Build and start:

   ```powershell
   docker compose up --build
   ```

3. Check:
   - API: <http://localhost:8080>
   - Swagger: <http://localhost:8080/swagger>
   - Health: <http://localhost:8080/api/health>
   - SQL Server: `localhost:14330` (mapped to container port 1433), user `sa`, password from `.env`.

The API container waits for SQL Server to become healthy, applies migrations, and seeds the admin user. Database files and uploaded images are kept in named volumes (`villahub-sqlserver-data`, `villahub-uploads`).

Stop containers:

```powershell
docker compose down
```

Add `-v` to also delete database and upload volumes.

The compose file sets `ASPNETCORE_ENVIRONMENT=Development` so Swagger is available. For production, switch to `Production` and put the API behind HTTPS.

`docker-compose.yml` reads all secrets from environment variables (`.env` locally); `.env` is git-ignored and `.env.example` contains placeholders only.

## Main API endpoints

Base URL locally: `https://localhost:53479` (Docker: `http://localhost:8080`).

### Auth (public)

| Method | Route | Description |
| --- | --- | --- |
| POST | `/api/auth/register` | Register as `Customer` or `Owner`; sends OTP |
| POST | `/api/auth/verify-otp` | Verify email with 6-digit OTP |
| POST | `/api/auth/resend-otp` | Send a new OTP |
| POST | `/api/auth/login` | Login; returns access + refresh tokens |
| POST | `/api/auth/refresh` | Rotate refresh token and get a new access token |
| POST | `/api/auth/logout` | Revoke refresh token |
| POST | `/api/auth/forgot-password` | Send password-reset OTP |
| POST | `/api/auth/reset-password` | Reset password with OTP |

### Users (authenticated)

| Method | Route | Description |
| --- | --- | --- |
| GET | `/api/users/me` | Current user profile |
| PUT | `/api/users/me` | Update own full name/phone |

### Villas, amenities, reviews (public reads)

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| GET | `/api/villas` | Public | Search: `city`, `minPrice`, `maxPrice`, `guests`, `sortBy`, `sortDirection`, `page`, `pageSize` |
| GET | `/api/villas/{id}` | Public | Villa details with `averageRating` and `reviewCount` |
| GET | `/api/villas/{villaId}/reviews` | Public | Paginated reviews + average rating |
| GET | `/api/amenities` | Public | List amenities |
| POST | `/api/villas` | Owner, Admin | Create villa |
| PUT | `/api/villas/{id}` | Owner (own), Admin | Update villa |
| DELETE | `/api/villas/{id}` | Owner (own), Admin | Soft-delete villa |
| POST | `/api/villas/{id}/images` | Owner (own), Admin | Upload image (`multipart/form-data`, field `file`) |
| DELETE | `/api/villas/{id}/images/{imageId}` | Owner (own), Admin | Delete image |
| PUT | `/api/villas/{id}/images/{imageId}/set-main` | Owner (own), Admin | Set main image |

### Bookings (authenticated)

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| POST | `/api/bookings` | Customer | Create booking (price calculated by server) |
| GET | `/api/bookings/my` | Customer | Own bookings (`status`, `page`, `pageSize`) |
| GET | `/api/bookings/owner` | Owner | Bookings for own villas (`status`, `page`, `pageSize`) |
| GET | `/api/bookings/{id}` | Owner of villa, booking customer, Admin | Booking details |
| POST | `/api/bookings/{id}/confirm` | Owner (own villa) | Confirm pending booking (rechecks overlap) |
| POST | `/api/bookings/{id}/reject` | Owner (own villa) | Reject pending booking |
| POST | `/api/bookings/{id}/cancel` | Booking customer, Owner (own villa), Admin | Cancel Pending/Confirmed booking |

### Favorites (Customer)

| Method | Route | Description |
| --- | --- | --- |
| POST | `/api/favorites/{villaId}` | Add favorite (201 first time, 200 if already added) |
| DELETE | `/api/favorites/{villaId}` | Remove favorite |
| GET | `/api/favorites/my` | List own favorites (paginated) |

### Reviews (Customer write)

| Method | Route | Description |
| --- | --- | --- |
| POST | `/api/reviews` | Create review for own eligible booking (one per booking) |

### Admin (`Admin` role only)

| Method | Route | Description |
| --- | --- | --- |
| GET | `/api/admin/users` | Users list (`search`, `role`, `page`, `pageSize`) |
| POST | `/api/admin/users/{id}/block` | Block user |
| POST | `/api/admin/users/{id}/unblock` | Unblock user |
| GET | `/api/admin/bookings` | All bookings (`status`, `page`, `pageSize`) |
| GET | `/api/admin/stats` | Counts and total revenue (Confirmed + Completed bookings) |

### Health

| Method | Route | Access |
| --- | --- | --- |
| GET | `/api/health` | Public |
| GET | `/api/health/owner-only` | Owner (policy check example) |

## Response format and status codes

Every endpoint returns:

```json
{
  "success": true,
  "data": { },
  "message": "Optional message",
  "errors": []
}
```

| Code | Meaning |
| --- | --- |
| 200 | OK |
| 201 | Created |
| 400 | Validation error / bad input |
| 401 | Not authenticated or invalid/expired token |
| 403 | Forbidden (wrong role, not the owner, blocked user) |
| 404 | Resource not found |
| 409 | Conflict (booking overlap, duplicate email, duplicate review) |

Lists are paginated (`page`, `pageSize`); `pageSize` is capped at 50.

## Auth flow

1. `POST /api/auth/register` with `FullName`, `Email`, `Password`, `Role` (`Customer` or `Owner`). A 6-digit OTP is generated, stored as a SHA-256 hash, valid for 10 minutes, and logged in Development. Registering an existing email returns 409. Public registration can never create an Admin.
2. `POST /api/auth/verify-otp` with `Email` and `Code`. Wrong codes increment `AttemptCount`; after 5 failed attempts the OTP is locked and must be resent. Expired or locked OTPs are rejected.
3. `POST /api/auth/login` with `Email` and `Password` (BCrypt verified). Email must be verified (Admin is exempt). Blocked users get 403. Returns:
   - **Access token:** JWT, default lifetime 15 minutes, claims `sub` (user id), `email`, `role`.
   - **Refresh token:** random token, stored only as a hash, lifetime 7 days.
4. Send the access token as `Authorization: Bearer <token>`. Role policies: `AdminOnly`, `OwnerOnly`, `CustomerOnly`, `OwnerOrAdmin`. Services also check ownership for Owner/Customer actions.
5. `POST /api/auth/refresh` validates the refresh token hash, revokes the old token, stores its replacement, and returns a new access + refresh token pair. Expired/revoked/unknown tokens return 401; blocked users return 403.
6. `POST /api/auth/logout` revokes the provided refresh token.
7. Forgot/reset password uses the same OTP mechanism (10 minutes, max 5 attempts) and revokes existing refresh tokens after a successful reset.
8. Admin is never created from a public endpoint. `AdminSeeder` creates it from `Admin:Email` / `Admin:Password` on startup and skips placeholder or empty values.

## Testing

```powershell
dotnet test
```

Result: **57 passed, 0 failed, 0 skipped**.

| Test class | Tests | Focus |
| --- | --- | --- |
| `BookingRepositoryTests` | 11 | Overlap query against EF InMemory: overlapping Confirmed blocks, back-to-back does not, Pending/Cancelled/Rejected do not block, same booking excluded, other villa ignored |
| `BookingServiceTests` | 23 | Server-side price, overlap conflict, validation, guest capacity, status transitions (confirm/cancel), ownership checks, role checks |
| `VillaServiceTests` | 5 | Owner ownership checks for update/delete, soft delete, role checks |
| `ReviewServiceTests` | 9 | Review eligibility (Completed or Confirmed past checkout), one per booking, ownership, rating validation, role checks |
| `AuthServiceTests` | 9 | OTP expiry, attempt limit/lockout, valid OTP use, refresh rotation, revoked/expired refresh tokens, blocked user |

## Repository layout

```text
VillaHub.sln
Dockerfile
docker-compose.yml
.env.example
src/
  VillaHub.Domain/
  VillaHub.Application/
  VillaHub.Infrastructure/
  VillaHub.API/
  VillaHub.Web/
  VillaHub.UnitTests/
```

## Security notes

- No real secrets are committed. `appsettings.json` uses placeholder values for JWT, admin, and SMTP settings; connection string uses local SQL Server Windows authentication without a password.
- `.gitignore` excludes `bin/`, `obj/`, `.vs/`, `.env`, `appsettings.Development.json`, uploads, test results, and local task notes.
- Passwords are hashed with BCrypt; refresh tokens and OTP codes are stored as hashes with expiry; OTP attempts are limited.
- Uploads accept only `.jpg`, `.jpeg`, `.png`, `.webp` up to 5 MB with server-generated GUID file names.
- The Web client never stores tokens in browser JavaScript; tokens live in server-side Session behind an HttpOnly cookie, and Logout revokes the refresh token and clears the session.
- Never commit `.env` or real credentials; use user-secrets or environment variables.
