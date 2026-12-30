using MediatR;

namespace ChaniLashes.Application.Features.Appointments.CreateAppointment;

public sealed record CreateAppointmentCommand(
    Guid ServiceId,
    DateTimeOffset StartAtUtc,
    string ClientFullName,
    string ClientPhone,
    string ClientEmail) : IRequest<AppointmentDto>;
