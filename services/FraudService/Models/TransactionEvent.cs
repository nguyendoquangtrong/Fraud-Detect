namespace FraudService.Models;

public record TransactionEvent(
    int step, string type, double amount,
    string nameOrig, double oldbalanceOrg, double newbalanceOrig,
    string nameDest, double oldbalanceDest, double newbalanceDest,
    string? TransactionId = null, DateTime? Timestamp = null
);
