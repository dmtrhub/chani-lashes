using ChaniLashes.Domain.Enums;

namespace ChaniLashes.Application.Features.Appointments.CreateAppointment;

public sealed record AppointmentDto(
    Guid Id,
    Guid ServiceId,
    string ServiceName,
    int DurationMinutes,
    int BufferMinutes,
    int PriceRsd,
    string ClientFullName,
    string ClientPhone,
    string ClientEmail,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    string LocalDate,
    string LocalStartTime,
    string LocalEndTime,
    AppointmentStatus Status,
    DateTimeOffset CreatedAtUtc);
