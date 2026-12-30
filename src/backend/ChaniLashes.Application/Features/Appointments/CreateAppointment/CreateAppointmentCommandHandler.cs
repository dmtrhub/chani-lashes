using ChaniLashes.Application.Common.Booking;
using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Security;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Application.Common.Validation;
using ChaniLashes.Domain.Entities;
using ChaniLashes.Domain.Enums;
using ChaniLashes.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChaniLashes.Application.Features.Appointments.CreateAppointment;

public sealed class CreateAppointmentCommandHandler(
    IApplicationDbContext dbContext,
    IBookingTransactionManager transactionManager,
    IEmailSender emailSender,
    TimeProvider timeProvider,
    ILogger<CreateAppointmentCommandHandler> logger)
    : IRequestHandler<CreateAppointmentCommand, AppointmentDto>
{
    public async Task<AppointmentDto> Handle(
        CreateAppointmentCommand request,
        CancellationToken cancellationToken)
    {
        var startAtUtc = request.StartAtUtc.ToUniversalTime();
        var normalizedPhone = SerbianPhoneRules.Normalize(request.ClientPhone);

        var (appointment, service, rawToken) = await transactionManager.ExecuteInBookingLockAsync(
            async ct =>
            {
                var activeService = await dbContext.Services
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.IsActive, ct);

                if (activeService is null)
                    throw new NotFoundException("Usluga nije pronađena.", "service_not_found");

                var nowUtc = timeProvider.GetUtcNow();
                if (startAtUtc < nowUtc.Add(BookingRules.MinLeadTime))
                    throw new DomainValidationException(
                        "Termin mora biti zakazan najmanje 60 minuta unapred.",
                        "slot_in_past_or_too_soon");

                var blockedEndUtc = startAtUtc.AddMinutes(activeService.TotalBlockedMinutes);
                var localStart = SalonTimeZone.ToBelgradeLocal(startAtUtc);
                var localDate = DateOnly.FromDateTime(localStart.DateTime);
                var localEnd = SalonTimeZone.ToBelgradeLocal(blockedEndUtc);
                var localStartTime = TimeOnly.FromDateTime(localStart.DateTime);
                var localEndTime = TimeOnly.FromDateTime(localEnd.DateTime);

                var isWithinAvailabilityWindow = DateOnly.FromDateTime(localEnd.DateTime) == localDate &&
                    await dbContext.AvailabilityWindows
                    .AsNoTracking()
                    .AnyAsync(window =>
                        window.Date == localDate &&
                        window.StartTime <= localStartTime &&
                        window.EndTime >= localEndTime,
                        ct);

                if (!isWithinAvailabilityWindow)
                    throw new DomainValidationException(
                        "Izabrani termin je van definisanog radnog vremena salona.",
                        "slot_outside_working_hours");

                var hasTimeOffOverlap = await dbContext.TimeOffExceptions
                    .AsNoTracking()
                    .AnyAsync(
                        t => t.StartAtUtc < blockedEndUtc && startAtUtc < t.EndAtUtc,
                        ct);

                if (hasTimeOffOverlap)
                    throw new ConflictException(
                        "Izabrani termin nije dostupan zbog neradnog intervala.",
                        "slot_unavailable_time_off");

                var hasAppointmentOverlap = await dbContext.Appointments
                    .AsNoTracking()
                    .AnyAsync(
                        a =>
                            a.Status == AppointmentStatus.Confirmed &&
                            a.StartAtUtc < blockedEndUtc &&
                            startAtUtc < a.EndAtUtc,
                        ct);

                if (hasAppointmentOverlap)
                    throw new ConflictException(
                        "Izabrani termin je već zauzet. Molimo izaberite drugo vreme.",
                        "slot_taken");

                var (generatedRawToken, tokenHash) = CancellationTokenHelper.GenerateTokenPair();

                var createdAppointment = Appointment.Create(
                    serviceId: activeService.Id,
                    clientFullName: request.ClientFullName,
                    clientPhone: normalizedPhone,
                    clientEmail: request.ClientEmail,
                    startAtUtc: startAtUtc,
                    endAtUtc: blockedEndUtc,
                    cancellationTokenHash: tokenHash,
                    createdAtUtc: nowUtc);

                dbContext.Appointments.Add(createdAppointment);
                await dbContext.SaveChangesAsync(ct);

                return (createdAppointment, activeService, generatedRawToken);
            },
            cancellationToken);

        var treatmentEndAtUtc = appointment.StartAtUtc.AddMinutes(service.DurationMinutes);

        try
        {
            await emailSender.SendBookingConfirmationAsync(
                new BookingConfirmationEmail(
                    AppointmentId: appointment.Id,
                    ServiceName: service.Name,
                    DurationMinutes: service.DurationMinutes,
                    PriceRsd: service.PriceRsd,
                    ClientFullName: appointment.ClientFullName,
                    ClientEmail: appointment.ClientEmail,
                    StartAtUtc: appointment.StartAtUtc,
                    TreatmentEndAtUtc: treatmentEndAtUtc,
                    RawCancellationToken: rawToken),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Failed to send booking confirmation email for appointment {AppointmentId}. Appointment remains confirmed.",
                appointment.Id);
        }

        try
        {
            await emailSender.SendAdminNotificationAsync(
                new AdminAppointmentNotificationEmail(
                    Type: AdminNotificationType.AppointmentCreated,
                    AppointmentId: appointment.Id,
                    ServiceName: service.Name,
                    DurationMinutes: service.DurationMinutes,
                    PriceRsd: service.PriceRsd,
                    ClientFullName: appointment.ClientFullName,
                    ClientPhone: appointment.ClientPhone,
                    ClientEmail: appointment.ClientEmail,
                    StartAtUtc: appointment.StartAtUtc,
                    TreatmentEndAtUtc: treatmentEndAtUtc),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Failed to send admin notification email for created appointment {AppointmentId}.",
                appointment.Id);
        }

        return appointment.ToDto(service);
    }
}
