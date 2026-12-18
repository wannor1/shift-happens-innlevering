// Gjør spillets klokkeslett om til vinkler på en vanlig tolvtimers urskive.
public static class AnalogClockAngles
{
    public static float HourHandDegrees(double hour)
    {
        // Timeviseren beveger seg også mellom timetallene.
        return (float)(hour % 12d * 30d);
    }

    public static float MinuteHandDegrees(double hour)
    {
        // Desimaldelen av timen gir minuttviserens plassering gjennom en hel runde.
        return (float)(hour % 1d * 360d);
    }
}
