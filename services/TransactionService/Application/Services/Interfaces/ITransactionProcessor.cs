using Application.Dtos;

namespace Application.Services.Interfaces;

public interface ITransactionProcessor
{
    Task<TransferResponse> TransferAsync(TransferRequest req, CancellationToken ct = default);
}