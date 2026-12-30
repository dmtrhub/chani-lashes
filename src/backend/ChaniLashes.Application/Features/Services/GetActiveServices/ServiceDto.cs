namespace ChaniLashes.Application.Features.Services.GetActiveServices;

public sealed record ServiceDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    int DurationMinutes,
    int BufferMinutes,
    int PriceRsd);
