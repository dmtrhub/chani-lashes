using ChaniLashes.Application.Features.Services.GetActiveServices;
using MediatR;

namespace ChaniLashes.Api.Endpoints;

public static class ServiceEndpoints
{
    public static IEndpointRouteBuilder MapServiceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/services")
            .WithTags("Services");

        group.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            {
                var services = await sender.Send(new GetActiveServicesQuery(), cancellationToken);
                return Results.Ok(services);
            })
            .WithName("GetActiveServices")
            .Produces<IReadOnlyList<ServiceDto>>(StatusCodes.Status200OK);

        return app;
    }
}
