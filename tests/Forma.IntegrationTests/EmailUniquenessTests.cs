using System.Net;
using System.Net.Http.Json;
using Forma.Application.DTOs.Auth;
using Forma.Application.Exceptions;
using Forma.Application.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class EmailUniquenessTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public EmailUniquenessTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    private async Task<int> CountUsersWithEmailAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        return await db.Users.CountAsync(u => u.Email == email);
    }

    [Fact]
    public async Task TwoParallelHttpRegistrations_WithTheSameVerifiedEmail_ProduceOneUserAndOne409()
    {
        // Repeat a few times: the race is timing dependent, so this makes flakiness visible.
        for (var round = 0; round < 3; round++)
        {
            var email = AuthApi.NewEmail();

            await _client.PostAsJsonAsync("/api/auth/send-otp", new { email });
            var code = _factory.Emails.GetLastOtp(email)!;
            var verify = await _client.PostAsJsonAsync("/api/auth/verify-otp",
                new VerifyOtpRequest { Email = email, Otp = code });
            Assert.True(verify.IsSuccessStatusCode, await verify.Content.ReadAsStringAsync());

            var request = AuthApi.ValidRegisterRequest(email, "Password1");

            var first = _client.PostAsJsonAsync("/api/auth/register", request);
            var second = _client.PostAsJsonAsync("/api/auth/register", request);
            var responses = await Task.WhenAll(first, second);

            var statuses = responses.Select(r => r.StatusCode).OrderBy(s => (int)s).ToList();
            Assert.Equal(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }, statuses);

            var conflict = responses.Single(r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.StartsWith("application/problem+json", conflict.Content.Headers.ContentType?.ToString());

            Assert.Equal(1, await CountUsersWithEmailAsync(email));
        }
    }

    [Fact]
    public async Task TwoParallelServiceRegistrations_WithTheSameEmail_CommitExactlyOneUser()
    {
        var email = AuthApi.NewEmail();
        var request = AuthApi.ValidRegisterRequest(email, "Password1");

        // Put the email in the verified state once. The flag lives in the shared IMemoryCache.
        using (var setupScope = _factory.Services.CreateScope())
        {
            var otp = setupScope.ServiceProvider.GetRequiredService<IOtpService>();
            var code = otp.GenerateOtp(email);
            Assert.True(otp.VerifyOtp(email, code));
        }

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var auth1 = scope1.ServiceProvider.GetRequiredService<IAuthService>();
        var auth2 = scope2.ServiceProvider.GetRequiredService<IAuthService>();

        var task1 = RegisterSafelyAsync(auth1, request);
        var task2 = RegisterSafelyAsync(auth2, request);
        var outcomes = await Task.WhenAll(task1, task2);

        Assert.Equal(1, outcomes.Count(o => o.Succeeded));
        var failure = Assert.Single(outcomes, o => !o.Succeeded);
        Assert.IsType<ConflictException>(failure.Error);

        Assert.Equal(1, await CountUsersWithEmailAsync(email));
    }

    private static async Task<RegistrationOutcome> RegisterSafelyAsync(IAuthService auth, RegisterRequest request)
    {
        try
        {
            var response = await auth.RegisterAsync(request);
            return new RegistrationOutcome(true, response, null);
        }
        catch (Exception ex)
        {
            return new RegistrationOutcome(false, null, ex);
        }
    }

    private sealed record RegistrationOutcome(bool Succeeded, AuthResponse? Response, Exception? Error);
}
