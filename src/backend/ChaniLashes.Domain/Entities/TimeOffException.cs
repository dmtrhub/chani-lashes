using ChaniLashes.Domain.Exceptions;

namespace ChaniLashes.Domain.Entities;

public sealed class TimeOffException
{
    private TimeOffException()
    {
    }

    private TimeOffException(Guid id, DateTimeOffset startAtUtc, DateTimeOffset endAtUtc, string reason)
    {
        Id = id;
        Update(startAtUtc, endAtUtc, reason);
    }

    public Guid Id { get; private set; }
    public DateTimeOffset StartAtUtc { get; private set; }
    public DateTimeOffset EndAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;

    public static TimeOffException Create(
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        string reason,
        Guid? id = null)
    {
        return new TimeOffException(id ?? Guid.NewGuid(), startAtUtc, endAtUtc, reason);
    }

    public void Update(DateTimeOffset startAtUtc, DateTimeOffset endAtUtc, string reason)
    {
        var utcStart = startAtUtc.ToUniversalTime();
        var utcEnd = endAtUtc.ToUniversalTime();

        if (utcEnd <= utcStart)
            throw new DomainValidationException("Time off end time must be later than start time.");

        StartAtUtc = utcStart;
        EndAtUtc = utcEnd;
        Reason = (reason ?? string.Empty).Trim();
    }
}
