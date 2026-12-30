using ChaniLashes.Application.Common.Validation;
using FluentValidation;

namespace ChaniLashes.Application.Features.Appointments.CreateAppointment;

public sealed class CreateAppointmentCommandValidator : AbstractValidator<CreateAppointmentCommand>
{
    public CreateAppointmentCommandValidator()
    {
        RuleFor(x => x.ServiceId)
            .NotEmpty()
            .WithMessage("Usluga je obavezna.");

        RuleFor(x => x.StartAtUtc)
            .NotEqual(default(DateTimeOffset))
            .WithMessage("Početno vreme termina je obavezno.");

        RuleFor(x => x.ClientFullName)
            .NotEmpty()
            .WithMessage("Ime i prezime je obavezno.")
            .Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length >= 2)
            .WithMessage("Ime i prezime mora imati najmanje 2 karaktera.")
            .MaximumLength(150)
            .WithMessage("Ime i prezime može imati najviše 150 karaktera.");

        RuleFor(x => x.ClientPhone)
            .NotEmpty()
            .WithMessage("Broj telefona je obavezan.")
            .Must(SerbianPhoneRules.IsValid)
            .WithMessage("Unesite validan srpski broj mobilnog telefona (npr. 064 123 4567 ili +381641234567).");

        RuleFor(x => x.ClientEmail)
            .NotEmpty()
            .WithMessage("Email adresa je obavezna.")
            .EmailAddress()
            .WithMessage("Unesite validnu email adresu.")
            .MaximumLength(254)
            .WithMessage("Email adresa može imati najviše 254 karaktera.");
    }
}
