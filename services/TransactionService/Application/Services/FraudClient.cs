using System.Net.Http.Json;
using Application.Dtos;
using Application.Services.Interfaces;

namespace Application.Services;
public class FraudClient : IFraudClient
{
    private readonly IHttpClientFactory _http;
    private readonly ILogger<FraudClient> _logger;

    public FraudClient(IHttpClientFactory http, ILogger<FraudClient> logger)
    {
        _http = http; _logger = logger;
    }

    public async Task<ScoreDto> ScoreAsync(TxInput input, CancellationToken ct = default)
    {
        var client = _http.CreateClient("fraud");
        var resp = await client.PostAsJsonAsync("/score", input, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            _logger.LogError("Fraud /score failed {Status} {Body}", (int)resp.StatusCode, body);
            throw new InvalidOperationException("Fraud service unavailable");
        }
        var dto = await resp.Content.ReadFromJsonAsync<ScoreDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Invalid fraud response");
    }
}
