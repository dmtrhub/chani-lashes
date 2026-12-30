using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Infrastructure.Persistence;

public sealed class ChaniLashesDbContext(DbContextOptions<ChaniLashesDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<AvailabilityWindow> AvailabilityWindows => Set<AvailabilityWindow>();
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();
    public DbSet<TimeOffException> TimeOffExceptions => Set<TimeOffException>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ChaniLashesDbContext).Assembly);
    }
}
