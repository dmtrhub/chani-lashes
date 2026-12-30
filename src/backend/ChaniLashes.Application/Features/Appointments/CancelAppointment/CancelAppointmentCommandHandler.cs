using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Security;
using ChaniLashes.Domain.Enums;
using ChaniLashes.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChaniLashes.Application.Features.Appointments.CancelAppointment;

public sealed class CancelAppointmentCommandHandler(
    IApplicationDbContext dbContext,
    IEmailSender emailSender,
    ILogger<CancelAppointmentCommandHandler> logger)
    : IRequestHandler<CancelAppointmentCommand, CancelAppointmentResultDto>
{
    public async Task<CancelAppointmentResultDto> Handle(
        CancelAppointmentCommand request,
        CancellationToken cancellationToken)
    {
        var tokenHash = CancellationTokenHelper.HashToken(request.Token);

        var appointment = await dbContext.Appointments
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.CancellationTokenHash == tokenHash, cancellationToken);

        if (appointment?.Service is null)
            throw new NotFoundException(
                "Link za otkazivanje nije validan ili termin ne postoji.",
                "appointment_not_found");

        if (appointment.Status == AppointmentStatus.Cancelled)
            throw new DomainValidationException(
                "Termin je već otkazan.",
                "appointment_already_cancelled");

        appointment.Cancel();
        await dbContext.SaveChangesAsync(cancellationToken);

        var treatmentEndAtUtc = appointment.StartAtUtc.AddMinutes(appointment.Service.DurationMinutes);

        try
        {
            await emailSender.SendBookingCancelledAsync(
                new BookingCancelledEmail(
                    AppointmentId: appointment.Id,
                    ServiceName: appointment.Service.Name,
                    ClientFullName: appointment.ClientFullName,
                    ClientEmail: appointment.ClientEmail,
                    StartAtUtc: appointment.StartAtUtc,
                    TreatmentEndAtUtc: treatmentEndAtUtc),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Failed to send booking cancellation email for appointment {AppointmentId}. Appointment remains cancelled.",
                appointment.Id);
        }

        try
        {
            await emailSender.SendAdminNotificationAsync(
                new AdminAppointmentNotificationEmail(
                    Type: AdminNotificationType.AppointmentCancelled,
                    AppointmentId: appointment.Id,
                    ServiceName: appointment.Service.Name,
                    DurationMinutes: appointment.Service.DurationMinutes,
                    PriceRsd: appointment.Service.PriceRsd,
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
                "Failed to send admin notification email for cancelled appointment {AppointmentId}.",
                appointment.Id);
        }

        return appointment.ToCancelResultDto(appointment.Service);
    }
}
