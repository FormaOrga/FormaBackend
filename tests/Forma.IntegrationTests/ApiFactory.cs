using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Forma.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Forma.Domain.Entities;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Forma.IntegrationTests;

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestDatabaseName = "forma_integration_tests";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase(TestDatabaseName)
        .Build();

    public FakeEmailSender Emails => Services.GetRequiredService<FakeEmailSender>();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        await WaitForSeedDataAsync();
    }

    private async Task WaitForSeedDataAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < deadline)
        {
            try
            {
                using var scope = Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
                if (await db.Set<Exercise>().AnyAsync() && await db.Set<FoodItem>().AnyAsync())
                    return;
            }
            catch (Exception)
            {
                // The tables may not exist yet while migrations are still running.
            }

            await Task.Delay(250);
        }

        throw new InvalidOperationException("The exercise and food seed data did not appear within 30 seconds.");
    }

    async Task IAsyncLifetime.DisposeAsync() => await _database.DisposeAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _database.GetConnectionString(),
                ["JwtSettings:Secret"] = "integration-tests-only-secret-key-0123456789-abcdef",
                ["JwtSettings:Issuer"] = "FormaApi",
                ["JwtSettings:Audience"] = "FormaClient",
                ["JwtSettings:ExpiryMinutes"] = "60",
                ["EmailSettings:SenderEmail"] = "tests@example.com",
                ["EmailSettings:AppPassword"] = "not-a-real-password",
                ["Cors:AllowedOrigins:0"] = "https://app.example.com"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<FakeEmailSender>();
            services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<FakeEmailSender>());
        });
    }
}

public class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentDictionary<string, string> _lastBody = new(StringComparer.OrdinalIgnoreCase);

    public Task SendAsync(string toEmail, string subject, string body)
    {
        _lastBody[toEmail] = body;
        return Task.CompletedTask;
    }

    public string? GetLastOtp(string email) =>
        _lastBody.TryGetValue(email, out var body) ? Regex.Match(body, @"\d{6}").Value : null;
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}