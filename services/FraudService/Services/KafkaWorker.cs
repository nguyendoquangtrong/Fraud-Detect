// services/FraudService/Services/KafkaWorker.cs
using Confluent.Kafka;
using System.Text.Json;
using FraudService.Models;

namespace FraudService.Services;

public sealed class KafkaWorker : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<KafkaWorker> _logger;
    private readonly string _inputTopic;
    private readonly string _outputTopic;
    private readonly ConsumerConfig _consumerConfig;
    private readonly ProducerConfig _producerConfig;
    private readonly double _threshold;

    public KafkaWorker(IConfiguration cfg, IServiceProvider sp, ILogger<KafkaWorker> logger)
    {
        _sp = sp; _logger = logger;
        _inputTopic  = cfg["Kafka:InputTopic"]  ?? "transactions";
        _outputTopic = cfg["Kafka:OutputTopic"] ?? "fraud_results";
        _threshold   = double.TryParse(cfg["Fraud:Threshold"], out var th) ? th : 0.80;

        _consumerConfig = new ConsumerConfig
        {
            BootstrapServers = cfg["Kafka:BootstrapServers"],
            GroupId = cfg["Kafka:GroupId"] ?? "fraudservice",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };

        _producerConfig = new ProducerConfig
        {
            BootstrapServers = cfg["Kafka:BootstrapServers"]
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var consumer = new ConsumerBuilder<string, string>(_consumerConfig).Build();
        using var producer = new ProducerBuilder<string, string>(_producerConfig).Build();

        consumer.Subscribe(_inputTopic);
        _logger.LogInformation("KafkaWorker subscribed {topic}", _inputTopic);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var cr = consumer.Consume(stoppingToken);
                var evt = JsonSerializer.Deserialize<TransactionEvent>(cr.Message.Value);
                if (evt is null) continue;

                using var scope = _sp.CreateScope();
                var fv     = scope.ServiceProvider.GetRequiredService<FeatureVectorizer>();
                var scorer = scope.ServiceProvider.GetRequiredService<OnnxScoring>();

                var (vec, _) = fv.BuildVector(evt);
                var (risk, decision) = scorer.Score(vec, block: _threshold, review: 0.50);
                var isFraud = risk >= _threshold;

                var result = new
                {
                    evt.TransactionId,
                    evt.Timestamp,
                    Score = risk,
                    Decision = decision,
                    IsFraud = isFraud,
                    Threshold = _threshold,
                    Model = "fraud_detection_onnx"
                };

                var json = JsonSerializer.Serialize(result);
                await producer.ProduceAsync(
                    _outputTopic,
                    new Message<string, string> { Key = evt.TransactionId ?? Guid.NewGuid().ToString(), Value = json },
                    stoppingToken);

                _logger.LogInformation("[{tx}] risk={Risk:0.000} -> fraud={Fraud}", evt.TransactionId, risk, isFraud);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KafkaWorker error");
                await Task.Delay(500, stoppingToken);
            }
        }
    }
}
