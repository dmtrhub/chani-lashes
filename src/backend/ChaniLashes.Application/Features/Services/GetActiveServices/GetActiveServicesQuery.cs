using MediatR;

namespace ChaniLashes.Application.Features.Services.GetActiveServices;

public sealed record GetActiveServicesQuery : IRequest<IReadOnlyList<ServiceDto>>;
