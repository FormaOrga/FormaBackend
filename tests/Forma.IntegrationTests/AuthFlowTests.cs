using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Forma.Application.DTOs.Auth;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthFlowTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public AuthFlowTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public void Factory_UsesTheThrowawayDatabase_NotTheRealOne()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();

        var connectionString = db.Database.GetConnectionString();

        Assert.Contains(ApiFactory.TestDatabaseName, connectionString);
    }

    [Fact]
    public async Task Register_ThenLogin_ReturnsAToken()
    {
        var email = AuthApi.NewEmail();
        var registered = await AuthApi.RegisterAsync(_factory, _client, email);
        Assert.False(string.IsNullOrEmpty(registered.Token));

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "Password1" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(registered.UserId, body!.UserId);
        Assert.False(string.IsNullOrEmpty(body.Token));
    }

    [Fact]
    public async Task Register_WithoutVerifiedEmail_Returns401()
    {
        var request = AuthApi.ValidRegisterRequest(AuthApi.NewEmail(), "Password1");

        var response = await _client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var email = AuthApi.NewEmail();
        await AuthApi.RegisterAsync(_factory, _client, email);

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "WrongPassword1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SendOtp_ForAnAlreadyRegisteredEmail_ReturnsTheSameSuccess_AndSendsNoNewCode()
    {
        var email = AuthApi.NewEmail();
        await AuthApi.RegisterAsync(_factory, _client, email);

        // The code captured during registration is the last email this address received.
        var codeBefore = _factory.Emails.GetLastOtp(email);

        var response = await _client.PostAsJsonAsync("/api/auth/send-otp", new { email });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("If the email is available", body.GetProperty("message").GetString());

        // No new code was generated/sent for the existing account.
        Assert.Equal(codeBefore, _factory.Emails.GetLastOtp(email));
    }
}