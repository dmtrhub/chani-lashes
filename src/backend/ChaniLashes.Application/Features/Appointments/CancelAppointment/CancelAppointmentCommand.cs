using MediatR;

namespace ChaniLashes.Application.Features.Appointments.CancelAppointment;

public sealed record CancelAppointmentCommand(string Token) : IRequest<CancelAppointmentResultDto>;
