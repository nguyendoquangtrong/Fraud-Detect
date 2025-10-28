namespace Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder Map(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => new { ok = true });
        return app;
    }
}