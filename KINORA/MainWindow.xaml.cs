using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using KINORA.Models;
using KINORA.Services;

namespace KINORA;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ObservableCollection<ActivityVm> _activities = new();
    private readonly SessionEngine _engine;

    // Ikke frosset, så farven kan animeres ved skift mellem aktiviteter.
    private readonly SolidColorBrush _accent = new(Colors.White);
    private readonly List<(Border Track, Border Fill, ScaleTransform Scale)> _segments = new();

    private ReminderWindow? _reminder;
    private string _lastTimeText = "";
    private bool _accentInitialized;
    private Color _currentAccentColor;

    public MainWindow()
    {
        InitializeComponent();
        FitToScreen();

        _settings = AppSettings.Load();
        BuildActivities();
        CardsList.ItemsSource = _activities;

        _engine = new SessionEngine(_activities, _settings);
        _engine.Ticked += OnTicked;
        _engine.StateChanged += OnStateChanged;
        _engine.PhaseChanged += OnPhaseChanged;
        _engine.WarningReached += OnWarning;

        // Fælles accent-brush til ring, knap, logo og baggrundsglød.
        Ring.Stroke = _accent;
        StartButton.Background = _accent;
        LogoDot.Background = _accent;
        BlobAccent.Fill = _accent;

        ChkPopups.IsChecked = _settings.ShowPopups;
        ChkSound.IsChecked = _settings.PlaySound;
        ChkAuto.IsChecked = _settings.AutoContinue;
        UpdateWarnText();

        BuildTimeline();
        ApplyPhase();
        OnStateChanged();
        OnTicked();
    }

    // ------------------------------------------------------------------ Opsætning

    private void FitToScreen()
    {
        // Designstørrelse: 1100 x (52 + 728). Skalér ned hvis skærmen er mindre.
        var wa = SystemParameters.WorkArea;
        var scale = Math.Min(1.0, Math.Min((wa.Width - 20) / 1100.0, (wa.Height - 20) / 780.0));
        Width = 1100 * scale;
        Height = 52 + 728 * scale;
    }

    private void BuildActivities()
    {
        var sit = new ActivityVm(ActivityKind.Sit, "🪑", 60, 5, Color.FromRgb(0x7C, 0x8B, 0xFF), _settings.SitMinutes);
        var stand = new ActivityVm(ActivityKind.Stand, "🧍", 15, 5, Color.FromRgb(0x2E, 0xE6, 0xA6), _settings.StandMinutes);
        var move = new ActivityVm(ActivityKind.Move, "🚶", 2, 1, Color.FromRgb(0xFF, 0xB4, 0x54), _settings.MoveMinutes);

        foreach (var a in new[] { sit, stand, move })
        {
            a.MinutesChanged += OnMinutesChanged;
            _activities.Add(a);
        }
    }

    private void BuildTimeline()
    {
        TimelineGrid.Children.Clear();
        TimelineGrid.ColumnDefinitions.Clear();
        _segments.Clear();

        for (var i = 0; i < _activities.Count; i++)
        {
            var a = _activities[i];
            TimelineGrid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(a.Minutes, GridUnitType.Star),
                MinWidth = 12
            });

            var scale = new ScaleTransform(0, 1);
            var fill = new Border
            {
                Background = a.AccentBrush,
                CornerRadius = new CornerRadius(7),
                RenderTransformOrigin = new Point(0, 0.5),
                RenderTransform = scale
            };
            var track = new Border
            {
                Background = a.SoftBrush,
                CornerRadius = new CornerRadius(7),
                Margin = new Thickness(0, 0, i < _activities.Count - 1 ? 4 : 0, 0),
                ClipToBounds = true,
                Child = fill,
                ToolTip = Loc.Format("Tl.Tooltip", a.Name, a.Minutes)
            };

            Grid.SetColumn(track, i);
            TimelineGrid.Children.Add(track);
            _segments.Add((track, fill, scale));
        }

        CycleTotalText.Text = Loc.Format("Cycle.Total", _activities.Sum(a => a.Minutes));
        UpdateSegments();
    }

    // ------------------------------------------------------------------ Engine-events

    private void OnTicked()
    {
        Ring.Progress = _engine.RemainingFraction;

        var text = Fmt.Time(_engine.Remaining);
        if (text != _lastTimeText)
        {
            _lastTimeText = text;
            TimeText.Text = text;
            UpdateStats();
        }

        Title = _engine.State == EngineState.Idle
            ? Loc.Get("Title")
            : $"{text} · {_engine.Current.Name}";

        Taskbar.ProgressValue = _engine.ElapsedFraction;
        UpdateSegments();
    }

    private void OnStateChanged()
    {
        switch (_engine.State)
        {
            case EngineState.Running:
                StartButton.Content = Loc.Get("Btn.Pause");
                StateText.Text = Loc.Get("State.Running");
                Taskbar.ProgressState = TaskbarItemProgressState.Normal;
                break;
            case EngineState.Paused:
                StartButton.Content = Loc.Get("Btn.Resume");
                StateText.Text = Loc.Get("State.Paused");
                Taskbar.ProgressState = TaskbarItemProgressState.Paused;
                break;
            default:
                StartButton.Content = Loc.Get("Btn.Start");
                StateText.Text = Loc.Get("State.Ready");
                Taskbar.ProgressState = TaskbarItemProgressState.None;
                break;
        }
    }

    private void OnPhaseChanged(PhaseChangedEventArgs e)
    {
        CloseReminder();
        ApplyPhase();
        OnTicked();

        // Manuelt skift (Spring over / Nulstil / Udsæt) giver ingen popup.
        if (e.Manual || e.Snoozed)
        {
            return;
        }

        if (_settings.PlaySound)
        {
            SystemSounds.Exclamation.Play();
        }

        if (_settings.ShowPopups)
        {
            ShowReminder(ReminderKind.Transition, _engine.Current, needsStart: _engine.State != EngineState.Running);
        }
    }

    private void OnWarning(int nextIndex, TimeSpan remaining)
    {
        if (_settings.PlaySound)
        {
            SystemSounds.Asterisk.Play();
        }

        if (_settings.ShowPopups)
        {
            ShowReminder(ReminderKind.Warning, _activities[nextIndex], needsStart: false);
        }
    }

    private void OnMinutesChanged(ActivityVm vm)
    {
        switch (vm.Kind)
        {
            case ActivityKind.Sit:
                _settings.SitMinutes = vm.Minutes;
                break;
            case ActivityKind.Stand:
                _settings.StandMinutes = vm.Minutes;
                break;
            case ActivityKind.Move:
                _settings.MoveMinutes = vm.Minutes;
                break;
        }

        _settings.Save();
        BuildTimeline();
        _engine.RefreshIdle();
        ApplyPhase();
    }

    // ------------------------------------------------------------------ Visning

    private void ApplyPhase()
    {
        var cur = _engine.Current;
        var next = _activities[_engine.NextIndex];

        for (var i = 0; i < _activities.Count; i++)
        {
            _activities[i].IsActive = i == _engine.CurrentIndex;
            _activities[i].BadgeText = i == _engine.CurrentIndex
                ? Loc.Get("Badge.Now")
                : i == _engine.NextIndex ? Loc.Get("Badge.Next") : "";
        }

        ActivityText.Text = cur.Name;
        DescText.Text = cur.Tip;
        EmojiText.Text = cur.Emoji;
        RecoText.Text = cur.RecommendationText;
        NextEmoji.Text = next.Emoji;
        NextText.Text = Loc.Format("Next.Text", next.Name, next.Minutes);

        AnimateAccent(cur.AccentColor);
        UpdateSegments();
        UpdateStats();
    }

    private void AnimateAccent(Color color)
    {
        if (!_accentInitialized)
        {
            _accentInitialized = true;
            _currentAccentColor = color;
            _accent.Color = color;
            RingGlow.Color = color;
            return;
        }

        if (color == _currentAccentColor)
        {
            return;
        }

        _currentAccentColor = color;
        var duration = TimeSpan.FromMilliseconds(450);

        var brushAnim = new ColorAnimation(color, duration)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        brushAnim.Completed += (_, _) => Ring.InvalidateVisual();
        _accent.BeginAnimation(SolidColorBrush.ColorProperty, brushAnim);

        RingGlow.BeginAnimation(
            System.Windows.Media.Effects.DropShadowEffect.ColorProperty,
            new ColorAnimation(color, duration));
    }

    private void UpdateSegments()
    {
        if (_segments.Count != _activities.Count)
        {
            return;
        }

        for (var i = 0; i < _segments.Count; i++)
        {
            double value;
            if (_engine.State == EngineState.Idle && _engine.ElapsedFraction <= 0)
            {
                value = 0;
            }
            else if (i < _engine.CurrentIndex)
            {
                value = 1;
            }
            else if (i == _engine.CurrentIndex)
            {
                value = _engine.ElapsedFraction;
            }
            else
            {
                value = 0;
            }

            _segments[i].Scale.ScaleX = value;
        }
    }

    private void UpdateStats()
    {
        var s = _settings.Stats;
        SitTodayText.Text = Fmt.Duration(s.SitSeconds);
        StandTodayText.Text = Fmt.Duration(s.StandSeconds);
        MoveTodayText.Text = Fmt.Duration(s.MoveSeconds);
        CyclesText.Text = s.Cycles.ToString();
    }

    private void UpdateWarnText()
        => WarnText.Text = _settings.WarnMinutes == 0
            ? Loc.Get("Opt.Off")
            : Loc.Format("Opt.WarnValue", _settings.WarnMinutes);

    // ------------------------------------------------------------------ Popups

    private void ShowReminder(ReminderKind kind, ActivityVm activity, bool needsStart)
    {
        CloseReminder();

        var win = new ReminderWindow(kind, activity, _engine, needsStart);
        win.SnoozeRequested += () => _engine.Snooze(ReminderWindow.SnoozeMinutes);
        win.StartRequested += () => _engine.Start();
        win.Closed += (_, _) =>
        {
            if (ReferenceEquals(_reminder, win))
            {
                _reminder = null;
            }
        };

        _reminder = win;
        win.Show();
    }

    private void CloseReminder()
    {
        var r = _reminder;
        _reminder = null;
        r?.CloseImmediately();
    }

    // ------------------------------------------------------------------ Knapper

    private void Start_Click(object sender, RoutedEventArgs e) => _engine.Toggle();

    private void Skip_Click(object sender, RoutedEventArgs e) => _engine.Skip();

    private void Reset_Click(object sender, RoutedEventArgs e) => _engine.Reset();

    private void RestoreDefaults_Click(object sender, RoutedEventArgs e)
    {
        foreach (var a in _activities)
        {
            a.Minutes = a.RecommendedMinutes;
        }
    }

    private void StepDown_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ActivityVm vm })
        {
            vm.Minutes -= vm.Step;
        }
    }

    private void StepUp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ActivityVm vm })
        {
            vm.Minutes += vm.Step;
        }
    }

    private void WarnDown_Click(object sender, RoutedEventArgs e)
    {
        _settings.WarnMinutes = Math.Max(0, _settings.WarnMinutes - 1);
        UpdateWarnText();
        _settings.Save();
    }

    private void WarnUp_Click(object sender, RoutedEventArgs e)
    {
        _settings.WarnMinutes = Math.Min(10, _settings.WarnMinutes + 1);
        UpdateWarnText();
        _settings.Save();
    }

    private void Option_Click(object sender, RoutedEventArgs e)
    {
        _settings.ShowPopups = ChkPopups.IsChecked == true;
        _settings.PlaySound = ChkSound.IsChecked == true;
        _settings.AutoContinue = ChkAuto.IsChecked == true;
        _settings.Save();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        _engine.Stop();
        CloseReminder();
        base.OnClosing(e);
    }
}
