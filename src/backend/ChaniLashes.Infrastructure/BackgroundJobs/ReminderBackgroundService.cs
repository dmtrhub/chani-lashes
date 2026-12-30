using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ChaniLashes.Infrastructure.BackgroundJobs;

public sealed class ReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ReminderBackgroundService> logger) : BackgroundService
{
    public static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(3);
    public static readonly TimeSpan WindowStartOffset = TimeSpan.FromMinutes(55);
    public static readonly TimeSpan WindowEndOffset = TimeSpan.FromMinutes(65);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "ReminderBackgroundService started (interval: {IntervalMinutes} min, window: +{StartMin}..+{EndMin} min).",
            PollInterval.TotalMinutes,
            WindowStartOffset.TotalMinutes,
            WindowEndOffset.TotalMinutes);

        using var timer = new PeriodicTimer(PollInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessDueRemindersAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("ReminderBackgroundService stopped gracefully.");
        }
    }

    public async Task<int> ProcessDueRemindersAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

            var nowUtc = timeProvider.GetUtcNow();
            var windowStart = nowUtc.Add(WindowStartOffset);
            var windowEnd = nowUtc.Add(WindowEndOffset);

            var dueAppointments = await dbContext.Appointments
                .Include(a => a.Service)
                .Where(a =>
                    a.Status == AppointmentStatus.Confirmed &&
                    a.ReminderSentAtUtc == null &&
                    a.StartAtUtc >= windowStart &&
                    a.StartAtUtc <= windowEnd)
                .OrderBy(a => a.StartAtUtc)
                .ToListAsync(cancellationToken);

            if (dueAppointments.Count == 0)
            {
                logger.LogDebug(
                    "No pending appointment reminders found for window {WindowStart}..{WindowEnd}.",
                    windowStart,
                    windowEnd);
                return 0;
            }

            logger.LogInformation(
                "Found {Count} appointment(s) due for 1-hour reminder ({WindowStart}..{WindowEnd}).",
                dueAppointments.Count,
                windowStart,
                windowEnd);

            var sentCount = 0;

            foreach (var appointment in dueAppointments)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (appointment.Service is null)
                {
                    logger.LogWarning(
                        "Skipping reminder for appointment {AppointmentId}: navigation property Service is null.",
                        appointment.Id);
                    continue;
                }

                try
                {
                    await emailSender.SendReminderAsync(
                        new BookingReminderEmail(
                            AppointmentId: appointment.Id,
                            ServiceName: appointment.Service.Name,
                            DurationMinutes: appointment.Service.DurationMinutes,
                            PriceRsd: appointment.Service.PriceRsd,
                            ClientFullName: appointment.ClientFullName,
                            ClientEmail: appointment.ClientEmail,
                            StartAtUtc: appointment.StartAtUtc,
                            TreatmentEndAtUtc: appointment.StartAtUtc.AddMinutes(appointment.Service.DurationMinutes)),
                        cancellationToken);

                    appointment.MarkReminderSent(timeProvider.GetUtcNow());
                    await dbContext.SaveChangesAsync(cancellationToken);
                    sentCount++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Failed to send 1-hour reminder email for appointment {AppointmentId}. Continuing with remaining appointments.",
                        appointment.Id);
                }
            }

            return sentCount;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while executing reminder background cycle.");
            return 0;
        }
    }
}
