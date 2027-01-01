using System.Net;
using System.Net.Http.Json;
using Forma.Application.DTOs.Auth;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class OtpSecurityApiTests
{
    private const string WrongCode = "000000";

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public OtpSecurityApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    private async Task<string> RequestOtpAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/send-otp", new { email });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return _factory.Emails.GetLastOtp(email)
            ?? throw new InvalidOperationException("No OTP email was captured.");
    }

    [Fact]
    public async Task VerifyOtp_AfterFiveWrongAttempts_BlocksEvenTheCorrectCode_AndRegistration()
    {
        var email = AuthApi.NewEmail();
        var correctCode = await RequestOtpAsync(email);
        Assert.NotEqual(WrongCode, correctCode);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var wrong = await _client.PostAsJsonAsync("/api/auth/verify-otp",
                new VerifyOtpRequest { Email = email, Otp = WrongCode });
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        // The code was burned after the fifth failure, so the correct code is now rejected.
        var correctAfterLockout = await _client.PostAsJsonAsync("/api/auth/verify-otp",
            new VerifyOtpRequest { Email = email, Otp = correctCode });
        Assert.Equal(HttpStatusCode.Unauthorized, correctAfterLockout.StatusCode);

        // And no verified flag exists, so registration is blocked too.
        var register = await _client.PostAsJsonAsync("/api/auth/register",
            AuthApi.ValidRegisterRequest(email, "Password1"));
        Assert.Equal(HttpStatusCode.Unauthorized, register.StatusCode);
    }

    [Fact]
    public async Task SendOtp_WhenRequestedTwiceImmediately_SecondRequestIsRateLimited()
    {
        var email = AuthApi.NewEmail();

        var first = await _client.PostAsJsonAsync("/api/auth/send-otp", new { email });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await _client.PostAsJsonAsync("/api/auth/send-otp", new { email });

        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.StartsWith("application/problem+json", second.Content.Headers.ContentType?.ToString());
        Assert.NotNull(second.Headers.RetryAfter);
    }

    [Fact]
    public async Task Register_WithAnAlreadyConsumedVerifiedFlag_CannotRegisterAgain()
    {
        var email = AuthApi.NewEmail();
        await AuthApi.RegisterAsync(_factory, _client, email); // consumes the verified flag

        var secondRegistration = await _client.PostAsJsonAsync("/api/auth/register",
            AuthApi.ValidRegisterRequest(email, "Password1"));

        // Flag was cleared, so this is "not verified" (401), not "email exists" (409).
        Assert.Equal(HttpStatusCode.Unauthorized, secondRegistration.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == email));
    }

    [Fact]
    public async Task VerifyOtp_WithAWrongCode_Returns401()
    {
        var email = AuthApi.NewEmail();
        await RequestOtpAsync(email);

        var response = await _client.PostAsJsonAsync("/api/auth/verify-otp",
            new VerifyOtpRequest { Email = email, Otp = WrongCode });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
