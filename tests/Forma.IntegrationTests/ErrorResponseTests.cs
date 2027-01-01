using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Forma.Api.Middleware;
using Forma.Application.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ErrorResponseTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ErrorResponseTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    public static TheoryData<Exception, int> MappedExceptions => new()
    {
        { new ConflictException("conflict"), 409 },
        { new UnauthorizedException("unauthorized"), 401 },
        { new UnauthorizedAccessException("unauthorized access"), 401 },
        { new NotFoundException("not found"), 404 },
        { new ForbiddenException("forbidden"), 403 },
        { new TooManyRequestsException("slow down", 30), 429 },
        { new ArgumentException("bad argument"), 400 },
        { new InvalidOperationException("boom"), 500 },
    };

    // Runs the middleware directly with a request that throws the given exception.
    private async Task<(HttpContext Context, JsonElement Body)> RunMiddlewareAsync(Exception exception)
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw exception,
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            _factory.Services.GetRequiredService<IProblemDetailsService>());

        var context = new DefaultHttpContext { RequestServices = _factory.Services };
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(context.Response.Body);
        return (context, doc.RootElement.Clone());
    }

    private static async Task AssertProblemDetailsAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var body = doc.RootElement;

        Assert.Equal((int)expected, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("title", out _));
        Assert.True(body.TryGetProperty("traceId", out _));
        // The old custom shape must be gone.
        Assert.False(body.TryGetProperty("message", out _));
        Assert.False(body.TryGetProperty("statusCode", out _));
    }

    // ---------- Exceptions handled by the middleware ----------

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task Middleware_ReturnsProblemDetails_WithTheRightStatus(Exception exception, int expectedStatus)
    {
        var (context, body) = await RunMiddlewareAsync(exception);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);
        Assert.Equal(expectedStatus, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("title", out _));
        Assert.True(body.TryGetProperty("traceId", out _));
        Assert.False(body.TryGetProperty("message", out _));
    }

    [Fact]
    public async Task Middleware_DoesNotLeakDetailsOfUnexpectedErrors()
    {
        var (_, body) = await RunMiddlewareAsync(new InvalidOperationException("secret connection details"));

        Assert.Equal("An unexpected error occurred.", body.GetProperty("detail").GetString());
    }

    // ---------- Real requests through the whole pipeline ----------

    [Fact]
    public async Task ValidationError_ReturnsProblemDetails_WithErrors()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email = "", password = "" });

        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task MissingToken_ReturnsProblemDetails_With401()
    {
        var response = await _client.PostAsJsonAsync("/api/workouts/sync", new { });

        await AssertProblemDetailsAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UnknownUrl_ReturnsProblemDetails_With404()
    {
        var response = await _client.GetAsync("/this-route-does-not-exist");

        await AssertProblemDetailsAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SendOtp_ForARegisteredEmail_DoesNotRevealTheAccountWithA409()
    {
        var email = AuthApi.NewEmail();
        await AuthApi.RegisterAsync(_factory, _client, email);

        var response = await _client.PostAsJsonAsync("/api/auth/send-otp", new { email });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TooManyRequests_SetsTheRetryAfterHeader()
    {
        var (context, _) = await RunMiddlewareAsync(new TooManyRequestsException("wait", 42));

        Assert.Equal(StatusCodes.Status429TooManyRequests, context.Response.StatusCode);
        Assert.Equal("42", context.Response.Headers.RetryAfter.ToString());
    }
}