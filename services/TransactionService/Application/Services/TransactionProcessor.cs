using Application.Dtos;
using Application.Options;
using Application.Services.Interfaces;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TransactionService.Infrastructure.Diagnostics;

namespace Application.Services;

public class TransactionProcessor : ITransactionProcessor
{
    private readonly AppDbContext _db;
    private readonly IFraudClient _fraud;
    private readonly IKafkaProducer _kafka;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _httpContext;
    private readonly string _topicRequested;
    private readonly string _topicScored;
    private readonly string _topicDecision;
    private readonly string _topicRecorded;
    private readonly float _fallbackThreshold;

    public TransactionProcessor(
        AppDbContext db,
        IFraudClient fraud,
        IKafkaProducer kafka,
        IClock clock,
        IHttpContextAccessor httpContext,
        IOptions<KafkaOptions> kafkaOpt,
        IOptions<FraudOptions> fraudOpt)
    {
        _db = db; _fraud = fraud; _kafka = kafka; _clock = clock; _httpContext = httpContext;
        var kafkaTopics = kafkaOpt.Value.Topics ?? throw new InvalidOperationException("Kafka topics configuration missing");
        _topicRequested = kafkaTopics.Requested;
        _topicScored = kafkaTopics.Scored;
        _topicDecision = kafkaTopics.Decision;
        _topicRecorded = kafkaTopics.Recorded;
        _fallbackThreshold = fraudOpt.Value.Threshold <= 0 ? 0.80f : fraudOpt.Value.Threshold;
    }

    public async Task<TransferResponse> TransferAsync(TransferRequest req, CancellationToken ct = default)
    {
        if (req.Amount <= 0) throw new ArgumentException("Amount must be > 0");

        var txId = ResolveTxId();

        var from = await _db.Accounts.FirstOrDefaultAsync(a => a.Number == req.FromAccount, ct)
                   ?? throw new KeyNotFoundException("FromAccount not found");
        var to = await _db.Accounts.FirstOrDefaultAsync(a => a.Number == req.ToAccount, ct)
                   ?? throw new KeyNotFoundException("ToAccount not found");

        var normalizedType = req.Type.ToUpperInvariant();
        var step = req.Step ?? _clock.CurrentStepUtc();
        var oldOrg = from.Balance;
        var newOrg = from.Balance - req.Amount;
        var oldDst = to.Balance;
        var newDst = to.Balance + req.Amount;
        var requestCreatedAt = DateTime.UtcNow;

         await PublishEventAsync(_topicRequested, "tx.requested", new
        {
            txId,
            type = normalizedType,
            amount = req.Amount,
            currency = req.Currency,
            nameOrig = from.Number,
            nameDest = to.Number,
            createdAt = requestCreatedAt
        }, ct);

        if (from.Status != "ACTIVE" || to.Status != "ACTIVE")
            throw new InvalidOperationException("Account inactive");

        if (from.Balance < req.Amount)
            throw new InvalidOperationException("Insufficient balance");
            
        var input = new TxInput(
            step, normalizedType, (double)req.Amount,
            from.Number, (double)oldOrg, (double)newOrg,
            to.Number, (double)oldDst, (double)newDst
        );

        var scored = await _fraud.ScoreAsync(input, ct);
        var decision = scored.decision.ToUpperInvariant();

        var threshold = (float)(scored.threshold ?? _fallbackThreshold);
        await PublishEventAsync(_topicScored, "tx.scored", BuildScoreEvent(txId, normalizedType, req.Amount, from.Number, to.Number, oldOrg, newOrg, oldDst, newDst, scored.debug), ct);
        await PublishEventAsync(_topicDecision, "tx.decision", new
        {
            txId,
            risk = scored.risk,
            decision,
            threshold
        }, ct);

        var rec = new TxRecord
        {
            Step = step,
            Type = normalizedType,
            Amount = req.Amount,
            NameOrig = from.Number,
            OldBalanceOrg = oldOrg,
            NewBalanceOrg = newOrg,
            NameDest = to.Number,
            OldBalanceDest = oldDst,
            NewBalanceDest = newDst,
            ModelRisk = (float)scored.risk,
            ModelDecision = decision,
            Status = decision switch
            {
                "BLOCK" => "BLOCKED",
                "REVIEW" => "PENDING",
                _ => "COMPLETED"
            },
            FraudThreshold = threshold,
            Reason = decision switch
            {
                "BLOCK" => "Model decision BLOCK (risk >= threshold)",
                "REVIEW" => "Model decision REVIEW (risk between review & block)",
                _ => "Model decision ALLOW",
            },
            CreatedAt = requestCreatedAt
        };
        
        if (decision != "ALLOW")
        {
            _db.Transactions.Add(rec);
            await _db.SaveChangesAsync(ct);
            await PublishEventAsync(_topicRecorded, "tx.recorded", BuildRecordEvent(txId, rec, scored.debug), ct);
            return new TransferResponse(false, decision, scored.risk, rec.Id);
        }

        using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            from.Balance -= req.Amount;
            to.Balance   += req.Amount;
            rec.Status = "COMPLETED";
            rec.UpdatedAt = DateTime.UtcNow;
            _db.Transactions.Add(rec);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await PublishEventAsync(_topicRecorded, "tx.recorded", BuildRecordEvent(txId, rec, scored.debug), ct);
            return new TransferResponse(true, decision, scored.risk, rec.Id);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private string ResolveTxId()
    {
        var ctx = _httpContext.HttpContext;
        if (ctx != null)
        {
            if (ctx.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value) &&
                value is string s &&
                !string.IsNullOrWhiteSpace(s))
            {
                return s;
            }

            if (ctx.Request.Headers.TryGetValue(CorrelationIdMiddleware.HeaderName, out var header) &&
                !string.IsNullOrWhiteSpace(header))
            {
                return header.ToString();
            }
        }

        return Guid.NewGuid().ToString("N");
    }

    private Task PublishEventAsync(string topic, string key, object payload, CancellationToken ct) =>
        _kafka.ProduceAsync(topic, key, payload, ct);

    private static IDictionary<string, object?> BuildScoreEvent(
        string txId,
        string type,
        decimal amount,
        string nameOrig,
        string nameDest,
        decimal oldbalanceOrg,
        decimal newbalanceOrg,
        decimal oldbalanceDest,
        decimal newbalanceDest,
        Dictionary<string, double>? debug)
    {
        var evt = new Dictionary<string, object?>
        {
            ["txId"] = txId,
            ["type"] = type,
            ["amount"] = amount,
            ["nameOrig"] = nameOrig,
            ["oldbalanceOrg"] = oldbalanceOrg,
            ["newbalanceOrig"] = newbalanceOrg,
            ["nameDest"] = nameDest,
            ["oldbalanceDest"] = oldbalanceDest,
            ["newbalanceDest"] = newbalanceDest
        };

        if (debug != null)
        {
            foreach (var kv in debug)
            {
                evt[kv.Key] = kv.Value;
            }
        }

        return evt;
    }

    private static object BuildRecordEvent(string txId, TxRecord rec, Dictionary<string, double>? debug)
    {
        return new
        {
            txId,
            type = rec.Type,
            amount = rec.Amount,
            nameOrig = rec.NameOrig,
            nameDest = rec.NameDest,
            modelRisk = rec.ModelRisk,
            modelDecision = rec.ModelDecision,
            status = rec.Status,
            createdAt = rec.CreatedAt,
            updatedAt = rec.UpdatedAt,
            fraudThreshold = rec.FraudThreshold,
            reason = rec.Reason,
            fraudDebug = debug
        };
    }
}
