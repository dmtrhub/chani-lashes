---
name: email-and-reminders
description: Implement transactional emails (confirmation, cancellation, admin alert), .ics calendar invites, secure cancellation tokens, and the 1-hour BackgroundService reminder job.
---

# Email & Reminders Skill

## Rules
- Keep email sending behind `IEmailSender` in `Application`. Provide:
  1. Dev implementation (Mailpit SMTP or structured Serilog output).
  2. Prod implementation (Resend/Brevo/AWS SES).
- Confirmation email MUST include: service name, local date/time (`Europe/Belgrade`), salon address/instructions, `.ics` attachment, and the safe cancellation link `https://<domain>/otkazi?token=<rawToken>`.
- Cancellation token: `RandomNumberGenerator.GetBytes(32)` -> Base64URL for email, `SHA256` hash stored in `Appointment.CancellationTokenHash`.
- Reminder job: `BackgroundService` + `PeriodicTimer(TimeSpan.FromMinutes(3))`. Query `Status == Confirmed && ReminderSentAtUtc == null && StartAtUtc >= now+55m && StartAtUtc <= now+65m`. Wrap each email send in try/catch so one failed email never blocks the batch.