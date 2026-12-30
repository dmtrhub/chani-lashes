using ChaniLashes.Application.Common.Security;
using ChaniLashes.Application.Features.Appointments.CancelAppointment;
using ChaniLashes.Application.Features.Appointments.CreateAppointment;
using ChaniLashes.Application.Features.Appointments.GetCancelPreview;

namespace ChaniLashes.UnitTests.Booking;

public sealed class CancellationTokenAndValidationTests
{
    [Fact]
    public void CancellationTokenHelper_GeneratesUniqueBase64Url32ByteTokens()
    {
        var token1 = CancellationTokenHelper.GenerateRawToken();
        var token2 = CancellationTokenHelper.GenerateRawToken();

        Assert.NotEqual(token1, token2);
        // 32 bytes in unpadded Base64URL => 43 characters
        Assert.Equal(43, token1.Length);
        Assert.DoesNotContain("+", token1);
        Assert.DoesNotContain("/", token1);
        Assert.DoesNotContain("=", token1);
    }

    [Fact]
    public void CancellationTokenHelper_HashesDeterministicallyWithoutStoringRawToken()
    {
        var (rawToken, tokenHash) = CancellationTokenHelper.GenerateTokenPair();

        Assert.NotEqual(rawToken, tokenHash);
        // SHA-256 hex digest => 64 lowercase hex characters
        Assert.Equal(64, tokenHash.Length);
        Assert.Equal(tokenHash, tokenHash.ToLowerInvariant());
        Assert.Equal(tokenHash, CancellationTokenHelper.HashToken(rawToken));
        Assert.Equal(tokenHash, CancellationTokenHelper.HashToken($"  {rawToken}  "));

        var otherHash = CancellationTokenHelper.HashToken(CancellationTokenHelper.GenerateRawToken());
        Assert.NotEqual(tokenHash, otherHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CancellationTokenHelper_HashToken_ThrowsOnEmptyInput(string invalidToken)
    {
        Assert.ThrowsAny<ArgumentException>(() => CancellationTokenHelper.HashToken(invalidToken));
    }

    [Fact]
    public void CreateAppointmentCommandValidator_AcceptsValidSerbianPhoneFormats()
    {
        var validator = new CreateAppointmentCommandValidator();
        var command = new CreateAppointmentCommand(
            ServiceId: Guid.NewGuid(),
            StartAtUtc: DateTimeOffset.UtcNow.AddDays(1),
            ClientFullName: "Ana Petrović",
            ClientPhone: "064 123-45-67",
            ClientEmail: "ana@example.com");

        Assert.True(validator.Validate(command).IsValid);
        Assert.True(validator.Validate(command with { ClientPhone = "+381 64 123 4567" }).IsValid);
    }

    [Theory]
    [InlineData("A", "0641234567", "ana@example.com", "ClientFullName")]
    [InlineData("   ", "0641234567", "ana@example.com", "ClientFullName")]
    [InlineData("Ana Petrović", "0111234567", "ana@example.com", "ClientPhone")]
    [InlineData("Ana Petrović", "0641234567", "not-an-email", "ClientEmail")]
    public void CreateAppointmentCommandValidator_RejectsInvalidInput(
        string fullName,
        string phone,
        string email,
        string expectedInvalidProperty)
    {
        var validator = new CreateAppointmentCommandValidator();
        var command = new CreateAppointmentCommand(
            ServiceId: Guid.NewGuid(),
            StartAtUtc: DateTimeOffset.UtcNow.AddDays(1),
            ClientFullName: fullName,
            ClientPhone: phone,
            ClientEmail: email);

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == expectedInvalidProperty);
    }

    [Fact]
    public void CancelValidators_RejectEmptyToken()
    {
        var previewValidator = new GetCancelPreviewQueryValidator();
        var cancelValidator = new CancelAppointmentCommandValidator();

        Assert.False(previewValidator.Validate(new GetCancelPreviewQuery("")).IsValid);
        Assert.False(cancelValidator.Validate(new CancelAppointmentCommand("   ")).IsValid);
    }
}
