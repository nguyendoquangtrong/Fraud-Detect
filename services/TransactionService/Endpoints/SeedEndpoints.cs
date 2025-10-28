using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Endpoints;

public static class SeedEndpoints
{
    public static IEndpointRouteBuilder Map(this IEndpointRouteBuilder app)
    {
        app.MapPost("/seed-accounts", async (AppDbContext db) =>
        {
            if (!await db.Accounts.AnyAsync())
            {
                db.Accounts.AddRange(
                    new Account { Number = "C1231006815", Name = "Alice", Balance = 170136m },
                    new Account { Number = "C553264065",  Name = "Bob",   Balance = 0m }
                );
                await db.SaveChangesAsync();
            }
            return Results.Ok(new { ok = true });
        });
        return app;
    }
}