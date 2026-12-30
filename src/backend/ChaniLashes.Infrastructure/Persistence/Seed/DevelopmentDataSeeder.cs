using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChaniLashes.Infrastructure.Persistence.Seed;

public sealed class DevelopmentDataSeeder(
    ChaniLashesDbContext dbContext,
    ILogger<DevelopmentDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var addedServices = await SeedServicesAsync(cancellationToken);
        var addedWorkingHours = await SeedWorkingHoursAsync(cancellationToken);

        if (addedServices > 0 || addedWorkingHours > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Development seed completed. Added {ServiceCount} services and {WorkingHoursCount} working hours entries.",
                addedServices,
                addedWorkingHours);
        }
        else
        {
            logger.LogInformation("Development seed skipped — data already present.");
        }
    }

    private async Task<int> SeedServicesAsync(CancellationToken cancellationToken)
    {
        var existingSlugs = await dbContext.Services
            .Select(s => s.Slug)
            .ToHashSetAsync(cancellationToken);

        var seedServices = new[]
        {
            Service.Create(
                id: Guid.Parse("11111111-1111-1111-1111-111111111101"),
                name: "Spray Tan",
                slug: "spray-tan",
                description: "Prirodan, ujednačen i blistav ten bez UV zračenja uz profesionalnu spray tan tehniku.",
                durationMinutes: 30,
                bufferMinutes: 15,
                priceRsd: 3500,
                isActive: true),
            Service.Create(
                id: Guid.Parse("11111111-1111-1111-1111-111111111102"),
                name: "Lash Lift",
                slug: "lash-lift",
                description: "Prirodno uvijanje, podizanje i bojenje trepavica za negovan i otvoren pogled.",
                durationMinutes: 60,
                bufferMinutes: 15,
                priceRsd: 3800,
                isActive: true),
            Service.Create(
                id: Guid.Parse("11111111-1111-1111-1111-111111111103"),
                name: "Brow Lift",
                slug: "brow-lift",
                description: "Laminacija, oblikovanje i bojenje obrva za puniji, uredan i postojan izgled.",
                durationMinutes: 45,
                bufferMinutes: 15,
                priceRsd: 3200,
                isActive: true)
        };

        for (var index = 0; index < seedServices.Length; index++)
            seedServices[index].SetDisplayOrder(index);

        var toAdd = seedServices
            .Where(s => !existingSlugs.Contains(s.Slug))
            .ToList();

        if (toAdd.Count > 0)
            await dbContext.Services.AddRangeAsync(toAdd, cancellationToken);

        return toAdd.Count;
    }

    private async Task<int> SeedWorkingHoursAsync(CancellationToken cancellationToken)
    {
        var existingDays = await dbContext.WorkingHours
            .Select(w => w.DayOfWeek)
            .ToHashSetAsync(cancellationToken);

        var seedHours = new[]
        {
            WorkingHours.Create(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(20, 0), isClosed: false, Guid.Parse("22222222-2222-2222-2222-222222222201")),
            WorkingHours.Create(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(20, 0), isClosed: false, Guid.Parse("22222222-2222-2222-2222-222222222202")),
            WorkingHours.Create(DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(20, 0), isClosed: false, Guid.Parse("22222222-2222-2222-2222-222222222203")),
            WorkingHours.Create(DayOfWeek.Thursday, new TimeOnly(9, 0), new TimeOnly(20, 0), isClosed: false, Guid.Parse("22222222-2222-2222-2222-222222222204")),
            WorkingHours.Create(DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(20, 0), isClosed: false, Guid.Parse("22222222-2222-2222-2222-222222222205")),
            WorkingHours.Create(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(16, 0), isClosed: false, Guid.Parse("22222222-2222-2222-2222-222222222206")),
            WorkingHours.Closed(DayOfWeek.Sunday, Guid.Parse("22222222-2222-2222-2222-222222222207"))
        };

        var toAdd = seedHours
            .Where(w => !existingDays.Contains(w.DayOfWeek))
            .ToList();

        if (toAdd.Count > 0)
            await dbContext.WorkingHours.AddRangeAsync(toAdd, cancellationToken);

        return toAdd.Count;
    }
}
