namespace TransactionService.Infrastructure.Diagnostics;
public class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _log;
    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> log)
        { _next = next; _log = log; }

    public async Task Invoke(HttpContext ctx)
    {
        var cid = ctx.Request.Headers.TryGetValue(HeaderName, out var v) && !string.IsNullOrWhiteSpace(v)
            ? v.ToString()
            : Guid.NewGuid().ToString("N");

        ctx.Response.Headers[HeaderName] = cid;
        using (_log.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = cid }))
        {
            ctx.Items[HeaderName] = cid;
            await _next(ctx);
        }
    }
}
