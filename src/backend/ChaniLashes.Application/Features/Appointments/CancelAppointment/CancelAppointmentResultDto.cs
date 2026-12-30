using ChaniLashes.Domain.Enums;

namespace ChaniLashes.Application.Features.Appointments.CancelAppointment;

public sealed record CancelAppointmentResultDto(
    string ServiceName,
    string LocalDate,
    string LocalStartTime,
    string LocalEndTime,
    AppointmentStatus Status);
