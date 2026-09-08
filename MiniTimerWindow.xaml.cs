using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using PomodoroTimer.Services;
using Wpf.Ui.Controls;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace PomodoroTimer;

/// <summary>Small always-on-top overlay showing the ring and remaining time,
/// with hover controls (start/pause/skip).</summary>
public partial class MiniTimerWindow
{
    private readonly TimerService _timer;
    private static readonly Duration AnimTime = new(TimeSpan.FromMilliseconds(160));

    public event Action? OpenMainRequested;

    private string _corner;

    public MiniTimerWindow(TimerService timer, string corner)
    {
        InitializeComponent();
        _timer = timer;
        _corner = corner;
        _timer.Tick += UpdateDisplay;
        _timer.StateChanged += UpdateDisplay;
        _timer.SegmentCompleted += OnSegmentCompleted;
        Loaded += (_, _) =>
        {
            ApplyCorner(_corner);
            AnimateIn();
        };
        MainWindow.AttachPressFeedback(PlayPauseButton);
        MainWindow.AttachPressFeedback(MiniSkipButton);
        UpdateDisplay();
    }

    public void ApplyCorner(string corner)
    {
        _corner = corner;
        const int pad = 16;
        var area = SystemParameters.WorkArea;
        Left = corner is "TopLeft" or "BottomLeft" ? area.Left + pad : area.Right - Width - pad;
        Top = corner is "TopLeft" or "TopRight" ? area.Top + pad : area.Bottom - Height - pad;
    }

    // slides from the nearest screen edge (left corners from the left, right from the right)
    private double SlideOffset => _corner is "TopLeft" or "BottomLeft" ? -28 : 28;

    private readonly System.Windows.Media.TranslateTransform _slide = new();

    private void AnimateIn()
    {
        RootBorder.RenderTransform = _slide;
        Opacity = 0;
        BeginAnimation(OpacityProperty, Anim.Double(0, 1, 220, Anim.EaseOut));
        _slide.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty,
            Anim.Double(SlideOffset, 0, 220, Anim.EaseOut));
    }

    public void AnimateOut(Action done)
    {
        var fade = Anim.Double(null, 0, 180, Anim.EaseOut);
        fade.Completed += (_, _) => done();
        RootBorder.RenderTransform = _slide;
        _slide.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty,
            Anim.Double(0, SlideOffset, 180, Anim.EaseOut));
        BeginAnimation(OpacityProperty, fade);
    }

    private double _lastAngle = 359.99;

    private void UpdateDisplay()
    {
        var time = _timer.Remaining.ToString(@"mm\:ss");
        var segment = _timer.CurrentSegment switch
        {
            SegmentType.Focus => "Focus",
            SegmentType.ShortBreak => "Short break",
            _ => "Long break",
        };
        MiniTime.Text = time;
        MiniSegment.Text = _timer.IsRunning ? segment : $"{segment} (paused)";
        var angle = Math.Min((1 - _timer.Progress) * 360, 359.99);
        if (Math.Abs(angle - _lastAngle) > 20)
        {
            MiniArc.BeginAnimation(Wpf.Ui.Controls.Arc.EndAngleProperty, null);
            MiniArc.EndAngle = angle;
        }
        else if (angle != _lastAngle)
        {
            MiniArc.BeginAnimation(Wpf.Ui.Controls.Arc.EndAngleProperty, Anim.Double(null, angle, 260));
        }
        _lastAngle = angle;
        HoverTitle.Text = $"{segment} — {time}";
        PlayPauseButton.Icon = new SymbolIcon(_timer.IsRunning ? SymbolRegular.Pause24 : SymbolRegular.Play24);
    }

    private void PlayPause_Click(object sender, RoutedEventArgs e)
    {
        if (_timer.IsRunning) _timer.Pause();
        else _timer.Start();
    }

    private void Skip_Click(object sender, RoutedEventArgs e) => _timer.Skip();

    private void Window_MouseEnter(object sender, MouseEventArgs e) => AnimateHover(show: true);

    private void Window_MouseLeave(object sender, MouseEventArgs e) => AnimateHover(show: false);

    private void AnimateHover(bool show)
    {
        HoverPanel.IsHitTestVisible = show;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        HoverPanel.BeginAnimation(OpacityProperty,
            new DoubleAnimation(show ? 1 : 0, AnimTime) { EasingFunction = ease });
        HoverSlide.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,
            new DoubleAnimation(show ? 0 : 10, AnimTime) { EasingFunction = ease });
        ContentPanel.BeginAnimation(OpacityProperty,
            new DoubleAnimation(show ? 0.15 : 1, AnimTime) { EasingFunction = ease });
    }

    private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            OpenMainRequested?.Invoke();
            return;
        }
        try { DragMove(); } catch { /* drag can throw if button released mid-call */ }
    }

    // the ring morphs into a checkmark for a moment, then back
    private async void OnSegmentCompleted(SegmentType _)
    {
        Anim.Fade(MiniArc, 1, 0, 150);
        Anim.Fade(TickIcon, 0, 1, 180);
        Anim.PopIn(TickIcon);
        await Task.Delay(1600);
        Anim.Fade(TickIcon, 1, 0, 200);
        Anim.Fade(MiniArc, 0, 1, 250);
    }

    public void Detach()
    {
        _timer.Tick -= UpdateDisplay;
        _timer.StateChanged -= UpdateDisplay;
        _timer.SegmentCompleted -= OnSegmentCompleted;
    }
}
