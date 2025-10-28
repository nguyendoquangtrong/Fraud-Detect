namespace Application.Services.Interfaces;

public interface IKafkaProducer
{
    Task ProduceAsync(string topic, string key, object value, CancellationToken ct = default);
}