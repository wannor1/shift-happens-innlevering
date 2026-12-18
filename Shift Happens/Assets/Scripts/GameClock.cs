using System;

// Holder spillets tid uavhengig av lys og brukergrensesnitt.
public sealed class GameClock
{
    private double totalHours;

    public double Hour => totalHours % 24d;
    public int DayNumber => (int)Math.Floor(totalHours / 24d) + 1;
    public int MinuteOfDay => (int)(Hour * 60d);

    public GameClock(double startHour)
    {
        if (!IsFinite(startHour) || startHour < 0d || startHour >= 24d)
        {
            throw new ArgumentOutOfRangeException(nameof(startHour));
        }

        totalHours = startHour;
    }

    public void SetHour(double hour)
    {
        if (!IsFinite(hour) || hour < 0d || hour >= 24d)
            throw new ArgumentOutOfRangeException(nameof(hour));

        // Beholder dagens dato når en utviklertest flytter klokkeslettet.
        totalHours = (DayNumber - 1) * 24d + hour;
    }

    public void Restore(int day, double hour)
    {
        if (day < 1 || !IsFinite(hour) || hour < 0d || hour >= 24d) throw new ArgumentOutOfRangeException();
        totalHours = (day - 1) * 24d + hour;
    }

    public void Advance(double seconds, double dayLengthInMinutes)
    {
        // Avviser ugyldige tidsverdier før de kan ødelegge klokken.
        if (!IsFinite(seconds) || seconds < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        if (!IsFinite(dayLengthInMinutes) || dayLengthInMinutes <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(dayLengthInMinutes));
        }

        // Gjør virkelig tid om til spilletimer og beholder hele døgn i telleren.
        totalHours += seconds * 24d / (dayLengthInMinutes * 60d);
    }

    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
