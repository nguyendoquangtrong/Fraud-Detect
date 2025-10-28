using System.Net.Http;
using Application.Dtos;
using Application.Services.Interfaces;

namespace Endpoints;

public static class TransactionEndpoints
{
    public static IEndpointRouteBuilder Map(this IEndpointRouteBuilder app)
    {
        var grp = app.MapGroup("/api/transactions");

        grp.MapPost("/transfer", async (
            TransferRequest req,
            ITransactionProcessor processor,
            ILoggerFactory lf,
            CancellationToken ct) =>
        {
            var logger = lf.CreateLogger("transfer");
            try
            {
                var res = await processor.TransferAsync(req, ct);
                if (!res.Ok && res.Decision == "BLOCK")
                    return Results.BadRequest(new { message = "Blocked by fraud engine", risk = res.Risk });
                return Results.Ok(res);
            }
            catch (KeyNotFoundException ex)
            {
                return Results.NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
            catch (HttpRequestException ex)
            {
                logger.LogError(ex, "Fraud service unavailable");
                return Results.Problem("Fraud service unavailable", statusCode: 503);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Transfer failed");
                return Results.Problem("Transfer failed", statusCode: 500);
            }
        });

        return app;
    }
}
