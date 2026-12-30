using ChaniLashes.Domain.Enums;
using ChaniLashes.Domain.Exceptions;

namespace ChaniLashes.Domain.Entities;

public sealed class Appointment
{
    private Appointment()
    {
    }

    private Appointment(
        Guid id,
        Guid serviceId,
        string clientFullName,
        string clientPhone,
        string clientEmail,
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        string cancellationTokenHash,
        DateTimeOffset createdAtUtc)
    {
        if (serviceId == Guid.Empty)
            throw new DomainValidationException("Service ID is required.");

        if (string.IsNullOrWhiteSpace(clientFullName))
            throw new DomainValidationException("Client full name is required.");

        if (string.IsNullOrWhiteSpace(clientPhone))
            throw new DomainValidationException("Client phone number is required.");

        if (string.IsNullOrWhiteSpace(clientEmail))
            throw new DomainValidationException("Client email is required.");

        if (string.IsNullOrWhiteSpace(cancellationTokenHash))
            throw new DomainValidationException("Cancellation token hash is required.");

        var utcStart = startAtUtc.ToUniversalTime();
        var utcEnd = endAtUtc.ToUniversalTime();

        if (utcEnd <= utcStart)
            throw new DomainValidationException("Appointment end time must be later than start time.");

        Id = id;
        ServiceId = serviceId;
        ClientFullName = clientFullName.Trim();
        ClientPhone = clientPhone.Trim();
        ClientEmail = clientEmail.Trim().ToLowerInvariant();
        StartAtUtc = utcStart;
        EndAtUtc = utcEnd;
        Status = AppointmentStatus.Confirmed;
        CancellationTokenHash = cancellationTokenHash.Trim();
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid ServiceId { get; private set; }
    public Service? Service { get; private set; }
    public string ClientFullName { get; private set; } = string.Empty;
    public string ClientPhone { get; private set; } = string.Empty;
    public string ClientEmail { get; private set; } = string.Empty;
    public DateTimeOffset StartAtUtc { get; private set; }
    public DateTimeOffset EndAtUtc { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public string CancellationTokenHash { get; private set; } = string.Empty;
    public string? InternalComment { get; private set; }
    public DateTimeOffset? ReminderSentAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Appointment Create(
        Guid serviceId,
        string clientFullName,
        string clientPhone,
        string clientEmail,
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        string cancellationTokenHash,
        DateTimeOffset createdAtUtc,
        Guid? id = null)
    {
        return new Appointment(
            id ?? Guid.NewGuid(),
            serviceId,
            clientFullName,
            clientPhone,
            clientEmail,
            startAtUtc,
            endAtUtc,
            cancellationTokenHash,
            createdAtUtc);
    }

    public void Cancel()
    {
        if (Status == AppointmentStatus.Cancelled)
            return;

        if (Status == AppointmentStatus.Completed)
            throw new ConflictException("Completed appointments cannot be cancelled.", "appointment_already_completed");

        Status = AppointmentStatus.Cancelled;
    }

    public void Complete()
    {
        if (Status == AppointmentStatus.Completed)
            return;

        if (Status == AppointmentStatus.Cancelled)
            throw new ConflictException("Cancelled appointments cannot be marked as completed.", "appointment_already_cancelled");

        Status = AppointmentStatus.Completed;
    }

    public void SetInternalComment(string? comment)
    {
        if (comment?.Length > 1000)
            throw new DomainValidationException("Appointment comment cannot exceed 1000 characters.");

        InternalComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
    }

    public void MarkReminderSent(DateTimeOffset sentAtUtc)
    {
        if (ReminderSentAtUtc is not null)
            return;

        ReminderSentAtUtc = sentAtUtc.ToUniversalTime();
    }
}
