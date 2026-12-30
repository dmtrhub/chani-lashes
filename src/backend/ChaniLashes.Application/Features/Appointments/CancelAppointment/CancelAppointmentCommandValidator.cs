using FluentValidation;

namespace ChaniLashes.Application.Features.Appointments.CancelAppointment;

public sealed class CancelAppointmentCommandValidator : AbstractValidator<CancelAppointmentCommand>
{
    public CancelAppointmentCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty()
            .WithMessage("Token za otkazivanje je obavezan.")
            .MaximumLength(256)
            .WithMessage("Token za otkazivanje nije validan.");
    }
}
