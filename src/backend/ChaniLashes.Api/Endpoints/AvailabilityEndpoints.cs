using ChaniLashes.Application.Features.Availability.GetAvailability;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ChaniLashes.Api.Endpoints;

public static class AvailabilityEndpoints
{
    public static IEndpointRouteBuilder MapAvailabilityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/availability")
            .WithTags("Availability");

        group.MapGet("/", async (
                [FromQuery] Guid serviceId,
                [FromQuery] DateOnly date,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var slots = await sender.Send(new GetAvailabilityQuery(serviceId, date), cancellationToken);
                return Results.Ok(slots);
            })
            .WithName("GetAvailability")
            .Produces<IReadOnlyList<AvailabilitySlotDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
