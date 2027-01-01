using Forma.Application.Exceptions;
using Forma.Infrastructure.Security;
using Microsoft.Extensions.Caching.Memory;

namespace Forma.IntegrationTests;

// Direct tests for the in-memory OtpService. This class intentionally has no
// [Collection(ApiCollection.Name)]: it uses its own MemoryCache and needs no database/container.
public class OtpServiceSecurityTests
{
    private static OtpService CreateSut() => new(new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public void GenerateOtp_AlwaysReturnsASixDigitCodeWithinTheFullRange()
    {
        var sut = CreateSut();

        for (var i = 0; i < 500; i++)
        {
            var code = sut.GenerateOtp($"user-{Guid.NewGuid():N}@example.com");

            Assert.Equal(6, code.Length);
            var value = int.Parse(code);
            Assert.InRange(value, 100_000, 999_999); // 999999 must be reachable
        }
    }

    [Fact]
    public void VerifyOtp_WithTheCorrectCode_SetsTheVerifiedFlag_ThenClearRemovesIt()
    {
        var sut = CreateSut();
        var email = "verified@example.com";
        var code = sut.GenerateOtp(email);

        Assert.True(sut.VerifyOtp(email, code));
        Assert.True(sut.IsEmailVerified(email));

        sut.ClearVerified(email);
        Assert.False(sut.IsEmailVerified(email));
    }

    [Fact]
    public void VerifyOtp_AfterFiveWrongAttempts_RejectsEvenTheCorrectCode()
    {
        var sut = CreateSut();
        var email = "brute@example.com";
        var correctCode = sut.GenerateOtp(email);

        for (var i = 0; i < 5; i++)
            Assert.False(sut.VerifyOtp(email, "000000"));

        Assert.False(sut.VerifyOtp(email, correctCode));
        Assert.False(sut.IsEmailVerified(email));
    }

    [Fact]
    public void VerifyOtp_ForAnUnknownEmail_ReturnsFalse()
    {
        var sut = CreateSut();

        Assert.False(sut.VerifyOtp("nobody@example.com", "123456"));
    }

    [Fact]
    public void GenerateOtp_WhenRequestedAgainImmediately_ThrowsRateLimitWithRetryAfter()
    {
        var sut = CreateSut();
        var email = "throttle@example.com";

        sut.GenerateOtp(email);
        var ex = Assert.Throws<TooManyRequestsException>(() => sut.GenerateOtp(email));

        Assert.InRange(ex.RetryAfterSeconds ?? 0, 1, 60);
    }

    [Fact]
    public void VerifyOtp_IsCaseInsensitiveToEmail()
    {
        var sut = CreateSut();
        var code = sut.GenerateOtp("Case@Example.COM");

        Assert.True(sut.VerifyOtp("case@example.com", code));
        Assert.True(sut.IsEmailVerified("CASE@example.com"));
    }
}
