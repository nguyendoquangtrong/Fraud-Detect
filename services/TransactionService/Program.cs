using Application;
using Infrastructure.Extensions;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.Options;
using Application.Options;
using TransactionService.Infrastructure.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
       .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
       .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
       .AddEnvironmentVariables();

builder.Services.AddOptions<FraudOptions>()
        .Bind(builder.Configuration.GetSection("Fraud"))
        .Validate(o => !string.IsNullOrWhiteSpace(o.BaseUrl), "Fraud:BaseUrl is required")
        .ValidateOnStart();

builder.Services.AddOptions<KafkaOptions>()
        .Bind(builder.Configuration.GetSection("Kafka"))
        .Validate(o => !string.IsNullOrWhiteSpace(o.Broker), "Kafka:Broker is required")
        .Validate(o => o.Topics != null, "Kafka:Topics is required")
        .Validate(o => !string.IsNullOrWhiteSpace(o.Topics.Requested), "Kafka:Topics:Requested is required")
        .Validate(o => !string.IsNullOrWhiteSpace(o.Topics.Scored), "Kafka:Topics:Scored is required")
        .Validate(o => !string.IsNullOrWhiteSpace(o.Topics.Decision), "Kafka:Topics:Decision is required")
        .Validate(o => !string.IsNullOrWhiteSpace(o.Topics.Recorded), "Kafka:Topics:Recorded is required")
        .ValidateOnStart();

builder.Services
    .AddAppInfrastructure(builder.Configuration)   
    .AddAppServices()                             
    .AddAppEndpoints();

builder.Services.Configure<FraudOptions>(builder.Configuration.GetSection("Fraud"));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "TransactionService", Version = "v1" })
);

builder.Services.AddHttpContextAccessor();


var app = builder.Build();

// Auto-migrate (dev)
await app.ApplyMigrationsAsync();
app.UseMiddleware<CorrelationIdMiddleware>();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapAppEndpoints();

app.MapGet("/_debug/config", (IOptionsMonitor<FraudOptions> f, IOptionsMonitor<KafkaOptions> k) =>
    Results.Ok(new { FraudBaseUrl = f.CurrentValue.BaseUrl, Kafka = k.CurrentValue }));

app.Run();
