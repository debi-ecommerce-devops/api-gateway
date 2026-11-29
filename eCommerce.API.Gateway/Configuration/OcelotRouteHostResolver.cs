namespace eCommerce.API.Gateway.Configuration;

/// <summary>
/// Dynamically resolves Ocelot downstream service hosts and ports from environment variables
/// or configuration so the same gateway codebase works seamlessly in local development
/// and containerized/orchestrated environments without editing ocelot.json.
/// </summary>
public static class OcelotRouteHostResolver
{
    public static Dictionary<string, string?> BuildDownstreamOverrides(
        IConfiguration configuration,
        bool isDevelopment,
        Func<string, string?>? getEnv = null)
    {
        getEnv ??= Environment.GetEnvironmentVariable;

        var usersHost = getEnv("USERS_MICROSERVICE_NAME")
            ?? configuration["DownstreamServices:Users:Host"]
            ?? (isDevelopment ? "localhost" : "users-api");
        var usersPort = getEnv("USERS_MICROSERVICE_PORT")
            ?? configuration["DownstreamServices:Users:Port"]
            ?? (isDevelopment ? "8000" : "8080");

        var productsHost = getEnv("PRODUCTS_MICROSERVICE_NAME")
            ?? configuration["DownstreamServices:Products:Host"]
            ?? (isDevelopment ? "localhost" : "products-api");
        var productsPort = getEnv("PRODUCTS_MICROSERVICE_PORT")
            ?? configuration["DownstreamServices:Products:Port"]
            ?? (isDevelopment ? "9000" : "8080");

        var ordersHost = getEnv("ORDERS_MICROSERVICE_NAME")
            ?? configuration["DownstreamServices:Orders:Host"]
            ?? (isDevelopment ? "localhost" : "orders-api");
        var ordersPort = getEnv("ORDERS_MICROSERVICE_PORT")
            ?? configuration["DownstreamServices:Orders:Port"]
            ?? (isDevelopment ? "7000" : "8080");

        var overrides = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        var gatewayBaseUrl = getEnv("GATEWAY_BASE_URL") ?? configuration["Gateway:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(gatewayBaseUrl))
        {
            overrides["GlobalConfiguration:BaseUrl"] = gatewayBaseUrl;
        }

        var routesSection = configuration.GetSection("Routes").GetChildren().ToList();
        for (var i = 0; i < routesSection.Count; i++)
        {
            var downstreamPath = routesSection[i]["DownstreamPathTemplate"] ?? string.Empty;

            if (downstreamPath.StartsWith("/api/Orders", StringComparison.OrdinalIgnoreCase))
            {
                overrides[$"Routes:{i}:DownstreamHostAndPorts:0:Host"] = ordersHost;
                overrides[$"Routes:{i}:DownstreamHostAndPorts:0:Port"] = ordersPort;
            }
            else if (downstreamPath.StartsWith("/api/products", StringComparison.OrdinalIgnoreCase))
            {
                overrides[$"Routes:{i}:DownstreamHostAndPorts:0:Host"] = productsHost;
                overrides[$"Routes:{i}:DownstreamHostAndPorts:0:Port"] = productsPort;
            }
            else if (downstreamPath.StartsWith("/api/Auth", StringComparison.OrdinalIgnoreCase)
                  || downstreamPath.StartsWith("/api/Users", StringComparison.OrdinalIgnoreCase))
            {
                overrides[$"Routes:{i}:DownstreamHostAndPorts:0:Host"] = usersHost;
                overrides[$"Routes:{i}:DownstreamHostAndPorts:0:Port"] = usersPort;
            }
        }

        return overrides;
    }
}
