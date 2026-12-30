using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Service> Services { get; }
    DbSet<AvailabilityWindow> AvailabilityWindows { get; }
    DbSet<WorkingHours> WorkingHours { get; }
    DbSet<TimeOffException> TimeOffExceptions { get; }
    DbSet<Appointment> Appointments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
