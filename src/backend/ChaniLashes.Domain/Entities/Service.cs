using ChaniLashes.Domain.Exceptions;

namespace ChaniLashes.Domain.Entities;

public sealed class Service
{
    private Service()
    {
    }

    private Service(
        Guid id,
        string name,
        string slug,
        string description,
        int durationMinutes,
        int bufferMinutes,
        int priceRsd,
        bool isActive)
    {
        Id = id;
        UpdateDetails(name, slug, description, durationMinutes, bufferMinutes, priceRsd, isActive);
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int DurationMinutes { get; private set; }
    public int BufferMinutes { get; private set; }
    public int PriceRsd { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }

    public int TotalBlockedMinutes => DurationMinutes + BufferMinutes;

    public static Service Create(
        string name,
        string slug,
        string description,
        int durationMinutes,
        int bufferMinutes,
        int priceRsd,
        bool isActive = true,
        Guid? id = null)
    {
        return new Service(
            id ?? Guid.NewGuid(),
            name,
            slug,
            description,
            durationMinutes,
            bufferMinutes,
            priceRsd,
            isActive);
    }

    public void UpdateDetails(
        string name,
        string slug,
        string description,
        int durationMinutes,
        int bufferMinutes,
        int priceRsd,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("Service name is required.");

        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainValidationException("Service slug is required.");

        if (durationMinutes <= 0)
            throw new DomainValidationException("Service duration must be greater than zero minutes.");

        if (bufferMinutes < 0)
            throw new DomainValidationException("Service buffer minutes cannot be negative.");

        if (priceRsd < 0)
            throw new DomainValidationException("Service price cannot be negative.");

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Description = (description ?? string.Empty).Trim();
        DurationMinutes = durationMinutes;
        BufferMinutes = bufferMinutes;
        PriceRsd = priceRsd;
        IsActive = isActive;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void SetDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
            throw new DomainValidationException("Service display order cannot be negative.");

        DisplayOrder = displayOrder;
    }
}
