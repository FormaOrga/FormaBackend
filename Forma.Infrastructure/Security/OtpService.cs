using System.Globalization;
using System.Security.Cryptography;
using Forma.Application.Exceptions;
using Forma.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Forma.Infrastructure.Security;

public class OtpService : IOtpService
{
    private readonly IMemoryCache _cache;

    private static readonly TimeSpan OtpExpiry = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan VerifiedFlagExpiry = TimeSpan.FromMinutes(15);

    // One code per email per cooldown window: limits how often a code can be sent.
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    // Wrong guesses allowed for one code before it is invalidated (brute-force protection).
    private const int MaxVerifyAttempts = 5;

    public OtpService(IMemoryCache cache) => _cache = cache;

    public string GenerateOtp(string email)
    {
        var key = Normalize(email);

        if (_cache.TryGetValue(CooldownKey(key), out DateTimeOffset retryAt))
        {
            var retryAfter = Math.Max(1, (int)Math.Ceiling((retryAt - DateTimeOffset.UtcNow).TotalSeconds));
            throw new TooManyRequestsException(
                $"Please wait {retryAfter} seconds before requesting another code.",
                retryAfter);
        }

        // GetInt32(lowerInclusive, upperExclusive) -> [100000, 1000000), so 999999 is reachable.
        // RandomNumberGenerator is cryptographically secure, unlike Random.Shared.
        var otp = RandomNumberGenerator.GetInt32(100_000, 1_000_000)
            .ToString(CultureInfo.InvariantCulture);

        _cache.Set(OtpKey(key), otp, OtpExpiry);
        _cache.Remove(AttemptsKey(key));
        _cache.Set(CooldownKey(key), DateTimeOffset.UtcNow.Add(ResendCooldown), ResendCooldown);

        return otp;
    }

    public bool VerifyOtp(string email, string otp)
    {
        var key = Normalize(email);

        if (!_cache.TryGetValue(OtpKey(key), out string? storedOtp) || storedOtp is null)
            return false;

        if (!CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(storedOtp),
                System.Text.Encoding.UTF8.GetBytes(otp ?? string.Empty)))
        {
            var attempts = _cache.TryGetValue(AttemptsKey(key), out int used) ? used : 0;
            attempts++;

            if (attempts >= MaxVerifyAttempts)
            {
                // The code is burned after the limit, so even the correct code is rejected
                // and a new code must be requested.
                _cache.Remove(OtpKey(key));
                _cache.Remove(AttemptsKey(key));
            }
            else
            {
                _cache.Set(AttemptsKey(key), attempts, OtpExpiry);
            }

            return false;
        }

        // Success: the code is single-use and the failure counter is reset.
        _cache.Remove(OtpKey(key));
        _cache.Remove(AttemptsKey(key));
        _cache.Set(VerifiedKey(key), true, VerifiedFlagExpiry);

        return true;
    }

    public bool IsEmailVerified(string email) =>
        _cache.TryGetValue(VerifiedKey(Normalize(email)), out bool verified) && verified;

    public void ClearVerified(string email) => _cache.Remove(VerifiedKey(Normalize(email)));

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    private static string OtpKey(string email) => $"otp:{email}";
    private static string VerifiedKey(string email) => $"otp-verified:{email}";
    private static string AttemptsKey(string email) => $"otp-attempts:{email}";
    private static string CooldownKey(string email) => $"otp-resend-at:{email}";
}
