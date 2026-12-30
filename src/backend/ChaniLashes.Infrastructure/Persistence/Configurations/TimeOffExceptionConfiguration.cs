using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChaniLashes.Infrastructure.Persistence.Configurations;

public sealed class TimeOffExceptionConfiguration : IEntityTypeConfiguration<TimeOffException>
{
    public void Configure(EntityTypeBuilder<TimeOffException> builder)
    {
        builder.ToTable("time_off_exceptions", table =>
        {
            table.HasCheckConstraint(
                "ck_time_off_exceptions_valid_range",
                "\"EndAtUtc\" > \"StartAtUtc\"");
        });

        builder.HasKey(t => t.Id);

        builder.Property(t => t.StartAtUtc)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(t => t.EndAtUtc)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(t => t.Reason)
            .HasMaxLength(300)
            .IsRequired();

        builder.HasIndex(t => new { t.StartAtUtc, t.EndAtUtc })
            .HasDatabaseName("ix_time_off_exceptions_range");
    }
}
