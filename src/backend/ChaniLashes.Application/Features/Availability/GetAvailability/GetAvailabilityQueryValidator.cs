using FluentValidation;

namespace ChaniLashes.Application.Features.Availability.GetAvailability;

public sealed class GetAvailabilityQueryValidator : AbstractValidator<GetAvailabilityQuery>
{
    public GetAvailabilityQueryValidator()
    {
        RuleFor(x => x.ServiceId)
            .NotEmpty()
            .WithMessage("Usluga je obavezna.");

        RuleFor(x => x.Date)
            .NotEqual(default(DateOnly))
            .WithMessage("Datum mora biti validan (YYYY-MM-DD).");
    }
}
