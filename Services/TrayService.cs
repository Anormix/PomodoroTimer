using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PomodoroTimer.Services;

/// <summary>System tray icon with a dynamically drawn progress ring and quick-start menu.</summary>
public class TrayService : IDisposable
{
    private readonly NotifyIcon _icon = new() { Visible = true };
    private readonly TimerService _timer;
    private readonly System.Windows.Controls.ContextMenu _menu = new();
    private readonly System.Windows.Controls.MenuItem _pauseResumeItem;

    private const int IconSize = 32;

    private static Bitmap LoadStageBitmap(string name)
    {
        using var stream = System.Windows.Application
            .GetResourceStream(new Uri($"pack://application:,,,/Assets/{name}.ico"))!.Stream;
        using var icon = new Icon(stream, new Size(IconSize, IconSize));
        return icon.ToBitmap();
    }

    private readonly Bitmap _bmpFocus = LoadStageBitmap("app");
    private readonly Bitmap _bmpShort = LoadStageBitmap("app-short");
    private readonly Bitmap _bmpLong = LoadStageBitmap("app-long");
    private readonly Bitmap _bmpPaused = LoadStageBitmap("app-paused");
    private Icon? _currentIcon;

    public event Action? OpenRequested;
    public event Action? ExitRequested;

    public TrayService(TimerService timer)
    {
        _timer = timer;

        // WPF context menu → styled by WPF-UI (Fluent, follows the app theme),
        // unlike the classic WinForms ContextMenuStrip
        _menu.Items.Add(Item("Start Focus", Wpf.Ui.Controls.SymbolRegular.Play24,
            () => _timer.StartSegment(SegmentType.Focus)));
        _menu.Items.Add(Item("Start Short Break", Wpf.Ui.Controls.SymbolRegular.DrinkCoffee24,
            () => _timer.StartSegment(SegmentType.ShortBreak)));
        _menu.Items.Add(Item("Start Long Break", Wpf.Ui.Controls.SymbolRegular.Couch24,
            () => _timer.StartSegment(SegmentType.LongBreak)));
        _menu.Items.Add(new System.Windows.Controls.Separator());
        _pauseResumeItem = Item("Pause", Wpf.Ui.Controls.SymbolRegular.Pause24, TogglePause);
        _menu.Items.Add(_pauseResumeItem);
        _menu.Items.Add(new System.Windows.Controls.Separator());
        _menu.Items.Add(Item("Open", Wpf.Ui.Controls.SymbolRegular.WindowNew24, () => OpenRequested?.Invoke()));
        _menu.Items.Add(Item("Exit", Wpf.Ui.Controls.SymbolRegular.Power24, () => ExitRequested?.Invoke()));

        // without foregrounding, the popup never learns about clicks elsewhere and stays open
        _menu.Opened += (_, _) =>
        {
            if (System.Windows.PresentationSource.FromVisual(_menu) is System.Windows.Interop.HwndSource source)
                SetForegroundWindow(source.Handle);
        };
        _icon.MouseUp += (_, e) =>
        {
            if (e.Button != MouseButtons.Right) return;
            _menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            _menu.IsOpen = true;
        };
        _icon.DoubleClick += (_, _) => OpenRequested?.Invoke();

        _timer.StateChanged += Refresh;
        // tray icons are tiny — a redraw every 10s is plenty
        _timer.Tick += () =>
        {
            if ((DateTime.UtcNow - _lastRefresh).TotalSeconds >= 10) Refresh();
        };
        Refresh();
    }

    private static System.Windows.Controls.MenuItem Item(string text, Wpf.Ui.Controls.SymbolRegular symbol, Action onClick)
    {
        var item = new System.Windows.Controls.MenuItem
        {
            Header = text,
            Icon = new Wpf.Ui.Controls.SymbolIcon(symbol),
        };
        item.Click += (_, _) => onClick();
        return item;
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
        _pauseResumeItem.Header = _timer.IsRunning ? "Pause" : "Resume";
        _pauseResumeItem.Icon = new Wpf.Ui.Controls.SymbolIcon(
            _timer.IsRunning ? Wpf.Ui.Controls.SymbolRegular.Pause24 : Wpf.Ui.Controls.SymbolRegular.Play24);
        var segment = _timer.CurrentSegment switch
        {
            SegmentType.Focus => "Focus",
            SegmentType.ShortBreak => "Short break",
            _ => "Long break",
        };
        var state = _timer.IsRunning ? "" : " (paused)";
        _icon.Text = Truncate($"RipenTomato — {segment} {_timer.Remaining:mm\\:ss}{state}", 63);

        var paused = !_timer.IsRunning && _timer.Remaining < _timer.SegmentLength;
        var (baseBmp, arcColor) = _timer.CurrentSegment switch
        {
            SegmentType.ShortBreak => (_bmpShort, Color.FromArgb(0x4C, 0xAE, 0x60)),
            SegmentType.LongBreak => (_bmpLong, Color.FromArgb(0x3B, 0x82, 0xC4)),
            _ => (_bmpFocus, Color.FromArgb(0xE8, 0x50, 0x3C)),
        };
        if (paused) arcColor = Color.FromArgb(0x8A, 0x8A, 0x8A);
        SetIcon(ComposeIcon(baseBmp, _timer.Progress, arcColor, paused));
    }

    /// <summary>Stage tomato shrunk to the center with a progress arc around the rim;
    /// when paused, the tomato goes grayscale under a bold pause glyph.</summary>
    private static Icon ComposeIcon(Bitmap baseBmp, double progress, Color arcColor, bool paused)
    {
        using var bmp = new Bitmap(IconSize, IconSize);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

        var destination = new Rectangle(4, 4, IconSize - 8, IconSize - 8);
        if (paused)
        {
            // desaturate the tomato so the color itself signals "not running"
            using var attributes = new System.Drawing.Imaging.ImageAttributes();
            attributes.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix(new[]
            {
                new float[] { 0.3f, 0.3f, 0.3f, 0, 0 },
                new float[] { 0.59f, 0.59f, 0.59f, 0, 0 },
                new float[] { 0.11f, 0.11f, 0.11f, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 0, 0, 0, 0, 1 },
            }));
            g.DrawImage(baseBmp, destination, 0, 0, baseBmp.Width, baseBmp.Height,
                GraphicsUnit.Pixel, attributes);

            // big pause glyph on a dark disc — readable even at 16px
            using (var disc = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                g.FillEllipse(disc, 6, 6, IconSize - 12, IconSize - 12);
            using (var bar = new SolidBrush(Color.White))
            {
                g.FillRectangle(bar, 12, 10, 3.4f, 12);
                g.FillRectangle(bar, 17, 10, 3.4f, 12);
            }
        }
        else
        {
            g.DrawImage(baseBmp, destination);
        }

        using (var track = new Pen(Color.FromArgb(70, Color.Gray), 3))
            g.DrawEllipse(track, 1.5f, 1.5f, IconSize - 3, IconSize - 3);
        var sweep = (float)(progress * 360);
        if (sweep > 0.5f)
        {
            using var pen = new Pen(arcColor, 3)
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round,
            };
            g.DrawArc(pen, 1.5f, 1.5f, IconSize - 3, IconSize - 3, -90, sweep);
        }

        var handle = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(handle);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private void SetIcon(Icon icon)
    {
        var old = _currentIcon;
        _icon.Icon = icon;
        _currentIcon = icon;
        old?.Dispose();
    }

    public void Notify(string title, string message) =>
        _icon.ShowBalloonTip(5000, title, message, ToolTipIcon.Info);

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _currentIcon?.Dispose();
        _bmpFocus.Dispose();
        _bmpShort.Dispose();
        _bmpLong.Dispose();
        _bmpPaused.Dispose();
    }
}
