using eCommerce.API.Gateway.Configuration;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Ocelot.Cache.CacheManager;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Provider.Polly;

var builder = WebApplication.CreateBuilder(args);

var ocelotFilePath = File.Exists(Path.Combine(builder.Environment.ContentRootPath, "ocelot.json"))
    ? "ocelot.json"
    : Path.Combine(AppContext.BaseDirectory, "ocelot.json");
builder.Configuration.AddJsonFile(ocelotFilePath, optional: false, reloadOnChange: false);

var ocelotOverrides = OcelotRouteHostResolver.BuildDownstreamOverrides(
    builder.Configuration,
    builder.Environment.IsDevelopment());
builder.Configuration.AddInMemoryCollection(ocelotOverrides);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>();
        if (allowedOrigins is { Length: > 0 } && !allowedOrigins.Contains("*"))
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("API Gateway is running."), tags: ["live", "ready"]);

builder.Services.AddOcelot(builder.Configuration)
    .AddPolly()
    .AddCacheManager(x => x.WithDictionaryHandle());

var app = builder.Build();

app.UseCors();

// Expose health probe endpoints before Ocelot middleware intercepts requests
app.MapWhen(
    ctx => ctx.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase),
    healthApp =>
    {
        healthApp.UseRouting();
        healthApp.UseEndpoints(endpoints =>
        {
            endpoints.MapHealthChecks("/health", new HealthCheckOptions
            {
                Predicate = _ => true,
                ResponseWriter = WriteHealthResponse
            });
            endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("live"),
                ResponseWriter = WriteHealthResponse
            });
            endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready"),
                ResponseWriter = WriteHealthResponse
            });
        });
    });

// Default ClientId header to remote client IP when omitted so Ocelot 25 rate limiting works transparently
app.Use(async (context, next) =>
{
    if (!context.Request.Headers.ContainsKey("ClientId")
        || string.IsNullOrWhiteSpace(context.Request.Headers["ClientId"]))
    {
        context.Request.Headers["ClientId"] = context.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
    }

    await next();
});

await app.UseOcelot();

await app.RunAsync();

static Task WriteHealthResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";
    var payload = new
    {
        status = report.Status.ToString(),
        service = "api-gateway",
        checks = report.Entries.Select(e => new
        {
            name = e.Key,
            status = e.Value.Status.ToString(),
            description = e.Value.Description,
            durationMs = e.Value.Duration.TotalMilliseconds
        })
    };
    return context.Response.WriteAsJsonAsync(payload);
}

public partial class Program;
