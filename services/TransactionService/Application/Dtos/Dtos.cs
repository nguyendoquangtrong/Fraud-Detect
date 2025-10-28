namespace Application.Dtos;

public record TransferRequest(
    string FromAccount,
    string ToAccount,
    decimal Amount,
    string Type,
    int? Step = null,
    string Currency = "VND"
);

public record TransferResponse(
    bool Ok,
    string Decision,
    double Risk,
    long TransactionId
);

public record TxInput(
    int step, string type, double amount,
    string nameOrig, double oldbalanceOrg, double newbalanceOrig,
    string nameDest, double oldbalanceDest, double newbalanceDest
);

public record ScoreDto(
    double risk,
    string decision,
    double? threshold,
    Dictionary<string, double>? debug
);
