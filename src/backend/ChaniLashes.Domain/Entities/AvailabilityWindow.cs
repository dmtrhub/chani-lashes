using ChaniLashes.Domain.Exceptions;

namespace ChaniLashes.Domain.Entities;

public sealed class AvailabilityWindow
{
    private AvailabilityWindow()
    {
    }

    private AvailabilityWindow(
        Guid id,
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        string? note)
    {
        Id = id;
        Update(date, startTime, endTime, note);
    }

    public Guid Id { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string? Note { get; private set; }

    public static AvailabilityWindow Create(
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        string? note = null,
        Guid? id = null) =>
        new(id ?? Guid.NewGuid(), date, startTime, endTime, note);

    public void Update(DateOnly date, TimeOnly startTime, TimeOnly endTime, string? note)
    {
        if (date == default)
            throw new DomainValidationException("Availability date is required.");
        if (endTime <= startTime)
            throw new DomainValidationException("Availability end time must be later than start time.");
        if (note?.Length > 300)
            throw new DomainValidationException("Availability note cannot exceed 300 characters.");

        Date = date;
        StartTime = startTime;
        EndTime = endTime;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }
}
