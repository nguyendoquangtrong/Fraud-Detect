
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using OpenSearch.Client;
using SearchService.Models;
using SearchService.Options;
using System.Text.Json;
namespace SearchService.Infrastructure;

public class KafkaIngestWorker : BackgroundService
{
    private readonly KafkaOptions _kopt;
    private readonly OpenSearchClient _os;
    private readonly OSOptions _osopt;
    private readonly ILogger<KafkaIngestWorker> _log;

    public KafkaIngestWorker(IOptions<KafkaOptions> kopt, OpenSearchClient os, IOptions<OSOptions> osopt, ILogger<KafkaIngestWorker> log)
    { _kopt = kopt.Value; _os = os; _osopt = osopt.Value; _log = log; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cfg = new ConsumerConfig {
            BootstrapServers = _kopt.BootstrapServers,
            GroupId = _kopt.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };
        using var consumer = new ConsumerBuilder<string, string>(cfg).Build();
        consumer.Subscribe(_kopt.InputTopic);
        _log.LogInformation("Search ingest subscribed {topic}", _kopt.InputTopic);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var cr = consumer.Consume(stoppingToken);
                var doc = JsonSerializer.Deserialize<TxDoc>(cr.Message.Value, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (doc is null) continue;
                doc.Id = doc.Id ?? Guid.NewGuid().ToString("N");
                var idx = await _os.IndexAsync(doc, i => i.Index(_osopt.Index).Id(doc.Id), stoppingToken);
                if (!idx.IsValid) _log.LogWarning("Index fail: {Err}", idx.OriginalException?.Message);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                _log.LogError(ex, "Ingest error");
                await Task.Delay(500, stoppingToken);
            }
        }
    }
}
