using Microsoft.Extensions.Options;
using OpenSearch.Client;
using SearchService.Models;
using SearchService.Options;

namespace SearchService.Infrastructure;
public class IndexBootstrapper : IHostedService
{
    private readonly IOptions<OSOptions> _opt;
    private readonly OpenSearchClient _client;
    private readonly ILogger<IndexBootstrapper> _log;
    public IndexBootstrapper(IOptions<OSOptions> opt, OpenSearchClient client, ILogger<IndexBootstrapper> log)
    { _opt = opt; _client = client; _log = log; }
    public async Task StartAsync(CancellationToken ct)
    {
        var index = _opt.Value.Index;
        var exists = await _client.Indices.ExistsAsync(index, d => d, ct);
        if (exists.Exists) return;

        var resp = await _client.Indices.CreateAsync(index, c => c
            .Map<TxDoc>(m => m.AutoMap()
                .Properties(ps => ps
                    .Keyword(k => k.Name(n => n.Type))
                    .Keyword(k => k.Name(n => n.NameOrig))
                    .Keyword(k => k.Name(n => n.NameDest))
                    .Keyword(k => k.Name(n => n.ModelDecision))
                    .Number(n => n.Name(p => p.Amount).Type(NumberType.Double))
                    .Number(n => n.Name(p => p.ModelRisk).Type(NumberType.Float))
                    .Date(d => d.Name(p => p.CreatedAt))
                    .Object<Dictionary<string, double>>(o => o
                        .Name(n => n.FraudDebug)                        
                        .Enabled(true)                
                    )
                )
            ), ct);
        if (!resp.IsValid) _log.LogError("Create index failed: {Err}", resp.OriginalException?.Message);
        else _log.LogInformation("Index {Index} created", index);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
