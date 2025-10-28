using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities;

public class TxRecord
{
    public long Id { get; set; }
    public int Step { get; set; }
    public string Type { get; set; } = default!;
    public decimal Amount { get; set; }
    public string NameOrig { get; set; } = default!;
    public decimal OldBalanceOrg { get; set; }
    public decimal NewBalanceOrg { get; set; }
    public string NameDest { get; set; } = default!;
    public decimal OldBalanceDest { get; set; }
    public decimal NewBalanceDest { get; set; }
    public float ModelRisk { get; set; }
    public string ModelDecision { get; set; } = default!;
    public string Status { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public float? FraudThreshold { get; set; }       
    public string? Reason { get; set; }              
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
}