using MediatR;

namespace ChaniLashes.Application.Features.Appointments.GetCancelPreview;

public sealed record GetCancelPreviewQuery(string Token) : IRequest<CancelAppointmentPreviewDto>;
