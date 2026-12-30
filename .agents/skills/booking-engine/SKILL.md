---
name: booking-engine
description: Implement or modify slot calculation, working hours, buffer times, double-booking prevention, and UTC/Europe-Belgrade timezone logic in .NET 10 + PostgreSQL.
---

# Booking Engine Skill

## Rules
- Services have `DurationMinutes` and `BufferMinutes`. Effective blocked interval is `[StartAtUtc, StartAtUtc + DurationMinutes + BufferMinutes)`.
- Always read `WorkingHours` (day of week in `Europe/Belgrade` local time) and subtract `TimeOffExceptions` and `Confirmed` appointments.
- Use a 15-minute or 30-minute step when generating candidate start times, and skip any slot in the past (plus optional minimum lead time, e.g. 60 min).
- Wrap appointment creation in a DB transaction using a PostgreSQL advisory lock (`pg_advisory_xact_lock`) or serializable check to guarantee zero overlapping bookings.
- Always write unit tests for: overlapping intervals, buffer boundary touching (allowed), midnight/DST transition in `Europe/Belgrade`, and concurrent double-booking.