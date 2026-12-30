# AGENTS.md — Chani Lashes Booking Platform

## Project Overview
Full-stack booking platform for **Chani Lashes** (`spray tan | lash & brow lift`, Instagram: `@chanilashes`).
Clients can browse services, view a live visual calendar of available slots, and choose between:
1. **Book via Form** (locks slot immediately in PostgreSQL, requires full name, phone, email, sends confirmation email with safe cancel link + `.ics` invite, sends 1-hour reminder email).
2. **Book via DM** (copies a prefilled message with chosen service/time and opens Instagram DM; does NOT lock the slot until the admin blocks it).

Includes a protected **Admin panel** for the salon owner to manage working hours, block time off, confirm/cancel appointments, and update service prices/durations.

## Tech Stack
- **Backend:** ASP.NET Core (.NET 10), Clean Architecture, CQRS (MediatR), EF Core + Npgsql, FluentValidation, Serilog, JWT (`HttpOnly` cookie for admin).
- **Database:** PostgreSQL (all timestamps stored in UTC `timestamptz`; salon local timezone is `Europe/Belgrade`).
- **Background Jobs:** `BackgroundService` + `PeriodicTimer` for 1-hour appointment reminder emails.
- **Email:** Abstracted behind `IEmailSender` (Resend / Brevo / AWS SES in prod; Mailpit or console logger in dev).
- **Frontend:** React 19 + Vite + TypeScript + Tailwind CSS + TanStack Query + `react-day-picker` (or FullCalendar).
- **Infrastructure:** Docker + Docker Compose, GitHub Actions CI.

## Architecture & Repository Layout
/src
/backend
ChaniLashes.Domain          # Entities, ValueObjects, Enums (no external deps)
ChaniLashes.Application     # CQRS commands/queries, DTOs, Validators, Interfaces
ChaniLashes.Infrastructure  # EF Core, PostgreSQL, EmailSender, ReminderBackgroundService
ChaniLashes.Api             # Minimal/Controller endpoints, Auth, Middleware, Program.cs
/frontend                     # React + Vite + TS + Tailwind
/tests
ChaniLashes.UnitTests
ChaniLashes.IntegrationTests
docker-compose.yml
AGENTS.md

## Core Engineering Rules
1. **DTO Mapping:** Use lightweight manual / extension-method mapping (`ToDto()`). Do NOT introduce AutoMapper.
2. **Time & Timezones:** Always persist and compare dates/times in **UTC**. Convert to/from `Europe/Belgrade` strictly at API/UI boundaries using `TimeZoneInfo`.
3. **Slot Availability:** Compute available slots dynamically from `WorkingHours` - `TimeOffExceptions` - active `Appointments` (`Status == Confirmed`) + `BufferMinutes`. Never pre-generate static slot rows in DB.
4. **Concurrency / Double Booking:** Guard booking creation inside a PostgreSQL transaction (and/or exclusion/advisory lock) so two concurrent requests cannot book overlapping intervals.
5. **Cancellation Security:**
   - Never expose sequential IDs in cancellation URLs.
   - Generate a cryptographically random 32-byte token (Base64URL), store only its SHA-256 hash (`CancellationTokenHash`) in DB.
   - **NEVER** cancel on `GET` (email scanners prefetch links). Flow: `GET /otkazi?token=...` renders confirmation UI -> user clicks confirm -> `POST /api/appointments/cancel`.
6. **Reminder Idempotency:** Use `ReminderSentAtUtc` (`timestamptz?`). Query window is `now + 55min` to `now + 65min` where `Status == Confirmed && ReminderSentAtUtc == null`.
7. **Validation:** Validate every command via FluentValidation. Normalize Serbian phone numbers (strip spaces/dashes, accept `06...` or `+381...`).
8. **Design Aesthetic (Frontend):** Warm beige / champagne background, deep espresso brown text (avoid harsh pure black), subtle bronze/gold accents, serif headings (*Playfair Display* / *Cormorant Garamond*), clean sans-serif body (*Inter* / *Plus Jakarta Sans*). Mobile-first.

## Common Commands
- Backend build & test: `dotnet build && dotnet test`
- Run EF Core migration: `dotnet ef migrations add <Name> -p src/backend/ChaniLashes.Infrastructure -s src/backend/ChaniLashes.Api`
- Frontend dev: `cd src/frontend && npm run dev`
- Local infra: `docker compose up -d postgres mailpit`