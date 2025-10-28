// services/FraudService/Services/FeatureVectorizer.cs
using FraudService.Models;

namespace FraudService.Services;

public class FeatureVectorizer
{
    public (float[] vec, Dictionary<string,double> debug) BuildVector(TransactionEvent e)
    {
        // 6 numeric gốc
        double amount         = e.amount;
        double oldOrg         = e.oldbalanceOrg;
        double newOrg         = e.newbalanceOrig;
        double oldDst         = e.oldbalanceDest;
        double newDst         = e.newbalanceDest;

        // Định nghĩa khớp huấn luyện phổ biến:
        // - isAccountEmptied: tài khoản nguồn bị "rỗng" sau giao dịch
        // (tuỳ tập huấn luyện, thường = 1 nếu newbalanceOrig == 0 và amount > 0)
        double isAccountEmptied = (amount > 0 && Math.Abs(newOrg) < 1e-6) ? 1 : 0;

        // - errorBalanceOrig / errorBalanceDest: sai số cập nhật số dư (CÓ DẤU, KHÔNG abs)
        double errorBalanceOrig = oldOrg - amount - newOrg;
        double errorBalanceDest = oldDst + amount - newDst;

        // One-hot type (đúng 4 cột theo metadata)
        int typeCashOut = string.Equals(e.type, "CASH_OUT", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        int typeDebit   = string.Equals(e.type, "DEBIT",    StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        int typePayment = string.Equals(e.type, "PAYMENT",  StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        int typeTransf  = string.Equals(e.type, "TRANSFER", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        // VECTOR THEO THỨ TỰ CHÍNH XÁC CỦA METADATA
        var vec = new float[]
        {
            (float)amount,
            (float)oldOrg,
            (float)newOrg,
            (float)oldDst,
            (float)newDst,
            (float)isAccountEmptied,
            (float)errorBalanceOrig,
            (float)errorBalanceDest,
            (float)typeCashOut,
            (float)typeDebit,
            (float)typePayment,
            (float)typeTransf
        };

        // debug để đối chiếu
        var dbg = new Dictionary<string,double>
        {
            ["amount"]           = amount,
            ["oldbalanceOrg"]    = oldOrg,
            ["newbalanceOrig"]   = newOrg,
            ["oldbalanceDest"]   = oldDst,
            ["newbalanceDest"]   = newDst,
            ["isAccountEmptied"] = isAccountEmptied,
            ["errorBalanceOrig"] = errorBalanceOrig,
            ["errorBalanceDest"] = errorBalanceDest,
            ["type_CASH_OUT"]    = typeCashOut,
            ["type_DEBIT"]       = typeDebit,
            ["type_PAYMENT"]     = typePayment,
            ["type_TRANSFER"]    = typeTransf
        };

        return (vec, dbg);
    }
}
