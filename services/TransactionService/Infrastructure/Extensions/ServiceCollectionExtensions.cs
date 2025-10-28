using Infrastructure.Data;
using Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Application.Options;

namespace Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
     public static IServiceCollection AddAppInfrastructure(this IServiceCollection services, IConfiguration cfg)
    {
        // DbContext từ ConnectionStrings (fail fast nếu thiếu)
        var pgConn = cfg.GetConnectionString("Postgres")
                  ?? throw new InvalidOperationException("Missing ConnectionStrings:Postgres");
        services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(pgConn));

        // HttpClient tới Fraud: base address lấy từ Options (Fraud:BaseUrl)
        services.AddHttpClient("fraud", (sp, c) =>
        {
            var fraud = sp.GetRequiredService<IOptions<FraudOptions>>().Value;
            c.BaseAddress = new Uri(fraud.BaseUrl);
            c.Timeout = TimeSpan.FromSeconds(10);
        });

        // Kafka broker + topic từ Options
        services.AddSingleton(sp =>
        {
            var k = sp.GetRequiredService<IOptions<KafkaOptions>>().Value;
            return new KafkaBrokerHolder(k.Broker); // hoặc inject KafkaOptions trực tiếp
        });

        // Clock
        services.AddSingleton<IClock, UtcClock>();

        return services;
    }

    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddScoped<Application.Services.Interfaces.IFraudClient, Application.Services.FraudClient>();
        services.AddSingleton<Application.Services.Interfaces.IKafkaProducer, Application.Services.KafkaProducer>();
        services.AddScoped<Application.Services.Interfaces.ITransactionProcessor, Application.Services.TransactionProcessor>();
        return services;
    }

    public static IServiceCollection AddAppEndpoints(this IServiceCollection services)
    {
        // chỉ cần để có thể gọi extension MapAppEndpoints()
        return services;
    }

    public static IEndpointRouteBuilder MapAppEndpoints(this IEndpointRouteBuilder app)
    {
        Endpoints.HealthEndpoints.Map(app);
        Endpoints.SeedEndpoints.Map(app);
        Endpoints.TransactionEndpoints.Map(app);
        return app;
    }
}

public sealed record KafkaBrokerHolder(string BootstrapServers);
