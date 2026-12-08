using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KINORA.Models;
using KINORA.Services;

namespace KINORA;

public enum ReminderKind
{
    /// <summary>Varsel kort før skift, med live nedtælling.</summary>
    Warning,

    /// <summary>Selve skiftet – lukker sig selv efter lidt tid.</summary>
    Transition
}

public partial class ReminderWindow : Window
{
    public const int SnoozeMinutes = 5;

    private const double AutoCloseSeconds = 14;

    private readonly ReminderKind _kind;
    private readonly SessionEngine _engine;
    private readonly bool _needsStart;
    private readonly double _initialRemaining;
    private bool _closing;

    public ReminderWindow(ReminderKind kind, ActivityVm activity, SessionEngine engine, bool needsStart)
    {
        InitializeComponent();

        _kind = kind;
        _engine = engine;
        _needsStart = needsStart;
        _initialRemaining = Math.Max(1, engine.Remaining.TotalSeconds);

        AccentStrip.Background = activity.AccentBrush;
        EmojiBadge.Background = activity.SoftBrush;
        Bar.Background = activity.AccentBrush;
        KickerText.Foreground = activity.AccentBrush;
        EmojiText.Text = activity.Emoji;
        SnoozeButton.Content = Loc.Format("Rem.Snooze", SnoozeMinutes);

        if (kind == ReminderKind.Warning)
        {
            KickerText.Text = Loc.Get("Rem.Soon");
            TitleText.Text = activity.Name;
            MessageText.Text = Loc.Get("Rem.WarnMsg");
            CountdownText.Visibility = Visibility.Visible;
            CountdownText.Text = Fmt.Time(engine.Remaining);
            SnoozeButton.Visibility = Visibility.Collapsed;
            PrimaryButton.Content = Loc.Get("Rem.Understood");

            engine.Ticked += OnEngineTicked;
            Closed += (_, _) => engine.Ticked -= OnEngineTicked;
        }
        else
        {
            KickerText.Text = Loc.Get("Rem.Now");
            TitleText.Text = activity.ReminderTitle;
            MessageText.Text = activity.ReminderMessage;
            PrimaryButton.Content = needsStart ? Loc.Get("Rem.StartNow") : Loc.Get("Rem.Ok");
        }

        PrimaryButton.Background = activity.AccentBrush;
        Loaded += OnLoaded;
    }

    public event Action? SnoozeRequested;
    public event Action? StartRequested;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var wa = SystemParameters.WorkArea;
        Left = wa.Right - ActualWidth - 6;
        var finalTop = wa.Bottom - ActualHeight - 6;
        Top = finalTop + 30;

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));

        var slide = new DoubleAnimation(finalTop + 30, finalTop, TimeSpan.FromMilliseconds(380))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        slide.Completed += (_, _) =>
        {
            BeginAnimation(TopProperty, null);
            Top = finalTop;
        };
        BeginAnimation(TopProperty, slide);

        if (_kind == ReminderKind.Transition)
        {
            CountdownText.Visibility = Visibility.Collapsed;

            var bar = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(AutoCloseSeconds));
            bar.Completed += (_, _) => CloseAnimated();
            BarScale.BeginAnimation(ScaleTransform.ScaleXProperty, bar);
        }
    }

    private void OnEngineTicked()
    {
        if (_closing)
        {
            return;
        }

        var rem = _engine.Remaining;
        CountdownText.Text = Fmt.Time(rem);
        BarScale.ScaleX = Math.Clamp(rem.TotalSeconds / _initialRemaining, 0, 1);
    }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        if (_kind == ReminderKind.Transition && _needsStart)
        {
            StartRequested?.Invoke();
        }

        CloseAnimated();
    }

    private void Snooze_Click(object sender, RoutedEventArgs e)
    {
        SnoozeRequested?.Invoke();
        CloseAnimated();
    }

    public void CloseAnimated()
    {
        if (_closing)
        {
            return;
        }

        _closing = true;
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(180));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>Lukker uden animation (bruges når et nyt skift tager over).</summary>
    public void CloseImmediately()
    {
        if (_closing)
        {
            return;
        }

        _closing = true;
        Close();
    }
}
