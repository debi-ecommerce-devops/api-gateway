using eCommerce.API.Gateway.Configuration;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace eCommerce.API.Gateway.Tests;

public class GatewayTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoints_ReturnHealthyJson_WithoutHittingDownstreamOcelotRoutes(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("status").GetString().Should().Be("Healthy");
        json.GetProperty("service").GetString().Should().Be("api-gateway");
    }

    [Fact]
    public void OcelotRouteHostResolver_DevelopmentDefaults_MapsToLocalhostServicePorts()
    {
        var config = LoadOcelotConfiguration();

        var overrides = OcelotRouteHostResolver.BuildDownstreamOverrides(
            config,
            isDevelopment: true,
            getEnv: _ => null);

        var merged = new ConfigurationBuilder()
            .AddConfiguration(config)
            .AddInMemoryCollection(overrides)
            .Build();

        merged["Routes:0:DownstreamHostAndPorts:0:Host"].Should().Be("localhost");
        merged["Routes:0:DownstreamHostAndPorts:0:Port"].Should().Be("7000");

        merged["Routes:7:DownstreamHostAndPorts:0:Host"].Should().Be("localhost");
        merged["Routes:7:DownstreamHostAndPorts:0:Port"].Should().Be("9000");

        merged["Routes:13:DownstreamHostAndPorts:0:Host"].Should().Be("localhost");
        merged["Routes:13:DownstreamHostAndPorts:0:Port"].Should().Be("8000");
    }

    [Fact]
    public void OcelotRouteHostResolver_CustomEnvironmentVariables_OverridesAllServiceRoutes()
    {
        var config = LoadOcelotConfiguration();
        var env = new Dictionary<string, string?>
        {
            ["USERS_MICROSERVICE_NAME"] = "users-svc",
            ["USERS_MICROSERVICE_PORT"] = "8080",
            ["PRODUCTS_MICROSERVICE_NAME"] = "products-svc",
            ["PRODUCTS_MICROSERVICE_PORT"] = "8081",
            ["ORDERS_MICROSERVICE_NAME"] = "orders-svc",
            ["ORDERS_MICROSERVICE_PORT"] = "8082",
            ["GATEWAY_BASE_URL"] = "http://api-gateway-svc:5000"
        };

        var overrides = OcelotRouteHostResolver.BuildDownstreamOverrides(
            config,
            isDevelopment: false,
            getEnv: key => env.GetValueOrDefault(key));

        var merged = new ConfigurationBuilder()
            .AddConfiguration(config)
            .AddInMemoryCollection(overrides)
            .Build();

        merged["GlobalConfiguration:BaseUrl"].Should().Be("http://api-gateway-svc:5000");

        var routes = merged.GetSection("Routes").GetChildren().ToList();
        routes.Should().HaveCount(17);

        foreach (var route in routes)
        {
            var path = route["DownstreamPathTemplate"]!;
            var host = route["DownstreamHostAndPorts:0:Host"];
            var port = route["DownstreamHostAndPorts:0:Port"];

            if (path.StartsWith("/api/Orders", StringComparison.OrdinalIgnoreCase))
            {
                host.Should().Be("orders-svc");
                port.Should().Be("8082");
            }
            else if (path.StartsWith("/api/products", StringComparison.OrdinalIgnoreCase))
            {
                host.Should().Be("products-svc");
                port.Should().Be("8081");
            }
            else
            {
                host.Should().Be("users-svc");
                port.Should().Be("8080");
            }
        }
    }

    private static IConfiguration LoadOcelotConfiguration()
    {
        var ocelotPath = Path.Combine(AppContext.BaseDirectory, "ocelot.json");
        return new ConfigurationBuilder()
            .AddJsonFile(ocelotPath, optional: false)
            .Build();
    }
}
