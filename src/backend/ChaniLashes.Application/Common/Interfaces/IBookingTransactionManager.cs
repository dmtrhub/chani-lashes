namespace ChaniLashes.Application.Common.Interfaces;

public interface IBookingTransactionManager
{
    Task<T> ExecuteInBookingLockAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
