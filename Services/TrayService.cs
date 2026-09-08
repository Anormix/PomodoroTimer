using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PomodoroTimer.Services;

/// <summary>System tray icon with a dynamically drawn progress ring and quick-start menu.</summary>
public class TrayService : IDisposable
{
    private readonly NotifyIcon _icon = new() { Visible = true };
    private readonly TimerService _timer;
    private readonly ToolStripMenuItem _pauseResumeItem;

    private static Icon LoadStageIcon(string name)
    {
        using var stream = System.Windows.Application
            .GetResourceStream(new Uri($"pack://application:,,,/Assets/{name}.ico"))!.Stream;
        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    private readonly Icon _iconFocus = LoadStageIcon("app");
    private readonly Icon _iconShort = LoadStageIcon("app-short");
    private readonly Icon _iconLong = LoadStageIcon("app-long");
    private readonly Icon _iconPaused = LoadStageIcon("app-paused");

    public event Action? OpenRequested;
    public event Action? ExitRequested;

    public TrayService(TimerService timer)
    {
        _timer = timer;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Start Focus", null, (_, _) => _timer.StartSegment(SegmentType.Focus));
        menu.Items.Add("Start Short Break", null, (_, _) => _timer.StartSegment(SegmentType.ShortBreak));
        menu.Items.Add("Start Long Break", null, (_, _) => _timer.StartSegment(SegmentType.LongBreak));
        menu.Items.Add(new ToolStripSeparator());
        _pauseResumeItem = new ToolStripMenuItem("Pause", null, (_, _) => TogglePause());
        menu.Items.Add(_pauseResumeItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Open", null, (_, _) => OpenRequested?.Invoke());
        menu.Items.Add("Exit", null, (_, _) => ExitRequested?.Invoke());
        _icon.ContextMenuStrip = menu;
        _icon.DoubleClick += (_, _) => OpenRequested?.Invoke();

        _timer.StateChanged += Refresh;
        // tray icons are tiny — a redraw every 10s is plenty
        _timer.Tick += () =>
        {
            if ((DateTime.UtcNow - _lastRefresh).TotalSeconds >= 10) Refresh();
        };
        Refresh();
    }

    private void TogglePause()
    {
        if (_timer.IsRunning) _timer.Pause();
        else _timer.Start();
    }

    /// <summary>Update tooltip, menu state and redraw the progress icon.</summary>
    private DateTime _lastRefresh = DateTime.MinValue;

    public void Refresh()
    {
        _lastRefresh = DateTime.UtcNow;
        _pauseResumeItem.Text = _timer.IsRunning ? "Pause" : "Resume";
        var segment = _timer.CurrentSegment switch
        {
            SegmentType.Focus => "Focus",
            SegmentType.ShortBreak => "Short break",
            _ => "Long break",
        };
        var state = _timer.IsRunning ? "" : " (paused)";
        _icon.Text = Truncate($"Pomodoro — {segment} {_timer.Remaining:mm\\:ss}{state}", 63);

        var paused = !_timer.IsRunning && _timer.Remaining < _timer.SegmentLength;
        _icon.Icon = paused ? _iconPaused : _timer.CurrentSegment switch
        {
            SegmentType.ShortBreak => _iconShort,
            SegmentType.LongBreak => _iconLong,
            _ => _iconFocus,
        };
    }

    public void Notify(string title, string message) =>
        _icon.ShowBalloonTip(5000, title, message, ToolTipIcon.Info);

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _iconFocus.Dispose();
        _iconShort.Dispose();
        _iconLong.Dispose();
        _iconPaused.Dispose();
    }
}
