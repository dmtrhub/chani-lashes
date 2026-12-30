namespace ChaniLashes.Application.Common.Interfaces;

public interface IEmailSender
{
    Task SendBookingConfirmationAsync(
        BookingConfirmationEmail email,
        CancellationToken cancellationToken = default);

    Task SendBookingCancelledAsync(
        BookingCancelledEmail email,
        CancellationToken cancellationToken = default);

    Task SendReminderAsync(
        BookingReminderEmail email,
        CancellationToken cancellationToken = default);

    Task SendAdminNotificationAsync(
        AdminAppointmentNotificationEmail email,
        CancellationToken cancellationToken = default);
}

public sealed record BookingConfirmationEmail(
    Guid AppointmentId,
    string ServiceName,
    int DurationMinutes,
    int PriceRsd,
    string ClientFullName,
    string ClientEmail,
    DateTimeOffset StartAtUtc,
    DateTimeOffset TreatmentEndAtUtc,
    string RawCancellationToken);

public sealed record BookingCancelledEmail(
    Guid AppointmentId,
    string ServiceName,
    string ClientFullName,
    string ClientEmail,
    DateTimeOffset StartAtUtc,
    DateTimeOffset TreatmentEndAtUtc);

public sealed record BookingReminderEmail(
    Guid AppointmentId,
    string ServiceName,
    int DurationMinutes,
    int PriceRsd,
    string ClientFullName,
    string ClientEmail,
    DateTimeOffset StartAtUtc,
    DateTimeOffset TreatmentEndAtUtc);

public sealed record AdminAppointmentNotificationEmail(
    AdminNotificationType Type,
    Guid AppointmentId,
    string ServiceName,
    int DurationMinutes,
    int PriceRsd,
    string ClientFullName,
    string ClientPhone,
    string ClientEmail,
    DateTimeOffset StartAtUtc,
    DateTimeOffset TreatmentEndAtUtc);

public enum AdminNotificationType
{
    AppointmentCreated = 1,
    AppointmentCancelled = 2
}
