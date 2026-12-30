using ChaniLashes.Application.Common.Behaviors;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Application.Common.Validation;
using FluentValidation;
using MediatR;

namespace ChaniLashes.UnitTests.Application;

public sealed class ApplicationHelpersTests
{
    [Theory]
    [InlineData("064 123-45-67", "+381641234567", true)]
    [InlineData("060/1234567", "+381601234567", true)]
    [InlineData("+381 64 123 4567", "+381641234567", true)]
    [InlineData("00381641234567", "+381641234567", true)]
    [InlineData("381641234567", "+381641234567", true)]
    [InlineData("011 123 4567", "0111234567", false)]
    [InlineData("06412", "+3816412", false)]
    [InlineData("", "", false)]
    public void SerbianPhoneRules_NormalizesAndValidates(string raw, string expectedNormalized, bool expectedValid)
    {
        var normalized = SerbianPhoneRules.Normalize(raw);
        var isValid = SerbianPhoneRules.IsValid(raw);

        Assert.Equal(expectedNormalized, normalized);
        Assert.Equal(expectedValid, isValid);
    }

    [Fact]
    public void SalonTimeZone_HandlesWinterAndSummerBelgradeOffsets()
    {
        // Winter (CET = UTC+1)
        var winterUtc = SalonTimeZone.ToUtc(new DateOnly(2027, 1, 15), new TimeOnly(10, 0));
        Assert.Equal(new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero), winterUtc);
        Assert.Equal(10, SalonTimeZone.ToBelgradeLocal(winterUtc).Hour);

        // Summer (CEST = UTC+2)
        var summerUtc = SalonTimeZone.ToUtc(new DateOnly(2027, 7, 15), new TimeOnly(10, 0));
        Assert.Equal(new DateTimeOffset(2027, 7, 15, 8, 0, 0, TimeSpan.Zero), summerUtc);
        Assert.Equal(10, SalonTimeZone.ToBelgradeLocal(summerUtc).Hour);
    }

    [Fact]
    public async Task ValidationBehavior_ThrowsValidationException_WhenValidatorFails()
    {
        var validator = new SampleCommandValidator();
        var behavior = new ValidationBehavior<SampleCommand, string>([validator]);

        await Assert.ThrowsAsync<ValidationException>(() =>
            behavior.Handle(
                new SampleCommand(string.Empty),
                _ => Task.FromResult("ok"),
                CancellationToken.None));
    }

    [Fact]
    public async Task ValidationBehavior_InvokesNext_WhenValidationSucceeds()
    {
        var validator = new SampleCommandValidator();
        var behavior = new ValidationBehavior<SampleCommand, string>([validator]);

        var result = await behavior.Handle(
            new SampleCommand("Valid"),
            _ => Task.FromResult("ok"),
            CancellationToken.None);

        Assert.Equal("ok", result);
    }

    private sealed record SampleCommand(string Name) : IRequest<string>;

    private sealed class SampleCommandValidator : AbstractValidator<SampleCommand>
    {
        public SampleCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
        }
    }
}
