using Application.Dtos;

namespace Application.Services.Interfaces;

public interface IFraudClient
{
    Task<ScoreDto> ScoreAsync(TxInput input, CancellationToken ct = default);
}