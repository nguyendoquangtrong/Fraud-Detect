// services/FraudService/Program.cs
using FraudService.Models;
using FraudService.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// DI
builder.Services.AddSingleton<FeatureVectorizer>(); // <- không truyền tham số
builder.Services.AddSingleton(new OnnxScoring(
    modelPath: builder.Configuration["Model:Path"] ?? "/app/model.onnx"));
// Nếu sau này bạn đổi FeatureVectorizer có ctor(IConfiguration) thì vẫn giữ dòng trên.

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();            // /openapi/v1.json
    app.MapScalarApiReference(); // /scalar
}

app.MapGet("/health", () => Results.Ok(new { ok = true }));

app.MapPost("/score", (TransactionEvent e, FeatureVectorizer fv, OnnxScoring scorer, IConfiguration cfg) =>
{
    var (vec, dbg) = fv.BuildVector(e);
    var threshold = double.TryParse(cfg["Fraud:Threshold"], out var th) ? th : 0.80;
    var (risk, decision) = scorer.Score(vec, block: threshold, review: 0.50);

    return Results.Ok(new
    {
        e.TransactionId,
        e.Timestamp,
        Score = risk,
        Decision = decision,
        IsFraud = risk >= threshold,
        Threshold = threshold,
        Debug = dbg
    });
});

app.Run();
