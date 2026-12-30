using FluentValidation;

namespace ChaniLashes.Application.Features.Appointments.GetCancelPreview;

public sealed class GetCancelPreviewQueryValidator : AbstractValidator<GetCancelPreviewQuery>
{
    public GetCancelPreviewQueryValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty()
            .WithMessage("Token za otkazivanje je obavezan.")
            .MaximumLength(256)
            .WithMessage("Token za otkazivanje nije validan.");
    }
}
