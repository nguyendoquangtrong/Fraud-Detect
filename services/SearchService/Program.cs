using Microsoft.OpenApi.Models;
using Microsoft.Extensions.Options;
using OpenSearch.Client;
using SearchService.Options;
using SearchService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// config reload + env override
builder.Configuration
    .AddJsonFile("appsettings.json", optional:true, reloadOnChange:true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional:true, reloadOnChange:true)
    .AddEnvironmentVariables();

// options
builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection("Kafka"));
builder.Services.Configure<OSOptions>(builder.Configuration.GetSection("OpenSearch"));

// OpenSearch client
builder.Services.AddSingleton(sp =>
{
    var opt = sp.GetRequiredService<IOptions<OSOptions>>().Value;
    var uri = new Uri(opt.Uri);

    var settings = new ConnectionSettings(uri)
        .DefaultIndex(opt.Index)
        .ServerCertificateValidationCallback((_, __, ___, ____) => true); // chấp nhận self-signed
    if (!string.IsNullOrEmpty(opt.Username) && !string.IsNullOrEmpty(opt.Password))
        settings = settings.BasicAuthentication(opt.Username, opt.Password);

    return new OpenSearchClient(settings);
});

// ensure index at startup
builder.Services.AddHostedService<IndexBootstrapper>();

// Kafka consumer (ingest)
builder.Services.AddHostedService<KafkaIngestWorker>();

// repos/services
builder.Services.AddScoped<TxSearchRepo>();

// endpoints
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SearchService", Version = "v1" }));

var app = builder.Build();
app.UseSwagger(); app.UseSwaggerUI();

app.MapGet("/health", () => new { ok = true });

// search
app.MapGet("/api/search", async (TxSearchRepo repo, string? query, string? type, DateTime? from, DateTime? to, int page = 1, int size = 20)
    => Results.Ok(await repo.SearchAsync(query, type, from, to, page, size)));

// stats summary
app.MapGet("/api/stats/summary", async (TxSearchRepo repo, DateTime? from, DateTime? to)
    => Results.Ok(await repo.SummaryAsync(from, to)));

// top destination
app.MapGet("/api/stats/top-dest", async (TxSearchRepo repo, DateTime? from, DateTime? to, int size = 10)
    => Results.Ok(await repo.TopDestAsync(from, to, size)));

// timeseries
app.MapGet("/api/stats/timeseries", async (TxSearchRepo repo, DateTime? from, DateTime? to, string interval = "1h")
    => Results.Ok(await repo.TimeSeriesAsync(from, to, interval)));

app.Run();

