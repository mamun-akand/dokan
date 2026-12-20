using System.Collections.Concurrent;

namespace ECommerceSaaS.Infrastructure.ProductData;

/// <summary>
/// Keeps a free source inside its limits (per minute, per day) for the whole server: a read over the limit
/// is not sent at all, so the source never blocks us. In memory - a restart starts the count again, which
/// the limits we set leave room for.
/// </summary>
public sealed class RateGate
{
    private static readonly ConcurrentDictionary<string, RateGate> Gates = new();

    private readonly int _perMinute;
    private readonly int _perDay;
    private readonly object _lock = new();
    private DateTime _minute;
    private DateTime _day;
    private int _minuteCount;
    private int _dayCount;

    private RateGate(int perMinute, int perDay)
    {
        _perMinute = perMinute;
        _perDay = perDay;
    }

    public static RateGate For(string source, int perMinute, int perDay) =>
        Gates.GetOrAdd(source, _ => new RateGate(perMinute, perDay));

    public bool TryPass()
    {
        var now = DateTime.UtcNow;

        lock (_lock)
        {
            var minute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc);
            if (minute != _minute)
            {
                _minute = minute;
                _minuteCount = 0;
            }

            if (now.Date != _day)
            {
                _day = now.Date;
                _dayCount = 0;
            }

            if (_minuteCount >= _perMinute || _dayCount >= _perDay)
            {
                return false;
            }

            _minuteCount++;
            _dayCount++;
            return true;
        }
    }
}
