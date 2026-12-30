using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Options;
using ChaniLashes.Infrastructure.BackgroundJobs;
using ChaniLashes.Infrastructure.Notifications;
using ChaniLashes.Infrastructure.Persistence;
using ChaniLashes.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChaniLashes.Infrastructure;

public static class DependencyInjection
{
    public const string DefaultConnectionName = "DefaultConnection";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(DefaultConnectionName);

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"Connection string '{DefaultConnectionName}' is not configured.");

        services.AddDbContext<ChaniLashesDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(ChaniLashesDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
            });
        });

        services.AddScoped<IApplicationDbContext>(sp =>
            sp.GetRequiredService<ChaniLashesDbContext>());

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));

        services.AddScoped<IBookingTransactionManager, BookingTransactionManager>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<DevelopmentDataSeeder>();
        services.AddSingleton(TimeProvider.System);
        services.AddHostedService<ReminderBackgroundService>();

        services.AddHealthChecks()
            .AddDbContextCheck<ChaniLashesDbContext>(
                name: "database",
                tags: ["ready"]);

        return services;
    }
}
