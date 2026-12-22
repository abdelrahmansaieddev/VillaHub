# VillaHub — Project instructions for the coding agent

Put this file in the solution root (the folder that contains `VillaHub.sln`).
Open that same folder in OpenCode Desktop while Visual Studio stays open.

## Project
- VillaHub API: short-stay villa rental platform (Admin / Owner / Customer).
- ASP.NET Core Web API + EF Core + SQL Server, developed in Visual Studio on Windows.
- Clean Architecture, dependencies point inward only:
  - `VillaHub.Domain` — entities, enums, business rules. No EF Core, no packages.
  - `VillaHub.Application` — DTOs, interfaces, services, FluentValidation validators. No direct DbContext/SQL.
  - `VillaHub.Infrastructure` — DbContext, Fluent API configurations, repositories, JWT, email/OTP, file storage.
  - `VillaHub.API` — thin controllers, Program.cs, middleware, Swagger. No business logic or direct queries.
  - `VillaHub.UnitTests` — xUnit + Moq.

## Non-negotiable business rules
- Double-booking prevention: a new booking conflicts when `newStart < existingEnd && newEnd > existingStart` against Confirmed bookings of the same villa. Check at creation AND at owner confirmation. CheckOut day is not a booked night.
- Total price is always calculated on the server: nights × PricePerNight. Never trust a price from the client.
- Roles are not enough: every Owner action also needs an ownership check (is this villa/booking actually theirs?).
- Public registration allows Customer or Owner only. Admin is seeded from secure settings, never from a public endpoint.
- Reviews only after a Completed booking, one review per booking.
- Soft-delete villas (`IsActive = false`); never hard-delete a villa that has bookings. Block users instead of deleting them.
- GUID primary keys, UTC dates, `decimal(18,2)` for money, CreatedAt/UpdatedAt on tables.
- Never return a database entity from the API — always a DTO. Unified response shape: `{ success, data, message/errors }`.
- Correct HTTP codes: 201 create, 400 bad input, 401 unauthenticated, 403 forbidden, 404 not found, 409 conflict (booking overlap / duplicate email).

## Security
- Never read, print, commit, or change secret values: connection strings, JWT signing key, SMTP credentials, `appsettings*.json` secrets, `.env`, user-secrets. Add placeholder keys only and tell me to fill them.
- Passwords: BCrypt hash only. Refresh tokens and OTP codes: store hashes only, with expiry (OTP 10 minutes, max attempts) and rotation/revocation for refresh tokens.
- Access token short-lived (15 min), claims: sub/UserId, email, role. Policies: `AdminOnly`, `OwnerOnly`, `CustomerOnly`.
- Image uploads: jpg/png/webp only, max 5 MB, server-generated GUID file names, behind an `IFileStorage` interface.

## How to work
- Work one phase at a time from the guide (Phase 0 setup → 1 database → 2 auth → 3 villas → bookings → favorites/reviews/admin → tests → Docker/publish). Do not jump ahead or add post-MVP features (payments, SignalR, maps, coupons) before the MVP works.
- Read existing code first; follow its patterns and naming. Smallest change that solves the task; no unrelated refactors, no new NuGet package without asking.
- Explain the plan before large changes; list every file changed at the end.
- Never edit `bin/`, `obj/`, `.vs/`, or migration snapshots by hand.
- Ask before creating/applying EF Core migrations, changing schema, deleting files, or anything that changes data.
- Async/await for I/O, nullable reference types respected, `AsNoTracking` + DTO projection for read queries, page size capped at 50.
- After code changes: `dotnet build`, fix errors you introduced, report the exact result. Run `dotnet test` when test projects exist. Never claim success without running it.
- Each phase ends with something I can test in Swagger. Tell me exactly what to click/send to verify it.

## Communication
- Reply in simple, short English (the Windows terminal renders Arabic reversed and unreadable). Short and practical; when I ask "why", explain the reason, not just the code.
