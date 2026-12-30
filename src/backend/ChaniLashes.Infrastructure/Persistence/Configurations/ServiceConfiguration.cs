using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChaniLashes.Infrastructure.Persistence.Configurations;

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("services", table =>
        {
            table.HasCheckConstraint("ck_services_duration_positive", "\"DurationMinutes\" > 0");
            table.HasCheckConstraint("ck_services_buffer_non_negative", "\"BufferMinutes\" >= 0");
            table.HasCheckConstraint("ck_services_price_non_negative", "\"PriceRsd\" >= 0");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(s => s.Slug)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(s => s.Description)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(s => s.DurationMinutes)
            .IsRequired();

        builder.Property(s => s.BufferMinutes)
            .IsRequired();

        builder.Property(s => s.PriceRsd)
            .IsRequired();

        builder.Property(s => s.DisplayOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(s => s.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Ignore(s => s.TotalBlockedMinutes);

        builder.HasIndex(s => s.Slug)
            .IsUnique()
            .HasDatabaseName("ix_services_slug");

        builder.HasIndex(s => s.IsActive)
            .HasDatabaseName("ix_services_is_active");
    }
}
