using System.IO;
using System.Text.Json;

namespace KINORA.Services;

public sealed class DailyStats
{
    public string Date { get; set; } = Today();
    public double SitSeconds { get; set; }
    public double StandSeconds { get; set; }
    public double MoveSeconds { get; set; }
    public int Cycles { get; set; }

    public static string Today() => DateTime.Now.ToString("yyyy-MM-dd");
}

public sealed class AppSettings
{
    public int SitMinutes { get; set; } = 60;
    public int StandMinutes { get; set; } = 15;
    public int MoveMinutes { get; set; } = 2;

    public bool ShowPopups { get; set; } = true;
    public bool PlaySound { get; set; } = true;
    public bool AutoContinue { get; set; } = true;

    /// <summary>Minutter før skift hvor der vises et varsel. 0 = slået fra.</summary>
    public int WarnMinutes { get; set; } = 1;

    public DailyStats Stats { get; set; } = new();

    private static string FilePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KINORA",
        "settings.json");

    public static AppSettings Load()
    {
        var s = new AppSettings();
        try
        {
            if (File.Exists(FilePath))
            {
                s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
            }
        }
        catch
        {
            s = new AppSettings();
        }

        s.SitMinutes = Math.Clamp(s.SitMinutes, 1, 180);
        s.StandMinutes = Math.Clamp(s.StandMinutes, 1, 180);
        s.MoveMinutes = Math.Clamp(s.MoveMinutes, 1, 180);
        s.WarnMinutes = Math.Clamp(s.WarnMinutes, 0, 10);
        s.Stats ??= new DailyStats();
        if (s.Stats.Date != DailyStats.Today())
        {
            s.Stats = new DailyStats();
        }

        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Indstillinger er ikke kritiske – ignorer skrivefejl.
        }
    }
}
