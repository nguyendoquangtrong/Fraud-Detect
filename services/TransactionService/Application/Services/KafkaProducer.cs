using Confluent.Kafka;
using System.Text.Json;
using Application.Services.Interfaces;
using Infrastructure.Extensions;

namespace Application.Services;

public class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer;
    public KafkaProducer(KafkaBrokerHolder holder)
    {
        var cfg = new ProducerConfig
        {
            BootstrapServers = holder.BootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true
        };
        _producer = new ProducerBuilder<string, string>(cfg).Build();
    }

    public async Task ProduceAsync(string topic, string key, object value, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(value);
        await _producer.ProduceAsync(topic, new Message<string, string>{ Key = key, Value = json }, ct);
    }

    public void Dispose() => _producer.Flush(TimeSpan.FromSeconds(5));
}