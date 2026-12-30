using ChaniLashes.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChaniLashes.Infrastructure.Persistence.Configurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments", table =>
        {
            table.HasCheckConstraint(
                "ck_appointments_valid_range",
                "\"EndAtUtc\" > \"StartAtUtc\"");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.ServiceId)
            .IsRequired();

        builder.Property(a => a.ClientFullName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(a => a.ClientPhone)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(a => a.ClientEmail)
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(a => a.StartAtUtc)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(a => a.EndAtUtc)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.CancellationTokenHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(a => a.InternalComment)
            .HasMaxLength(1000);

        builder.Property(a => a.ReminderSentAtUtc)
            .HasColumnType("timestamptz");

        builder.Property(a => a.CreatedAtUtc)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasOne(a => a.Service)
            .WithMany()
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.CancellationTokenHash)
            .IsUnique()
            .HasDatabaseName("ix_appointments_cancellation_token_hash");

        builder.HasIndex(a => new { a.Status, a.StartAtUtc, a.EndAtUtc })
            .HasDatabaseName("ix_appointments_status_range");

        builder.HasIndex(a => a.StartAtUtc)
            .HasFilter("\"Status\" = 'Confirmed' AND \"ReminderSentAtUtc\" IS NULL")
            .HasDatabaseName("ix_appointments_pending_reminders");
    }
}
