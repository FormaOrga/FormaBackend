using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class RouteConventionTests
{
    private readonly ApiFactory _factory;

    public RouteConventionTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public void EveryControllerRoute_StartsWithApiPrefix()
    {
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .ToList();

        Assert.NotEmpty(endpoints);

        var wrong = endpoints
            .Select(e => e.RoutePattern.RawText ?? string.Empty)
            .Where(route => !route.StartsWith("api/", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(wrong.Count == 0, "Routes without the api/ prefix: " + string.Join(", ", wrong));
    }
}