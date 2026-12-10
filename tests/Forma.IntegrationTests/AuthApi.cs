using System.Net.Http.Json;
using Forma.Application.DTOs.Auth;
using Forma.Domain.Enums;

namespace Forma.IntegrationTests;

public static class AuthApi
{
    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    public static RegisterRequest ValidRegisterRequest(string email, string password) => new()
    {
        FullName = "Integration User",
        Email = email,
        Password = password,
        DateOfBirth = new DateTime(1995, 5, 20, 0, 0, 0, DateTimeKind.Utc),
        Height = 180,
        Weight = 80,
        Goal = Goal.BuildMuscle,
        TrainingSince = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    public static async Task<AuthResponse> RegisterAsync(
        ApiFactory factory, HttpClient client, string email, string password = "Password1")
    {
        (await client.PostAsJsonAsync("/api/auth/send-otp", new { email })).EnsureSuccessStatusCode();

        var otp = factory.Emails.GetLastOtp(email)
            ?? throw new InvalidOperationException("No OTP email was captured.");

        (await client.PostAsJsonAsync("/api/auth/verify-otp", new { email, otp })).EnsureSuccessStatusCode();

        var register = await client.PostAsJsonAsync("/api/auth/register", ValidRegisterRequest(email, password));
        register.EnsureSuccessStatusCode();

        return (await register.Content.ReadFromJsonAsync<AuthResponse>())!;
    }
}