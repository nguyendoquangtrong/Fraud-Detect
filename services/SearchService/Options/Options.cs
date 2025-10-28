namespace SearchService.Options;

public record KafkaOptions
{
    public string BootstrapServers { get; init; } = "";
    public string InputTopic { get; init; } = "transactions";
    public string GroupId { get; init; } = "searchservice";
}

public record OSOptions
{
    public string Uri { get; init; } = "https://localhost:9200";
    public string Index { get; init; } = "tx-logs";
    public string? Username { get; init; }
    public string? Password { get; init; }
    public bool DisableServerCertificateValidation { get; init; }
}
