using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Domain.Entities;
using ChaniLashes.Domain.Enums;
using ChaniLashes.Domain.Exceptions;
using ChaniLashes.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Api.Endpoints;

public static partial class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/admin/auth/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting("admin-login")
            .WithTags("Admin authentication")
            .Produces<AdminSessionDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status429TooManyRequests);

        var group = app.MapGroup("/api/admin")
            .RequireAuthorization(policy => policy.RequireRole("Admin"))
            .WithTags("Admin");

        group.MapGet("/auth/me", (ClaimsPrincipal user) =>
                Results.Ok(new AdminSessionDto(user.Identity?.Name ?? string.Empty)))
            .WithName("GetAdminSession")
            .Produces<AdminSessionDto>();

        group.MapPost("/auth/logout", async (HttpContext context) =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.NoContent();
            })
            .WithName("AdminLogout")
            .Produces(StatusCodes.Status204NoContent);

        MapAppointmentRoutes(group);
        MapServiceRoutes(group);
        MapAvailabilityBlockRoutes(group);
        AvailabilityWindowEndpoints.MapAvailabilityWindowRoutes(group);
        return app;
    }

    private static async Task<IResult> LoginAsync(
        [FromBody] AdminLoginRequest request,
        HttpContext context,
        IConfiguration configuration,
        TimeProvider timeProvider)
    {
        var configuredUsername = configuration["Admin:Username"];
        var configuredPassword = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(configuredUsername) || string.IsNullOrWhiteSpace(configuredPassword))
        {
            return Results.Problem(
                title: "Admin nalog nije podešen.",
                detail: "Podesite Admin__Username i Admin__Password promenljive okruženja.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password) ||
            request.Username.Length > 254 || request.Password.Length > 1024 ||
            !FixedTimeEquals(request.Username.Trim(), configuredUsername) ||
            !FixedTimeEquals(request.Password, configuredPassword))
        {
            return Results.Unauthorized();
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, configuredUsername),
            new Claim(ClaimTypes.Role, "Admin")
        ],
        CookieAuthenticationDefaults.AuthenticationScheme);

        await context.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = timeProvider.GetUtcNow().AddHours(8),
                AllowRefresh = true
            });

        return Results.Ok(new AdminSessionDto(configuredUsername));
    }

    private static bool FixedTimeEquals(string supplied, string configured)
    {
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
        var configuredBytes = Encoding.UTF8.GetBytes(configured);
        return CryptographicOperations.FixedTimeEquals(suppliedBytes, configuredBytes);
    }

    private static void MapAppointmentRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/appointments", async (
                [FromQuery] DateOnly? from,
                [FromQuery] DateOnly? to,
                [FromQuery] string? status,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                if (from is not null && to is not null && from > to)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["to"] = ["Krajnji datum mora biti isti ili nakon početnog datuma."] });

                AppointmentStatus? statusFilter = null;
                if (!string.IsNullOrWhiteSpace(status))
                {
                    if (!Enum.TryParse<AppointmentStatus>(status, ignoreCase: true, out var parsedStatus) ||
                        !Enum.IsDefined(parsedStatus))
                    {
                        return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Izabrani status nije podržan."] });
                    }

                    statusFilter = parsedStatus;
                }

                var query = dbContext.Appointments
                    .AsNoTracking()
                    .Include(appointment => appointment.Service)
                    .AsQueryable();

                if (from is not null)
                    query = query.Where(appointment => appointment.StartAtUtc >= SalonTimeZone.ToUtc(from.Value, TimeOnly.MinValue));

                if (to is not null)
                    query = query.Where(appointment => appointment.StartAtUtc < SalonTimeZone.ToUtc(to.Value.AddDays(1), TimeOnly.MinValue));

                if (statusFilter is not null)
                    query = query.Where(appointment => appointment.Status == statusFilter);

                var appointmentRows = await query
                    .OrderBy(appointment => appointment.StartAtUtc)
                    .ToListAsync(cancellationToken);
                var appointments = appointmentRows.Select(appointment =>
                {
                    var localStart = SalonTimeZone.ToBelgradeLocal(appointment.StartAtUtc);
                    var localEnd = SalonTimeZone.ToBelgradeLocal(appointment.EndAtUtc);
                    return new AdminAppointmentDto(
                        appointment.Id,
                        appointment.ClientFullName,
                        appointment.ClientPhone,
                        appointment.ClientEmail,
                        appointment.ServiceId,
                        appointment.Service?.Name ?? string.Empty,
                        appointment.StartAtUtc,
                        appointment.EndAtUtc,
                        DateOnly.FromDateTime(localStart.DateTime),
                        TimeOnly.FromDateTime(localStart.DateTime),
                        TimeOnly.FromDateTime(localEnd.DateTime),
                        appointment.Status,
                        appointment.InternalComment);
                }).ToList();

                return Results.Ok(appointments);
            })
            .WithName("GetAdminAppointments")
            .Produces<IReadOnlyList<AdminAppointmentDto>>();

        group.MapPatch("/appointments/{id:guid}/status", async (
                Guid id,
                [FromBody] AdminAppointmentStatusRequest request,
                IValidator<AdminAppointmentStatusRequest> validator,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var validation = await validator.ValidateAsync(request, cancellationToken);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                if (!Enum.TryParse<AppointmentStatus>(request.Status, ignoreCase: true, out var targetStatus) ||
                    !Enum.IsDefined(targetStatus))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Izabrani status nije podržan."] });
                }

                var appointment = await dbContext.Appointments
                    .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
                if (appointment is null)
                    return Results.NotFound();

                if (appointment.Status != targetStatus)
                {
                    if (appointment.Status != AppointmentStatus.Confirmed)
                        throw new ConflictException("Status završenog ili otkazanog termina ne može se promeniti.", "appointment_status_transition_invalid");

                    if (targetStatus == AppointmentStatus.Cancelled)
                        appointment.Cancel();
                    else if (targetStatus == AppointmentStatus.Completed)
                        appointment.Complete();
                    else
                        throw new ConflictException("Nije moguće vratiti termin u prethodni status.", "appointment_status_transition_invalid");
                }

                appointment.SetInternalComment(request.InternalComment);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.Ok(new { appointment.Id, appointment.Status, appointment.InternalComment });
            })
            .WithName("UpdateAdminAppointmentStatus")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
    }

    private static void MapServiceRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/services", async (ChaniLashesDbContext dbContext, CancellationToken cancellationToken) =>
            {
                var services = await dbContext.Services
                    .AsNoTracking()
                    .OrderBy(service => service.DisplayOrder)
                    .ThenBy(service => service.Name)
                    .Select(service => new AdminServiceDto(
                        service.Id,
                        service.Name,
                        service.Description,
                        service.DurationMinutes,
                        service.BufferMinutes,
                        service.PriceRsd,
                        service.DisplayOrder,
                        service.IsActive))
                    .ToListAsync(cancellationToken);
                return Results.Ok(services);
            })
            .WithName("GetAdminServices")
            .Produces<IReadOnlyList<AdminServiceDto>>();

        group.MapPost("/services", async (
                [FromBody] AdminServiceRequest request,
                IValidator<AdminServiceRequest> validator,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var validation = await validator.ValidateAsync(request, cancellationToken);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var slug = await CreateUniqueSlugAsync(dbContext, request.Name, null, cancellationToken);
                var displayOrder = request.DisplayOrder ??
                    ((await dbContext.Services.Select(service => (int?)service.DisplayOrder).MaxAsync(cancellationToken)) ?? -1) + 1;
                var service = Service.Create(
                    request.Name,
                    slug,
                    request.Description ?? string.Empty,
                    request.DurationMinutes,
                    request.BufferMinutes,
                    request.PriceRsd,
                    request.IsActive);
                service.SetDisplayOrder(displayOrder);

                dbContext.Services.Add(service);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.Created($"/api/admin/services/{service.Id}", ToAdminServiceDto(service));
            })
            .WithName("CreateAdminService")
            .Produces<AdminServiceDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/services/{id:guid}", async (
                Guid id,
                [FromBody] AdminServiceRequest request,
                IValidator<AdminServiceRequest> validator,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var validation = await validator.ValidateAsync(request, cancellationToken);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var service = await dbContext.Services.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
                if (service is null)
                    return Results.NotFound();

                service.UpdateDetails(
                    request.Name,
                    await CreateUniqueSlugAsync(dbContext, request.Name, id, cancellationToken),
                    request.Description ?? string.Empty,
                    request.DurationMinutes,
                    request.BufferMinutes,
                    request.PriceRsd,
                    request.IsActive);
                service.SetDisplayOrder(request.DisplayOrder ?? service.DisplayOrder);

                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.Ok(ToAdminServiceDto(service));
            })
            .WithName("UpdateAdminService")
            .Produces<AdminServiceDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPatch("/services/{id:guid}/active", async (
                Guid id,
                [FromBody] AdminServiceActiveRequest request,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var service = await dbContext.Services.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
                if (service is null)
                    return Results.NotFound();

                service.SetActive(request.IsActive);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.Ok(ToAdminServiceDto(service));
            })
            .WithName("SetAdminServiceActive")
            .Produces<AdminServiceDto>()
            .Produces(StatusCodes.Status404NotFound);
    }

    private static void MapAvailabilityBlockRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/availability-blocks", async (
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var blockRows = await dbContext.TimeOffExceptions
                    .AsNoTracking()
                    .OrderBy(block => block.StartAtUtc)
                    .ToListAsync(cancellationToken);
                var blocks = blockRows.Select(ToAvailabilityBlockDto).ToList();
                return Results.Ok(blocks);
            })
            .WithName("GetAdminAvailabilityBlocks")
            .Produces<IReadOnlyList<AdminAvailabilityBlockDto>>();

        group.MapPost("/availability-blocks", async (
                [FromBody] AdminAvailabilityBlockRequest request,
                IValidator<AdminAvailabilityBlockRequest> validator,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var validation = await validator.ValidateAsync(request, cancellationToken);
                if (!validation.IsValid)
                    return Results.ValidationProblem(validation.ToDictionary());

                var start = SalonTimeZone.ToUtc(request.Date, request.StartTime ?? TimeOnly.MinValue);
                var end = request.EndTime is null
                    ? SalonTimeZone.ToUtc(request.Date.AddDays(1), TimeOnly.MinValue)
                    : SalonTimeZone.ToUtc(request.Date, request.EndTime.Value);
                if (end <= start)
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["endTime"] = ["Vreme završetka mora biti nakon vremena početka."] });
                }

                var block = TimeOffException.Create(start, end, request.Reason ?? string.Empty);
                dbContext.TimeOffExceptions.Add(block);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.Created($"/api/admin/availability-blocks/{block.Id}", ToAvailabilityBlockDto(block));
            })
            .WithName("CreateAdminAvailabilityBlock")
            .Produces<AdminAvailabilityBlockDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapDelete("/availability-blocks/{id:guid}", async (
                Guid id,
                ChaniLashesDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var block = await dbContext.TimeOffExceptions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
                if (block is null)
                    return Results.NotFound();

                dbContext.TimeOffExceptions.Remove(block);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Results.NoContent();
            })
            .WithName("DeleteAdminAvailabilityBlock")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<string> CreateUniqueSlugAsync(
        ChaniLashesDbContext dbContext,
        string name,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var baseSlug = CreateSlug(name);
        if (string.IsNullOrEmpty(baseSlug))
            baseSlug = "usluga";
        if (baseSlug.Length > 110)
            baseSlug = baseSlug[..110].TrimEnd('-');
        var slug = baseSlug;
        var suffix = 2;
        while (await dbContext.Services.AnyAsync(
                   service => service.Slug == slug && service.Id != excludedId,
                   cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        return slug;
    }

    private static string CreateSlug(string value)
    {
        var normalized = value.Trim().ToLowerInvariant()
            .Replace("đ", "d", StringComparison.Ordinal)
            .Normalize(NormalizationForm.FormD);
        var characters = normalized
            .Where(character => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) !=
                                System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray();
        return SlugSeparatorRegex().Replace(new string(characters), "-").Trim('-');
    }

    private static AdminServiceDto ToAdminServiceDto(Service service) =>
        new(service.Id, service.Name, service.Description, service.DurationMinutes, service.BufferMinutes,
            service.PriceRsd, service.DisplayOrder, service.IsActive);

    private static AdminAvailabilityBlockDto ToAvailabilityBlockDto(TimeOffException block)
    {
        var localStart = SalonTimeZone.ToBelgradeLocal(block.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(block.EndAtUtc);
        return new AdminAvailabilityBlockDto(
            block.Id,
            block.StartAtUtc,
            block.EndAtUtc,
            DateOnly.FromDateTime(localStart.DateTime),
            TimeOnly.FromDateTime(localStart.DateTime),
            TimeOnly.FromDateTime(localEnd.DateTime),
            block.Reason);
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex SlugSeparatorRegex();
}

public sealed record AdminLoginRequest(string? Username, string? Password);
public sealed record AdminSessionDto(string Username);
public sealed record AdminAppointmentDto(
    Guid Id,
    string ClientFullName,
    string ClientPhone,
    string ClientEmail,
    Guid ServiceId,
    string ServiceName,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    AppointmentStatus Status,
    string? InternalComment);
public sealed record AdminAppointmentStatusRequest(string Status, string? InternalComment);
public sealed record AdminServiceDto(
    Guid Id,
    string Name,
    string Description,
    int DurationMinutes,
    int BufferMinutes,
    int PriceRsd,
    int DisplayOrder,
    bool IsActive);
public sealed record AdminServiceRequest(
    string Name,
    string? Description,
    int DurationMinutes,
    int BufferMinutes,
    int PriceRsd,
    int? DisplayOrder,
    bool IsActive);
public sealed record AdminServiceActiveRequest(bool IsActive);
public sealed record AdminAvailabilityBlockDto(
    Guid Id,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    string Reason);
public sealed record AdminAvailabilityBlockRequest(
    DateOnly Date,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Reason);

public sealed class AdminAppointmentStatusRequestValidator : AbstractValidator<AdminAppointmentStatusRequest>
{
    public AdminAppointmentStatusRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => Enum.TryParse<AppointmentStatus>(status, true, out var parsed) && Enum.IsDefined(parsed))
            .WithMessage("Izabrani status nije podržan.");
        RuleFor(request => request.InternalComment).MaximumLength(1000);
    }
}

public sealed class AdminServiceRequestValidator : AbstractValidator<AdminServiceRequest>
{
    public AdminServiceRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(120);
        RuleFor(request => request.Description).MaximumLength(1000);
        RuleFor(request => request.DurationMinutes).InclusiveBetween(1, 720);
        RuleFor(request => request.BufferMinutes).InclusiveBetween(0, 240);
        RuleFor(request => request.PriceRsd).GreaterThanOrEqualTo(0);
        RuleFor(request => request.DisplayOrder).GreaterThanOrEqualTo(0).When(request => request.DisplayOrder.HasValue);
    }
}

public sealed class AdminAvailabilityBlockRequestValidator : AbstractValidator<AdminAvailabilityBlockRequest>
{
    public AdminAvailabilityBlockRequestValidator()
    {
        RuleFor(request => request.Date).NotEqual(default(DateOnly));
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(300);
        RuleFor(request => request)
            .Must(request => request.StartTime.HasValue == request.EndTime.HasValue)
            .WithMessage("Unesite oba vremena ili ostavite oba prazna za blokadu celog dana.");
    }
}
