namespace KINORA.Services;

public static class Fmt
{
    /// <summary>mm:ss (rundet op, så 59,2 s vises som 01:00).</summary>
    public static string Time(TimeSpan ts)
    {
        var total = (int)Math.Ceiling(Math.Max(0, ts.TotalSeconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    /// <summary>Fx "2t 05m" / "2h 05m" eller "12m" (enhed afhænger af sprog).</summary>
    public static string Duration(double seconds)
    {
        var total = (int)Math.Max(0, seconds);
        var h = total / 3600;
        var m = total % 3600 / 60;
        var hUnit = Loc.Get("Dur.H");
        var mUnit = Loc.Get("Dur.M");
        return h > 0 ? $"{h}{hUnit} {m:00}{mUnit}" : $"{m}{mUnit}";
    }
}
