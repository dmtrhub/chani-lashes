using ChaniLashes.Domain.Exceptions;

namespace ChaniLashes.Domain.Entities;

public sealed class WorkingHours
{
    private WorkingHours()
    {
    }

    private WorkingHours(
        Guid id,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        bool isClosed)
    {
        Id = id;
        DayOfWeek = dayOfWeek;
        UpdateSchedule(startTime, endTime, isClosed);
    }

    public Guid Id { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public bool IsClosed { get; private set; }

    public static WorkingHours Create(
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        bool isClosed = false,
        Guid? id = null)
    {
        return new WorkingHours(id ?? Guid.NewGuid(), dayOfWeek, startTime, endTime, isClosed);
    }

    public static WorkingHours Closed(DayOfWeek dayOfWeek, Guid? id = null)
    {
        return new WorkingHours(id ?? Guid.NewGuid(), dayOfWeek, TimeOnly.MinValue, TimeOnly.MinValue, isClosed: true);
    }

    public void UpdateSchedule(TimeOnly startTime, TimeOnly endTime, bool isClosed)
    {
        if (isClosed)
        {
            StartTime = TimeOnly.MinValue;
            EndTime = TimeOnly.MinValue;
            IsClosed = true;
            return;
        }

        if (endTime <= startTime)
            throw new DomainValidationException("Closing time must be later than opening time.");

        StartTime = startTime;
        EndTime = endTime;
        IsClosed = false;
    }
}
