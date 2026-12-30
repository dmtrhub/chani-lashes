using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChaniLashes.Infrastructure.Persistence.Configurations;

public sealed class WorkingHoursConfiguration : IEntityTypeConfiguration<WorkingHours>
{
    public void Configure(EntityTypeBuilder<WorkingHours> builder)
    {
        builder.ToTable("working_hours", table =>
        {
            table.HasCheckConstraint(
                "ck_working_hours_valid_range",
                "\"IsClosed\" = TRUE OR \"EndTime\" > \"StartTime\"");
        });

        builder.HasKey(w => w.Id);

        builder.Property(w => w.DayOfWeek)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(w => w.StartTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(w => w.EndTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(w => w.IsClosed)
            .IsRequired();

        builder.HasIndex(w => w.DayOfWeek)
            .IsUnique()
            .HasDatabaseName("ix_working_hours_day_of_week");
    }
}
