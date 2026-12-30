using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Domain.Entities;
using ChaniLashes.Infrastructure.BackgroundJobs;
using ChaniLashes.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChaniLashes.IntegrationTests;

public sealed class ReminderBackgroundServiceTests
{
    [Fact]
    public async Task ProcessDueRemindersAsync_SendsOnlyWithin55To65MinWindow_IsIdempotent_AndIsolatesFailures()
    {
        var nowUtc = new DateTimeOffset(2027, 3, 10, 10, 0, 0, TimeSpan.Zero);
        var dbName = $"ReminderServiceTest_{Guid.NewGuid():N}";
        var failingEmail = "fail@example.com";
        var fakeEmailSender = new SelectiveFailingEmailSender(failingEmail);

        var services = new ServiceCollection();
        services.AddDbContext<ChaniLashesDbContext>(options => options.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ChaniLashesDbContext>());
        services.AddSingleton<IEmailSender>(fakeEmailSender);

        await using var provider = services.BuildServiceProvider();

        var serviceEntity = Service.Create("Spray Tan", "spray-tan", "Ten", 30, 15, 3500);
        var dueOk = Appointment.Create(serviceEntity.Id, "Ana", "+381641111111", "ana@example.com", nowUtc.AddMinutes(60), nowUtc.AddMinutes(105), "hash1", nowUtc.AddDays(-1));
        var dueFail = Appointment.Create(serviceEntity.Id, "Maja", "+381642222222", failingEmail, nowUtc.AddMinutes(58), nowUtc.AddMinutes(103), "hash2", nowUtc.AddDays(-1));
        var dueAlsoOk = Appointment.Create(serviceEntity.Id, "Sara", "+381643333333", "sara@example.com", nowUtc.AddMinutes(65), nowUtc.AddMinutes(110), "hash3", nowUtc.AddDays(-1));
        var tooSoon = Appointment.Create(serviceEntity.Id, "TooSoon", "+381644444444", "soon@example.com", nowUtc.AddMinutes(54), nowUtc.AddMinutes(99), "hash4", nowUtc.AddDays(-1));
        var tooLate = Appointment.Create(serviceEntity.Id, "TooLate", "+381645555555", "late@example.com", nowUtc.AddMinutes(66), nowUtc.AddMinutes(111), "hash5", nowUtc.AddDays(-1));
        var cancelled = Appointment.Create(serviceEntity.Id, "Cancelled", "+381646666666", "cancelled@example.com", nowUtc.AddMinutes(60), nowUtc.AddMinutes(105), "hash6", nowUtc.AddDays(-1));
        cancelled.Cancel();
        var alreadyReminded = Appointment.Create(serviceEntity.Id, "Already", "+381647777777", "already@example.com", nowUtc.AddMinutes(60), nowUtc.AddMinutes(105), "hash7", nowUtc.AddDays(-1));
        alreadyReminded.MarkReminderSent(nowUtc.AddMinutes(-3));

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChaniLashesDbContext>();
            db.Services.Add(serviceEntity);
            db.Appointments.AddRange(dueOk, dueFail, dueAlsoOk, tooSoon, tooLate, cancelled, alreadyReminded);
            await db.SaveChangesAsync();
        }

        var job = new ReminderBackgroundService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new FixedTimeProvider(nowUtc),
            NullLogger<ReminderBackgroundService>.Instance);

        var firstRunSent = await job.ProcessDueRemindersAsync(CancellationToken.None);

        Assert.Equal(2, firstRunSent);
        Assert.Equal(["ana@example.com", "sara@example.com"], fakeEmailSender.SentTo.OrderBy(x => x).ToList());

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChaniLashesDbContext>();
            Assert.NotNull((await db.Appointments.FindAsync(dueOk.Id))!.ReminderSentAtUtc);
            Assert.NotNull((await db.Appointments.FindAsync(dueAlsoOk.Id))!.ReminderSentAtUtc);
            Assert.Null((await db.Appointments.FindAsync(dueFail.Id))!.ReminderSentAtUtc);
        }

        // Second run must not re-send to already-reminded appointments (only retries the failed one)
        fakeEmailSender.ShouldFail = false;
        fakeEmailSender.SentTo.Clear();

        var secondRunSent = await job.ProcessDueRemindersAsync(CancellationToken.None);
        Assert.Equal(1, secondRunSent);
        Assert.Equal([failingEmail], fakeEmailSender.SentTo);

        // Third run sends nothing
        var thirdRunSent = await job.ProcessDueRemindersAsync(CancellationToken.None);
        Assert.Equal(0, thirdRunSent);
    }

    private sealed class SelectiveFailingEmailSender(string failEmail) : IEmailSender
    {
        public bool ShouldFail { get; set; } = true;
        public List<string> SentTo { get; } = [];

        public Task SendBookingConfirmationAsync(BookingConfirmationEmail email, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendBookingCancelledAsync(BookingCancelledEmail email, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SendReminderAsync(BookingReminderEmail email, CancellationToken cancellationToken = default)
        {
            if (ShouldFail && email.ClientEmail == failEmail)
                throw new InvalidOperationException("Simulated SMTP failure.");

            SentTo.Add(email.ClientEmail);
            return Task.CompletedTask;
        }

        public Task SendAdminNotificationAsync(AdminAppointmentNotificationEmail email, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
