using ChaniLashes.Domain.Entities;
using ChaniLashes.Domain.Enums;
using ChaniLashes.Domain.Exceptions;

namespace ChaniLashes.UnitTests.Domain;

public sealed class DomainEntitiesTests
{
    [Fact]
    public void Service_Create_NormalizesFieldsAndComputesTotalBlockedMinutes()
    {
        var service = Service.Create(
            name: "  Lash Lift  ",
            slug: "  LASH-LIFT  ",
            description: "  Podizanje trepavica  ",
            durationMinutes: 60,
            bufferMinutes: 15,
            priceRsd: 3800);

        Assert.NotEqual(Guid.Empty, service.Id);
        Assert.Equal("Lash Lift", service.Name);
        Assert.Equal("lash-lift", service.Slug);
        Assert.Equal("Podizanje trepavica", service.Description);
        Assert.Equal(75, service.TotalBlockedMinutes);
        Assert.True(service.IsActive);
        service.SetDisplayOrder(2);
        Assert.Equal(2, service.DisplayOrder);
    }

    [Theory]
    [InlineData("", "slug", 30, 15, 3500)]
    [InlineData("Spray Tan", "", 30, 15, 3500)]
    [InlineData("Spray Tan", "spray-tan", 0, 15, 3500)]
    [InlineData("Spray Tan", "spray-tan", 30, -5, 3500)]
    [InlineData("Spray Tan", "spray-tan", 30, 15, -100)]
    public void Service_Create_InvalidValues_ThrowsDomainValidationException(
        string name,
        string slug,
        int duration,
        int buffer,
        int price)
    {
        Assert.Throws<DomainValidationException>(() =>
            Service.Create(name, slug, "desc", duration, buffer, price));
    }

    [Fact]
    public void Service_SetDisplayOrder_RejectsNegativeValues()
    {
        var service = Service.Create("Tretman", "tretman", "Opis", 30, 0, 1000);

        Assert.Throws<DomainValidationException>(() => service.SetDisplayOrder(-1));
    }

    [Fact]
    public void WorkingHours_Create_ClosedDay_ClearsStartAndEndTimes()
    {
        var hours = WorkingHours.Closed(DayOfWeek.Sunday);

        Assert.True(hours.IsClosed);
        Assert.Equal(TimeOnly.MinValue, hours.StartTime);
        Assert.Equal(TimeOnly.MinValue, hours.EndTime);
    }

    [Fact]
    public void WorkingHours_Create_EndBeforeStart_ThrowsDomainValidationException()
    {
        Assert.Throws<DomainValidationException>(() =>
            WorkingHours.Create(DayOfWeek.Monday, new TimeOnly(18, 0), new TimeOnly(9, 0)));
    }

    [Fact]
    public void TimeOffException_Create_ConvertsOffsetsToUtc()
    {
        var start = new DateTimeOffset(2027, 1, 10, 10, 0, 0, TimeSpan.FromHours(1));
        var end = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.FromHours(1));

        var exception = TimeOffException.Create(start, end, "Praznik");

        Assert.Equal(TimeSpan.Zero, exception.StartAtUtc.Offset);
        Assert.Equal(TimeSpan.Zero, exception.EndAtUtc.Offset);
        Assert.Equal(9, exception.StartAtUtc.Hour);
        Assert.Equal(11, exception.EndAtUtc.Hour);
    }

    [Fact]
    public void Appointment_Create_NormalizesUtcAndEmailAndSetsConfirmedStatus()
    {
        var start = new DateTimeOffset(2027, 2, 1, 14, 0, 0, TimeSpan.FromHours(1));
        var end = start.AddMinutes(75);
        var created = new DateTimeOffset(2027, 1, 25, 12, 0, 0, TimeSpan.FromHours(1));

        var appointment = Appointment.Create(
            serviceId: Guid.NewGuid(),
            clientFullName: "  Ana Petrović  ",
            clientPhone: "  +381641234567  ",
            clientEmail: "  ANA@Example.COM ",
            startAtUtc: start,
            endAtUtc: end,
            cancellationTokenHash: "sha256-hash-value",
            createdAtUtc: created);

        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
        Assert.Equal("Ana Petrović", appointment.ClientFullName);
        Assert.Equal("+381641234567", appointment.ClientPhone);
        Assert.Equal("ana@example.com", appointment.ClientEmail);
        Assert.Equal(TimeSpan.Zero, appointment.StartAtUtc.Offset);
        Assert.Equal(TimeSpan.Zero, appointment.EndAtUtc.Offset);
        Assert.Equal(TimeSpan.Zero, appointment.CreatedAtUtc.Offset);
        Assert.Null(appointment.ReminderSentAtUtc);
        appointment.SetInternalComment("  Pozvati pre dolaska  ");
        Assert.Equal("Pozvati pre dolaska", appointment.InternalComment);
    }

    [Fact]
    public void Appointment_LifecycleTransitions_EnforceRulesAndIdempotency()
    {
        var start = DateTimeOffset.UtcNow.AddDays(2);
        var appointment = Appointment.Create(
            Guid.NewGuid(),
            "Jelena Marković",
            "+381601234567",
            "jelena@example.com",
            start,
            start.AddMinutes(45),
            "hash-1",
            DateTimeOffset.UtcNow);

        var reminderTime = DateTimeOffset.UtcNow;
        appointment.MarkReminderSent(reminderTime);
        appointment.MarkReminderSent(reminderTime.AddMinutes(10));
        Assert.Equal(reminderTime, appointment.ReminderSentAtUtc);

        appointment.Cancel();
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
        Assert.Throws<ConflictException>(() => appointment.Complete());

        var completedAppointment = Appointment.Create(
            Guid.NewGuid(),
            "Mina Nikolić",
            "+381611234567",
            "mina@example.com",
            start,
            start.AddMinutes(45),
            "hash-2",
            DateTimeOffset.UtcNow);

        completedAppointment.Complete();
        Assert.Equal(AppointmentStatus.Completed, completedAppointment.Status);
        Assert.Throws<ConflictException>(() => completedAppointment.Cancel());
    }
}
