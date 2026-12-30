using ChaniLashes.Domain.Enums;

namespace ChaniLashes.Application.Features.Appointments.GetCancelPreview;

public sealed record CancelAppointmentPreviewDto(
    string ServiceName,
    string LocalDate,
    string LocalStartTime,
    string LocalEndTime,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    AppointmentStatus Status,
    bool CanCancel);
