using System.Windows.Threading;
using PomodoroTimer.Models;

namespace PomodoroTimer.Services;

public enum SegmentType { Focus, ShortBreak, LongBreak }

public class TimerService
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private DateTime _segmentEndUtc;
    private TimeSpan _remainingWhenPaused;
    private AppSettings _settings;

    public SegmentType CurrentSegment { get; private set; } = SegmentType.Focus;
    public bool IsRunning { get; private set; }
    public int CompletedPomodoros { get; private set; }
    public TimeSpan Remaining { get; private set; }
    public TimeSpan SegmentLength { get; private set; }

    /// <summary>0..1 fraction of the segment elapsed.</summary>
    public double Progress => SegmentLength.TotalSeconds <= 0
        ? 0
        : 1 - Remaining.TotalSeconds / SegmentLength.TotalSeconds;

    public event Action? Tick;
    public event Action<SegmentType>? SegmentCompleted;
    public event Action? StateChanged;

    public TimerService(AppSettings settings)
    {
        _settings = settings;
        _timer.Tick += OnTick;
        ResetSegment(SegmentType.Focus);
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        if (!IsRunning)
            ResetSegment(CurrentSegment);
    }

    private TimeSpan LengthOf(SegmentType s) => TimeSpan.FromMinutes(s switch
    {
        SegmentType.Focus => _settings.FocusMinutes,
        SegmentType.ShortBreak => _settings.ShortBreakMinutes,
        _ => _settings.LongBreakMinutes,
    });

    public void Start()
    {
        if (IsRunning) return;
        _segmentEndUtc = DateTime.UtcNow + Remaining;
        IsRunning = true;
        _timer.Start();
        StateChanged?.Invoke();
    }

    public void Pause()
    {
        if (!IsRunning) return;
        _remainingWhenPaused = Remaining;
        IsRunning = false;
        _timer.Stop();
        StateChanged?.Invoke();
    }

    public void Reset() => ResetSegment(CurrentSegment);

    public void StartSegment(SegmentType segment)
    {
        ResetSegment(segment);
        Start();
    }

    // Skipping a segment still advances the pomodoro cycle, so long breaks
    // arrive on schedule even when segments are skipped.
    public void Skip() => AdvanceSegment(countCompleted: true);

    private void ResetSegment(SegmentType segment)
    {
        _timer.Stop();
        IsRunning = false;
        CurrentSegment = segment;
        SegmentLength = LengthOf(segment);
        Remaining = SegmentLength;
        _remainingWhenPaused = Remaining;
        StateChanged?.Invoke();
        Tick?.Invoke();
    }

    private void AdvanceSegment(bool countCompleted)
    {
        SegmentType next;
        if (CurrentSegment == SegmentType.Focus)
        {
            if (countCompleted) CompletedPomodoros++;
            next = CompletedPomodoros > 0 && CompletedPomodoros % _settings.PomodorosBeforeLongBreak == 0
                ? SegmentType.LongBreak
                : SegmentType.ShortBreak;
        }
        else
        {
            next = SegmentType.Focus;
        }
        ResetSegment(next);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        Remaining = _segmentEndUtc - DateTime.UtcNow;
        if (Remaining <= TimeSpan.Zero)
        {
            Remaining = TimeSpan.Zero;
            var finished = CurrentSegment;
            AdvanceSegment(countCompleted: true);
            SegmentCompleted?.Invoke(finished);
            if (_settings.AutoStartNextSegment) Start();
            return;
        }
        Tick?.Invoke();
    }
}
