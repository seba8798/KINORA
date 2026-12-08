using System.Windows.Media;
using KINORA.Services;

namespace KINORA.Models;

public enum ActivityKind
{
    Sit,
    Stand,
    Move
}

/// <summary>
/// En aktivitet i rytmen. Alle tekster hentes fra Loc, så de følger Windows-sproget.
/// </summary>
public sealed class ActivityVm : ObservableObject
{
    private int _minutes;
    private bool _isActive;
    private string _badgeText = "";

    public ActivityVm(
        ActivityKind kind,
        string emoji,
        int recommendedMinutes,
        int step,
        Color accent,
        int minutes)
    {
        Kind = kind;
        Emoji = emoji;
        RecommendedMinutes = recommendedMinutes;
        Step = step;
        AccentColor = accent;

        AccentBrush = new SolidColorBrush(accent);
        AccentBrush.Freeze();
        SoftBrush = new SolidColorBrush(Color.FromArgb(0x2E, accent.R, accent.G, accent.B));
        SoftBrush.Freeze();

        _minutes = Math.Clamp(minutes, MinMinutes, MaxMinutes);
    }

    public const int MinMinutes = 1;
    public const int MaxMinutes = 180;

    public ActivityKind Kind { get; }
    public string Emoji { get; }
    public int RecommendedMinutes { get; }
    public int Step { get; }
    public Color AccentColor { get; }
    public Brush AccentBrush { get; }
    public Brush SoftBrush { get; }

    private string Key(string part) => $"Activity.{Kind}.{part}";

    public string Name => Loc.Get(Key("Name"));
    public string Tip => Loc.Get(Key("Tip"));
    public string ReminderTitle => Loc.Get(Key("ReminderTitle"));
    public string RecommendationText => Loc.Format("Reco", RecommendedMinutes);

    public string ReminderMessage
        => Loc.Format("ReminderMessage", Loc.Get(Key("Action")), Loc.Minutes(Minutes), Tip);

    public event Action<ActivityVm>? MinutesChanged;

    public int Minutes
    {
        get => _minutes;
        set
        {
            var v = Math.Clamp(value, MinMinutes, MaxMinutes);
            if (Set(ref _minutes, v))
            {
                Raise(nameof(MinutesText));
                MinutesChanged?.Invoke(this);
            }
        }
    }

    public string MinutesText => _minutes.ToString();

    public bool IsActive
    {
        get => _isActive;
        set => Set(ref _isActive, value);
    }

    public string BadgeText
    {
        get => _badgeText;
        set
        {
            if (Set(ref _badgeText, value))
            {
                Raise(nameof(HasBadge));
            }
        }
    }

    public bool HasBadge => !string.IsNullOrEmpty(_badgeText);
}
