using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChaniLashes.Infrastructure.Persistence.Configurations;

public sealed class AvailabilityWindowConfiguration : IEntityTypeConfiguration<AvailabilityWindow>
{
    public void Configure(EntityTypeBuilder<AvailabilityWindow> builder)
    {
        builder.ToTable("availability_windows", table =>
        {
            table.HasCheckConstraint(
                "ck_availability_windows_valid_range",
                "\"EndTime\" > \"StartTime\"");
        });

        builder.HasKey(window => window.Id);

        builder.Property(window => window.Date)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(window => window.StartTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(window => window.EndTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(window => window.Note)
            .HasMaxLength(300);

        builder.HasIndex(window => new { window.Date, window.StartTime })
            .HasDatabaseName("ix_availability_windows_date_start_time");
    }
}
