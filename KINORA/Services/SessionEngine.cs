using System.Windows.Threading;
using KINORA.Models;

namespace KINORA.Services;

public enum EngineState
{
    Idle,
    Running,
    Paused
}

public sealed record PhaseChangedEventArgs(int PreviousIndex, int NewIndex, bool Manual, bool Snoozed);

/// <summary>
/// Kører rytmen: Sidde ned → Stå op → Gå/bevæg dig → (forfra).
/// Al tidsberegning sker her, UI'et lytter bare på events.
/// </summary>
public sealed class SessionEngine
{
    private readonly IReadOnlyList<ActivityVm> _activities;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _timer;

    private DateTime _lastTick;
    private TimeSpan _remaining;
    private TimeSpan _total;
    private bool _warned;
    private bool _lastWrapped;

    public SessionEngine(IReadOnlyList<ActivityVm> activities, AppSettings settings)
    {
        _activities = activities;
        _settings = settings;

        _timer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };
        _timer.Tick += OnTick;

        LoadPhase();
    }

    public event Action? Ticked;
    public event Action? StateChanged;
    public event Action<PhaseChangedEventArgs>? PhaseChanged;

    /// <summary>(index på kommende aktivitet, tid tilbage)</summary>
    public event Action<int, TimeSpan>? WarningReached;

    public EngineState State { get; private set; } = EngineState.Idle;
    public int CurrentIndex { get; private set; }
    public int NextIndex => (CurrentIndex + 1) % _activities.Count;
    public ActivityVm Current => _activities[CurrentIndex];
    public TimeSpan Remaining => _remaining;
    public TimeSpan Total => _total;

    public double ElapsedFraction => _total.TotalSeconds <= 0
        ? 0
        : Math.Clamp(1 - _remaining.TotalSeconds / _total.TotalSeconds, 0, 1);

    public double RemainingFraction => 1 - ElapsedFraction;

    public void Start()
    {
        if (State == EngineState.Running)
        {
            return;
        }

        _lastTick = DateTime.UtcNow;
        State = EngineState.Running;
        _timer.Start();
        StateChanged?.Invoke();
    }

    public void Pause()
    {
        if (State != EngineState.Running)
        {
            return;
        }

        _timer.Stop();
        State = EngineState.Paused;
        StateChanged?.Invoke();
        _settings.Save();
    }

    public void Toggle()
    {
        if (State == EngineState.Running)
        {
            Pause();
        }
        else
        {
            Start();
        }
    }

    public void Stop()
    {
        _timer.Stop();
        _settings.Save();
    }

    /// <summary>Spring til næste aktivitet (manuelt).</summary>
    public void Skip() => Advance(manual: true);

    /// <summary>Tilbage til start (Sidde ned).</summary>
    public void Reset()
    {
        var prev = CurrentIndex;
        _timer.Stop();
        State = EngineState.Idle;
        CurrentIndex = 0;
        _lastWrapped = false;
        LoadPhase();
        StateChanged?.Invoke();
        PhaseChanged?.Invoke(new PhaseChangedEventArgs(prev, CurrentIndex, true, false));
        Ticked?.Invoke();
    }

    /// <summary>Hvis ingen kører, så opdatér visningen når varigheder ændres.</summary>
    public void RefreshIdle()
    {
        if (State == EngineState.Idle)
        {
            LoadPhase();
            Ticked?.Invoke();
        }
    }

    /// <summary>Gå tilbage til forrige aktivitet i et antal minutter ("Udsæt").</summary>
    public void Snooze(int minutes)
    {
        var prev = CurrentIndex;
        CurrentIndex = (CurrentIndex - 1 + _activities.Count) % _activities.Count;

        if (_lastWrapped)
        {
            _settings.Stats.Cycles = Math.Max(0, _settings.Stats.Cycles - 1);
            _lastWrapped = false;
        }

        _total = TimeSpan.FromMinutes(minutes);
        _remaining = _total;
        _warned = true;

        if (State != EngineState.Running)
        {
            Start();
        }

        PhaseChanged?.Invoke(new PhaseChangedEventArgs(prev, CurrentIndex, true, true));
        Ticked?.Invoke();
    }

    private void LoadPhase()
    {
        _total = TimeSpan.FromMinutes(_activities[CurrentIndex].Minutes);
        _remaining = _total;
        _warned = false;
    }

    private void EnsureToday()
    {
        if (_settings.Stats.Date != DailyStats.Today())
        {
            _settings.Stats = new DailyStats();
        }
    }

    private void AddSeconds(double seconds)
    {
        EnsureToday();
        switch (Current.Kind)
        {
            case ActivityKind.Sit:
                _settings.Stats.SitSeconds += seconds;
                break;
            case ActivityKind.Stand:
                _settings.Stats.StandSeconds += seconds;
                break;
            case ActivityKind.Move:
                _settings.Stats.MoveSeconds += seconds;
                break;
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        var delta = now - _lastTick;
        _lastTick = now;

        // Hvis pc'en har sovet, så tæl ikke hele pausen med.
        if (delta > TimeSpan.FromSeconds(2))
        {
            delta = TimeSpan.FromSeconds(2);
        }

        _remaining -= delta;
        AddSeconds(delta.TotalSeconds);

        if (_remaining <= TimeSpan.Zero)
        {
            Advance(manual: false);
            return;
        }

        var lead = _settings.WarnMinutes * 60;
        if (lead > 0 && !_warned && _remaining.TotalSeconds <= lead && _total.TotalSeconds > lead * 2)
        {
            _warned = true;
            WarningReached?.Invoke(NextIndex, _remaining);
        }

        Ticked?.Invoke();
    }

    private void Advance(bool manual)
    {
        var prev = CurrentIndex;
        CurrentIndex = (CurrentIndex + 1) % _activities.Count;

        _lastWrapped = false;
        if (CurrentIndex == 0 && !manual)
        {
            EnsureToday();
            _settings.Stats.Cycles++;
            _lastWrapped = true;
        }

        LoadPhase();

        if (!manual && !_settings.AutoContinue && State == EngineState.Running)
        {
            _timer.Stop();
            State = EngineState.Paused;
            StateChanged?.Invoke();
        }

        PhaseChanged?.Invoke(new PhaseChangedEventArgs(prev, CurrentIndex, manual, false));
        Ticked?.Invoke();
        _settings.Save();
    }
}
