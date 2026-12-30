using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Domain.Entities;
using ChaniLashes.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Api.Endpoints;

public static class AvailabilityWindowEndpoints
{
    public static void MapAvailabilityWindowRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/availability-windows", async (
                [FromQuery] DateOnly from,
                [FromQuery] DateOnly to,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                if (!IsValidRange(from, to))
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["to"] = ["Unesite ispravan period od najviše 366 dana."]
                    });

                var windowRows = await dbContext.AvailabilityWindows
                    .AsNoTracking()
                    .Where(window => window.Date >= from && window.Date <= to)
                    .OrderBy(window => window.Date)
                    .ThenBy(window => window.StartTime)
                    .ToListAsync(cancellationToken);

                return Results.Ok(windowRows.Select(ToDto).ToArray());
            })
            .WithName("GetAdminAvailabilityWindows")
            .Produces<IReadOnlyList<AdminAvailabilityWindowDto>>()
            .ProducesValidationProblem();

        group.MapPost("/availability-windows", async (
                [FromBody] AdminAvailabilityWindowRequest request,
                IValidator<AdminAvailabilityWindowRequest> validator,
                ChaniLashesDbContext dbContext,
                IBookingTransactionManager transactionManager,
                CancellationToken cancellationToken) =>
            {
                var validation = await validator.ValidateAsync(request, cancellationToken);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var dates = ResolveDates(request);
                var created = await transactionManager.ExecuteInBookingLockAsync(async token =>
                {
                    var existing = await dbContext.AvailabilityWindows
                        .Where(window => dates.Contains(window.Date))
                        .ToListAsync(token);

                    var overlap = dates.FirstOrDefault(date => existing.Any(window =>
                        window.Date == date &&
                        request.StartTime < window.EndTime &&
                        window.StartTime < request.EndTime));

                    if (overlap != default)
                        return (ConflictDate: (DateOnly?)overlap, Windows: Array.Empty<AvailabilityWindow>());

                    var windows = dates
                        .Select(date => AvailabilityWindow.Create(
                            date,
                            request.StartTime,
                            request.EndTime,
                            request.Note))
                        .ToArray();

                    dbContext.AvailabilityWindows.AddRange(windows);
                    await dbContext.SaveChangesAsync(token);
                    return (ConflictDate: (DateOnly?)null, Windows: windows);
                }, cancellationToken);

                if (created.ConflictDate is { } conflictDate)
                {
                    return Results.Problem(
                        title: "Termin rada se preklapa.",
                        detail: $"Već postoji radni termin koji se preklapa za {conflictDate:yyyy-MM-dd}.",
                        statusCode: StatusCodes.Status409Conflict);
                }

                return Results.Created(
                    "/api/admin/availability-windows",
                    created.Windows.Select(ToDto).ToArray());
            })
            .WithName("CreateAdminAvailabilityWindows")
            .Produces<IReadOnlyList<AdminAvailabilityWindowDto>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/availability-windows/{id:guid}", async (
                Guid id,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var window = await dbContext.AvailabilityWindows
                    .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
                if (window is null)
                    return Results.NotFound();

                dbContext.AvailabilityWindows.Remove(window);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.NoContent();
            })
            .WithName("DeleteAdminAvailabilityWindow")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static bool IsValidRange(DateOnly from, DateOnly to) =>
        from != default && to >= from && to.DayNumber - from.DayNumber < 366;

    private static DateOnly[] ResolveDates(AdminAvailabilityWindowRequest request)
    {
        if (request.Dates is { Count: > 0 })
            return request.Dates.Distinct().Order().ToArray();

        var dates = new List<DateOnly>();
        for (var date = request.FromDate!.Value; date <= request.ToDate!.Value; date = date.AddDays(1))
        {
            if (request.DaysOfWeek!.Contains(date.DayOfWeek))
                dates.Add(date);
        }

        return dates.ToArray();
    }

    private static AdminAvailabilityWindowDto ToDto(AvailabilityWindow window) =>
        new(window.Id, window.Date, window.StartTime, window.EndTime, window.Note);
}

public sealed record AdminAvailabilityWindowDto(
    Guid Id,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Note);

public sealed record AdminAvailabilityWindowRequest(
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Note,
    IReadOnlyList<DateOnly>? Dates,
    DateOnly? FromDate,
    DateOnly? ToDate,
    IReadOnlyList<DayOfWeek>? DaysOfWeek);

public sealed class AdminAvailabilityWindowRequestValidator : AbstractValidator<AdminAvailabilityWindowRequest>
{
    public AdminAvailabilityWindowRequestValidator()
    {
        RuleFor(request => request.EndTime)
            .GreaterThan(request => request.StartTime)
            .WithMessage("Vreme završetka mora biti nakon vremena početka.");
        RuleFor(request => request.Note).MaximumLength(300);
        RuleFor(request => request)
            .Must(HasOneValidDateSelection)
            .WithMessage("Izaberite datume ili period i najmanje jedan dan u nedelji.");
        RuleFor(request => request.Dates)
            .Must(dates => dates is null || (dates.Count is > 0 and <= 366 &&
                dates.All(date => date != default) && dates.Distinct().Count() == dates.Count))
            .WithMessage("Izabrani datumi moraju biti jedinstveni i ne sme ih biti više od 366.");
        RuleFor(request => request)
            .Must(request => request.FromDate is null || request.ToDate is null ||
                IsValidRequestRange(request.FromDate.Value, request.ToDate.Value))
            .WithMessage("Period mora imati najviše 366 dana i ispravan redosled datuma.");
        RuleFor(request => request)
            .Must(ContainsSelectedWeekday)
            .WithMessage("Izabrani dani se ne pojavljuju u ovom periodu.");
        RuleFor(request => request.DaysOfWeek)
            .Must(days => days is null || (days.Count is > 0 &&
                days.All(day => Enum.IsDefined(day)) && days.Distinct().Count() == days.Count))
            .WithMessage("Izaberite jedinstvene i ispravne dane u nedelji.");
    }

    private static bool HasOneValidDateSelection(AdminAvailabilityWindowRequest request)
    {
        var hasDates = request.Dates is { Count: > 0 };
        var hasPeriod = request.FromDate.HasValue || request.ToDate.HasValue || request.DaysOfWeek is { Count: > 0 };
        return hasDates != hasPeriod &&
            (hasDates || (request.FromDate.HasValue && request.ToDate.HasValue && request.DaysOfWeek is { Count: > 0 }));
    }

    private static bool IsValidRequestRange(DateOnly from, DateOnly to) =>
        from != default && to >= from && to.DayNumber - from.DayNumber < 366;

    private static bool ContainsSelectedWeekday(AdminAvailabilityWindowRequest request)
    {
        if (request.FromDate is not { } from || request.ToDate is not { } to ||
            request.DaysOfWeek is not { Count: > 0 } days ||
            !IsValidRequestRange(from, to))
        {
            return true;
        }

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (days.Contains(date.DayOfWeek))
                return true;
        }

        return false;
    }
}
