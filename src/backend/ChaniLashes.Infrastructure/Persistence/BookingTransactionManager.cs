using System.Data;
using ChaniLashes.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Infrastructure.Persistence;

public sealed class BookingTransactionManager(ChaniLashesDbContext dbContext)
    : IBookingTransactionManager
{
    // Stable 64-bit key scoped exclusively to Chani Lashes booking serialization.
    private const long BookingAdvisoryLockKey = 7_421_903_115_204_891L;

    // Fallback lock used only when running against non-relational providers (e.g., EF InMemory tests).
    private static readonly SemaphoreSlim NonRelationalLock = new(1, 1);

    public async Task<T> ExecuteInBookingLockAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsRelational())
        {
            await NonRelationalLock.WaitAsync(cancellationToken);
            try
            {
                return await operation(cancellationToken);
            }
            finally
            {
                NonRelationalLock.Release();
            }
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({BookingAdvisoryLockKey})",
                cancellationToken);

            var result = await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }
}
