using ChaniLashes.Application.Features.Appointments.CancelAppointment;
using ChaniLashes.Application.Features.Appointments.CreateAppointment;
using ChaniLashes.Application.Features.Appointments.GetCancelPreview;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ChaniLashes.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/appointments")
            .WithTags("Appointments");

        group.MapPost("/", async (
                [FromBody] CreateAppointmentCommand command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var appointment = await sender.Send(command, cancellationToken);
                return Results.Created($"/api/appointments/{appointment.Id}", appointment);
            })
            .WithName("CreateAppointment")
            .Produces<AppointmentDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/cancel-preview", async (
                [FromQuery] string? token,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var preview = await sender.Send(new GetCancelPreviewQuery(token ?? string.Empty), cancellationToken);
                return Results.Ok(preview);
            })
            .WithName("GetCancelAppointmentPreview")
            .Produces<CancelAppointmentPreviewDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/cancel", async (
                [FromBody] CancelAppointmentRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(
                    new CancelAppointmentCommand(request.Token ?? string.Empty),
                    cancellationToken);
                return Results.Ok(result);
            })
            .WithName("CancelAppointment")
            .Produces<CancelAppointmentResultDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    public sealed record CancelAppointmentRequest(string? Token);
}
