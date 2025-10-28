namespace Domain.Common;

public interface IClock
{
    int CurrentStepUtc(); // step = tổng giờ từ epoch
}

public sealed class UtcClock : IClock
{
    public int CurrentStepUtc()
    {
        var hours = (int)Math.Floor((DateTime.UtcNow - DateTime.UnixEpoch).TotalHours);
        return Math.Max(1, hours);
    }
}