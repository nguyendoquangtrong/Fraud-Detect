using System.Text.Json.Serialization;

namespace SearchService.Models;

public class TxDoc
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int Step { get; set; }
    public string Type { get; set; } = "";
    public decimal Amount { get; set; }
    public string NameOrig { get; set; } = "";
    public string NameDest { get; set; } = "";
    public float ModelRisk { get; set; }
    public string ModelDecision { get; set; } = "";
    public DateTime CreatedAt { get; set; }  // UTC
    public Dictionary<string, double>? FraudDebug { get; set; }
}
