using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace ChaniLashes.Application.Common.Security;

public static class CancellationTokenHelper
{
    public const int RawTokenByteLength = 32;

    /// <summary>
    /// Generates a cryptographically random 32-byte token encoded as Base64URL.
    /// </summary>
    public static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(RawTokenByteLength);
        return Base64Url.EncodeToString(bytes);
    }

    /// <summary>
    /// Computes the SHA-256 hash (lowercase hex, 64 chars) of a raw cancellation token.
    /// </summary>
    public static string HashToken(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);

        var inputBytes = Encoding.UTF8.GetBytes(rawToken.Trim());
        var hashBytes = SHA256.HashData(inputBytes);
        return Convert.ToHexStringLower(hashBytes);
    }

    /// <summary>
    /// Generates a new raw token along with its SHA-256 hash for storage.
    /// </summary>
    public static (string RawToken, string TokenHash) GenerateTokenPair()
    {
        var rawToken = GenerateRawToken();
        var tokenHash = HashToken(rawToken);
        return (rawToken, tokenHash);
    }
}
