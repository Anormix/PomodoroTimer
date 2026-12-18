using System.ComponentModel;
using System.Windows;
using System.Windows.Shell;
using PomodoroTimer.Models;
using PomodoroTimer.Services;
using Wpf.Ui.Appearance;
using Application = System.Windows.Application;

namespace PomodoroTimer;

public partial class MainWindow
{
    public AppSettings Settings { get; }
    private readonly TimerService _timer;
    private readonly TrayService _tray;
    private bool _loadingSettings = true;
    private bool _exiting;

    public MainWindow()
    {
        InitializeComponent();
        ProgressArc.Stroke = _ringBrush;

        Settings = SettingsService.Load();
        ApplyTheme();
        _timer = new TimerService(Settings);
        _tray = new TrayService(_timer);

        _tray.OpenRequested += () => Dispatcher.Invoke(RestoreWindow);
        _tray.ExitRequested += () => Dispatcher.Invoke(ExitApp);
        _timer.Tick += UpdateDisplay;
        _timer.StateChanged += UpdateDisplay;
        _timer.SegmentCompleted += OnSegmentCompleted;

        foreach (var button in new[] { StartPauseButton, ResetButton, SkipButton })
            AttachPressFeedback(button);
        foreach (var pill in new[] { CornerTL, CornerTR, CornerBL, CornerBR })
            Anim.AttachHoverScale(pill);
        Anim.AttachHoverScale(CoffeeBanner, 1.02); // the art keeps its own yellow, so hover grows instead of tinting

        VolumeSlider.SizeChanged += (_, _) => UpdateVolumeFill();
        AppTitleBar.Loaded += (_, _) => StretchTitleBarButtons(AppTitleBar);

        Opacity = 0;
        Loaded += (_, _) =>
        {
            Anim.FadeSlideIn(this, RootSlide, 12, 220);
            // ring sweeps around to full as the window appears
            ProgressArc.BeginAnimation(Wpf.Ui.Controls.Arc.EndAngleProperty,
                Anim.Double(0, _lastAngle, 900, Anim.EaseOut, delayMs: 150));
        };

        LoadSettingsIntoUi();
        _loadingSettings = false;
        _savedSnapshot = Snapshot();
        _toastDelay.Tick += (_, _) => ShowSavedToast();
        _toastHide.Tick += (_, _) => HideSavedToast();
        UpdateDisplay();
        UpdateMiniTimer();
        UpdateGreeting();
        UpdateCornerPicker();

        _greetingTimer.Tick += (_, _) =>
        {
            _greetingTimer.Stop();
            UpdateGreeting();
            ArmGreetingTimer();
        };
        ArmGreetingTimer();
    }

    private void LoadSettingsIntoUi()
    {
        FocusBox.Value = Settings.FocusMinutes;
        ShortBox.Value = Settings.ShortBreakMinutes;
        LongBox.Value = Settings.LongBreakMinutes;
        CountBox.Value = Settings.PomodorosBeforeLongBreak;
        AutoStartCheck.IsChecked = Settings.AutoStartNextSegment;
        CloseToTrayCheck.IsChecked = Settings.CloseToTray;
        StartMinimizedCheck.IsChecked = Settings.StartMinimized;
        MiniTimerCheck.IsChecked = Settings.ShowMiniTimer;
        ThemeCombo.SelectedIndex = Settings.Theme switch { "Light" => 1, "Dark" => 2, _ => 0 };
        NameBox.Text = Settings.UserName;
        AlarmCombo.SelectedIndex = AlarmKeys.ToList().IndexOf(Settings.AlarmSound) is var i and >= 0 ? i : 1;
        VolumeSlider.Value = Settings.AlarmVolume;
        VolumeLabel.Text = $"{Settings.AlarmVolume}%";
        NotificationsCheck.IsChecked = Settings.NotificationsEnabled;
        UpdateAlarmUi();
    }

    private static readonly string[] AlarmKeys = { "None", "Alarm01", "Alarm02", "Alarm03", "Chimes", "Tada", "Custom" };

    private string _savedSnapshot = "";

    // short delay so typing a name or dragging the volume yields one toast, after the user pauses
    private readonly System.Windows.Threading.DispatcherTimer _toastDelay = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly System.Windows.Threading.DispatcherTimer _toastHide = new() { Interval = TimeSpan.FromMilliseconds(1800) };

    private string Snapshot() => System.Text.Json.JsonSerializer.Serialize(Settings);

    /// <summary>Persists settings and confirms it, but only when something actually changed.</summary>
    private void SaveSettings()
    {
        var snapshot = Snapshot();
        if (snapshot == _savedSnapshot) return;
        _savedSnapshot = snapshot;
        SettingsService.Save(Settings);
        _toastDelay.Stop();
        _toastDelay.Start();
    }

    private void ShowSavedToast()
    {
        _toastDelay.Stop();
        _toastHide.Stop();
        _toastHide.Start();

        // From = null picks up wherever a previous toast left off, so repeat changes don't flicker
        SavedToast.BeginAnimation(OpacityProperty, Anim.Double(null, 1, 200, Anim.EaseOut));
        if (SavedToast.Opacity == 0)
            SavedToastSlide.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,
                Anim.Double(24, 0, 350, Anim.Spring));

        // replay the confirmation: badge pops in, then the tick draws itself
        Anim.PopIn(SavedCheckBadge);
        SavedCheckPath.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty,
            new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames
            {
                KeyFrames =
                {
                    new System.Windows.Media.Animation.DiscreteDoubleKeyFrame(8, TimeSpan.Zero),
                    new System.Windows.Media.Animation.DiscreteDoubleKeyFrame(8, TimeSpan.FromMilliseconds(150)),
                    new System.Windows.Media.Animation.EasingDoubleKeyFrame(0, TimeSpan.FromMilliseconds(450), Anim.EaseOut),
                },
            });
    }

    private void HideSavedToast()
    {
        _toastHide.Stop();
        SavedToast.BeginAnimation(OpacityProperty, Anim.Double(null, 0, 250, Anim.EaseOut));
        SavedToastSlide.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,
            Anim.Double(null, 12, 250, Anim.EaseOut));
    }

    private void UpdateAlarmUi()
    {
        var isCustom = Settings.AlarmSound == "Custom";
        BrowseAlarmButton.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
        CustomAlarmLabel.Visibility = isCustom && Settings.CustomAlarmPath.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        CustomAlarmLabel.Text = Settings.CustomAlarmPath;
        TestAlarmButton.IsEnabled = Settings.AlarmSound != "None";
    }

    private void Volume_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        VolumeLabel.Text = $"{(int)VolumeSlider.Value}%";
        UpdateVolumeFill();
        if (_loadingSettings) return;
        Settings.AlarmVolume = (int)VolumeSlider.Value;
        SaveSettings();
    }

    // accent bar left of the thumb, aligned to the 4px track (thumb is 20px wide)
    private void UpdateVolumeFill()
    {
        var width = VolumeSlider.ActualWidth;
        if (width <= 0) return;
        VolumeFillBar.Width = VolumeSlider.Value / 100 * (width - 20) + 10;
    }

    private void TestAlarm_Click(object sender, RoutedEventArgs e) => SoundService.Play(Settings);

    private void BrowseAlarm_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose an alarm sound",
            Filter = "Audio files (*.wav;*.mp3;*.wma;*.m4a)|*.wav;*.mp3;*.wma;*.m4a|All files (*.*)|*.*",
        };
        if (dialog.ShowDialog(this) == true)
        {
            Settings.CustomAlarmPath = dialog.FileName;
            SaveSettings();
            UpdateAlarmUi();
            SoundService.Play(Settings); // instant preview of the chosen sound
        }
    }

    private static readonly string[] MorningLines =
    {
        "ready to conquer the morning?",
        "fresh start, fresh focus.",
        "let's make today count.",
        "the early tomato catches the worm.",
        "coffee in hand? Timer at the ready.",
        "today's to-do list doesn't stand a chance.",
        "rise, shine, and pomodoro.",
    };
    private static readonly string[] AfternoonLines =
    {
        "keep the momentum going.",
        "one pomodoro at a time.",
        "the afternoon is yours.",
        "the post-lunch slump fears the tomato.",
        "future you says thanks in advance.",
        "small sprints, big wins.",
        "distractions can wait their turn.",
    };
    private static readonly string[] EveningLines =
    {
        "let's finish strong.",
        "a focused evening ahead.",
        "wrap the day up right.",
        "one more tomato before bedtime?",
        "night owls get things done too.",
        "end the day with a win.",
        "quiet hours, deep focus.",
    };
    private readonly Random _greetingRandom = new();
    private readonly System.Windows.Threading.DispatcherTimer _greetingTimer = new();

    // fires once at the next 5:00 / 12:00 / 18:00 boundary, then re-arms — idle otherwise
    private void ArmGreetingTimer()
    {
        var now = DateTime.Now;
        var boundaries = new[] { 5, 12, 18 }
            .Select(h => now.Date.AddHours(h))
            .Select(t => t <= now ? t.AddDays(1) : t);
        var next = boundaries.Min();
        _greetingTimer.Interval = next - now + TimeSpan.FromSeconds(1);
        _greetingTimer.Start();
    }

    private void UpdateGreeting()
    {
        var name = Settings.UserName.Trim();
        if (name.Length == 0)
        {
            GreetingText.Text = "Welcome! What should we call you?";
            NamePanel.Visibility = Visibility.Visible;
            return;
        }
        NamePanel.Visibility = Visibility.Collapsed;
        var hour = DateTime.Now.Hour;
        var (timeOfDay, lines) = hour switch
        {
            >= 5 and < 12 => ("Good morning", MorningLines),
            >= 12 and < 18 => ("Good afternoon", AfternoonLines),
            _ => ("Good evening", EveningLines),
        };
        var greeting = $"{timeOfDay}, {name}! {Capitalize(lines[_greetingRandom.Next(lines.Length)])}";
        if (greeting != GreetingText.Text)
        {
            GreetingText.Text = greeting;
            Anim.FadeSlideIn(GreetingText, GreetingSlide, 6, 250);
        }
    }

    private static string Capitalize(string s) => char.ToUpper(s[0]) + s[1..];

    private void SaveName_Click(object sender, RoutedEventArgs e)
    {
        Settings.UserName = NameEntryBox.Text.Trim();
        SaveSettings();
        _loadingSettings = true;
        NameBox.Text = Settings.UserName;
        _loadingSettings = false;
        UpdateGreeting();
    }

    private void ApplyTheme()
    {
        switch (Settings.Theme)
        {
            case "Light":
                StopWatchingSystemTheme();
                ApplicationThemeManager.Apply(ApplicationTheme.Light, Wpf.Ui.Controls.WindowBackdropType.Mica);
                break;
            case "Dark":
                StopWatchingSystemTheme();
                ApplicationThemeManager.Apply(ApplicationTheme.Dark, Wpf.Ui.Controls.WindowBackdropType.Mica);
                break;
            default: // Auto — follow the OS, live
                ApplicationThemeManager.ApplySystemTheme();
                SystemThemeWatcher.Watch(this);
                break;
        }
    }

    // UnWatch throws if the window isn't loaded yet. At startup (saved Light/Dark theme)
    // nothing is watching yet, so there is nothing to undo.
    private void StopWatchingSystemTheme()
    {
        if (IsLoaded) SystemThemeWatcher.UnWatch(this);
    }

    private MiniTimerWindow? _miniTimer;

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        var parts = ((string)((FrameworkElement)sender).Tag).Split(',');
        FocusBox.Value = int.Parse(parts[0]);
        ShortBox.Value = int.Parse(parts[1]);
        LongBox.Value = int.Parse(parts[2]);
        // NumberBox ValueChanged fires Setting_Changed, which saves and updates the timer
    }

    private void Corner_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        Settings.MiniTimerCorner = (string)((FrameworkElement)sender).Tag;
        SaveSettings();
        UpdateCornerPicker();
        _miniTimer?.ApplyCorner(Settings.MiniTimerCorner);
    }

    private void UpdateCornerPicker()
    {
        var active = (System.Windows.Media.Brush)FindResource("AccentTextFillColorPrimaryBrush");
        var inactive = (System.Windows.Media.Brush)FindResource("ControlStrongStrokeColorDefaultBrush");
        foreach (var corner in new[] { CornerTL, CornerTR, CornerBL, CornerBR })
        {
            var isActive = (string)corner.Tag == Settings.MiniTimerCorner;
            corner.Background = isActive ? active : inactive;
            corner.BeginAnimation(OpacityProperty, Anim.Double(null, isActive ? 1 : 0.35, 200, Anim.EaseOut));
        }
    }

    private void UpdateMiniTimer()
    {
        CornerPickerPanel.IsEnabled = Settings.ShowMiniTimer;
        CornerPickerPanel.Opacity = Settings.ShowMiniTimer ? 1 : 0.4;
        if (Settings.ShowMiniTimer && _miniTimer is null)
        {
            _miniTimer = new MiniTimerWindow(_timer, Settings.MiniTimerCorner);
            _miniTimer.OpenMainRequested += RestoreWindow;
            _miniTimer.Show();
        }
        else if (!Settings.ShowMiniTimer && _miniTimer is not null)
        {
            var closing = _miniTimer;
            _miniTimer = null;
            closing.Detach();
            closing.AnimateOut(closing.Close);
        }
    }

    private void Setting_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingSettings) return;
        Settings.FocusMinutes = (int)(FocusBox.Value ?? 25);
        Settings.ShortBreakMinutes = (int)(ShortBox.Value ?? 5);
        Settings.LongBreakMinutes = (int)(LongBox.Value ?? 15);
        Settings.PomodorosBeforeLongBreak = (int)(CountBox.Value ?? 4);
        Settings.AutoStartNextSegment = AutoStartCheck.IsChecked == true;
        Settings.CloseToTray = CloseToTrayCheck.IsChecked == true;
        Settings.StartMinimized = StartMinimizedCheck.IsChecked == true;
        Settings.NotificationsEnabled = NotificationsCheck.IsChecked == true;
        Settings.ShowMiniTimer = MiniTimerCheck.IsChecked == true;
        if (Settings.UserName != NameBox.Text.Trim())
        {
            Settings.UserName = NameBox.Text.Trim();
            UpdateGreeting();
        }
        if (AlarmCombo.SelectedIndex >= 0 && AlarmKeys[AlarmCombo.SelectedIndex] != Settings.AlarmSound)
        {
            Settings.AlarmSound = AlarmKeys[AlarmCombo.SelectedIndex];
            UpdateAlarmUi();
            if (Settings.AlarmSound is not ("None" or "Custom"))
                SoundService.Play(Settings); // preview on selection
            else if (Settings.AlarmSound == "Custom" && Settings.CustomAlarmPath.Length == 0)
                BrowseAlarm_Click(this, e);
        }
        var newTheme = ThemeCombo.SelectedIndex switch { 1 => "Light", 2 => "Dark", _ => "Auto" };
        if (newTheme != Settings.Theme)
        {
            Settings.Theme = newTheme;
            ApplyTheme();
        }
        SaveSettings();
        _timer.UpdateSettings(Settings);
        UpdateMiniTimer();
    }

    private void Segment_Checked(object sender, RoutedEventArgs e)
    {
        if (_loadingSettings || _timer is null) return;
        var segment = ShortRadio.IsChecked == true ? SegmentType.ShortBreak
                    : LongRadio.IsChecked == true ? SegmentType.LongBreak
                    : SegmentType.Focus;
        if (segment != _timer.CurrentSegment)
        {
            _timer.Pause();
            _timer.StartSegment(segment);
            _timer.Pause();
            UpdateDisplay();
        }
    }

    private void StartPause_Click(object sender, RoutedEventArgs e)
    {
        if (_timer.IsRunning) _timer.Pause();
        else _timer.Start();
    }

    // WPF-UI gives minimize/close a fixed height, leaving dead space in the title bar;
    // stretch them (and the cup's containers) to fill it edge to edge
    private void StretchTitleBarButtons(DependencyObject parent)
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is Wpf.Ui.Controls.TitleBarButton || child == CoffeeButton)
            {
                var button = (FrameworkElement)child;
                button.Height = double.NaN;
                for (var e = button; e is not null && e != AppTitleBar;
                     e = System.Windows.Media.VisualTreeHelper.GetParent(e) as FrameworkElement)
                    e.VerticalAlignment = VerticalAlignment.Stretch;
            }
            else
                StretchTitleBarButtons(child);
        }
    }

    private void Donate_Click(object sender, RoutedEventArgs e) =>
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = "https://buymeacoffee.com/velizarstanev",
            UseShellExecute = true,
        });

    private void Reset_Click(object sender, RoutedEventArgs e) => _timer.Reset();

    private void Skip_Click(object sender, RoutedEventArgs e) => _timer.Skip();

    private void OnSegmentCompleted(SegmentType finished)
    {
        var (title, message) = finished == SegmentType.Focus
            ? ("Focus complete 🍅", "Time for a break!")
            : ("Break over", "Back to focus.");
        if (Settings.NotificationsEnabled)
            _tray.Notify(title, message);
        SoundService.Play(Settings);
        PulseRing();
    }

    private readonly System.Windows.Media.SolidColorBrush _ringBrush = new();
    private SegmentType? _lastSegment;
    private static readonly System.Windows.Media.Color BreakGreen = System.Windows.Media.Color.FromRgb(76, 174, 96);

    private System.Windows.Media.Color AccentColor() =>
        ((System.Windows.Media.SolidColorBrush)FindResource("AccentTextFillColorPrimaryBrush")).Color;

    private void AnimateSegmentChange()
    {
        var ease = new System.Windows.Media.Animation.CubicEase
        { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };

        // ring color glides between accent (focus) and green (breaks)
        var target = _timer.CurrentSegment == SegmentType.Focus ? AccentColor() : BreakGreen;
        _ringBrush.BeginAnimation(System.Windows.Media.SolidColorBrush.ColorProperty,
            new System.Windows.Media.Animation.ColorAnimation(target,
                new Duration(TimeSpan.FromMilliseconds(350))) { EasingFunction = ease });

        // time + label crossfade with a small upward slide
        TimeStack.BeginAnimation(OpacityProperty,
            new System.Windows.Media.Animation.DoubleAnimation(0, 1,
                new Duration(TimeSpan.FromMilliseconds(280))) { EasingFunction = ease });
        TimeSlide.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,
            new System.Windows.Media.Animation.DoubleAnimation(8, 0,
                new Duration(TimeSpan.FromMilliseconds(280))) { EasingFunction = ease });
    }

    /// <summary>Quick scale dip on press, springy return on release — Fluent-style tactile feedback.</summary>
    public static void AttachPressFeedback(FrameworkElement element)
    {
        var scale = new System.Windows.Media.ScaleTransform(1, 1);
        element.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        element.RenderTransform = scale;

        void Animate(double to, System.Windows.Media.Animation.IEasingFunction ease, int ms)
        {
            var anim = new System.Windows.Media.Animation.DoubleAnimation(to,
                new Duration(TimeSpan.FromMilliseconds(ms))) { EasingFunction = ease };
            scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, anim);
            scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, anim);
        }

        element.PreviewMouseLeftButtonDown += (_, _) =>
            Animate(0.9, new System.Windows.Media.Animation.CubicEase
            { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }, 90);
        element.PreviewMouseLeftButtonUp += (_, _) =>
            Animate(1, new System.Windows.Media.Animation.BackEase
            { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.5 }, 220);
        element.MouseLeave += (_, _) => Animate(1, new System.Windows.Media.Animation.CubicEase(), 120);
    }

    private void PulseRing()
    {
        var pulse = new System.Windows.Media.Animation.DoubleAnimation(1, 1.05,
            new Duration(TimeSpan.FromMilliseconds(160)))
        {
            AutoReverse = true,
            EasingFunction = new System.Windows.Media.Animation.SineEase(),
        };
        RingScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, pulse);
        RingScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, pulse);
    }

    private void UpdateDisplay()
    {
        if (_lastSegment != _timer.CurrentSegment)
        {
            var isFirst = _lastSegment is null;
            _lastSegment = _timer.CurrentSegment;
            if (isFirst)
                _ringBrush.Color = _timer.CurrentSegment == SegmentType.Focus ? AccentColor() : BreakGreen;
            else
                AnimateSegmentChange();
        }
        TimeText.Text = _timer.Remaining.ToString(@"mm\:ss");
        SegmentText.Text = _timer.CurrentSegment switch
        {
            SegmentType.Focus => "Focus",
            SegmentType.ShortBreak => "Short break",
            _ => "Long break",
        };
        // accent ring starts full and empties; a gray ring fills in behind it for elapsed time
        // a 0..360 arc collapses to nothing, so cap just short of a full turn
        AnimateArcs(Math.Min((1 - _timer.Progress) * 360, 359.99));

        var dots = Math.Max(1, Settings.PomodorosBeforeLongBreak);
        var filled = _timer.CompletedPomodoros % dots;
        // show the full set during the long break, but reset once the next focus round starts
        if (filled == 0 && _timer.CompletedPomodoros > 0 && _timer.CurrentSegment == SegmentType.LongBreak)
            filled = dots;
        RebuildDots(dots, filled);

        StartPauseButton.Icon = new Wpf.Ui.Controls.SymbolIcon(
            _timer.IsRunning ? Wpf.Ui.Controls.SymbolRegular.Pause24 : Wpf.Ui.Controls.SymbolRegular.Play24);
        StartPauseButton.ToolTip = _timer.IsRunning ? "Pause" : "Start";

        _loadingSettings = true;
        FocusRadio.IsChecked = _timer.CurrentSegment == SegmentType.Focus;
        ShortRadio.IsChecked = _timer.CurrentSegment == SegmentType.ShortBreak;
        LongRadio.IsChecked = _timer.CurrentSegment == SegmentType.LongBreak;
        _loadingSettings = false;

        TaskbarInfo.ProgressState = _timer.IsRunning ? TaskbarItemProgressState.Normal
                                  : _timer.Progress > 0 ? TaskbarItemProgressState.Paused
                                  : TaskbarItemProgressState.None;
        TaskbarInfo.ProgressValue = _timer.Progress;
        UpdateStageIcon();
    }

    private static System.Windows.Media.ImageSource LoadIcon(string name) =>
        System.Windows.Media.Imaging.BitmapFrame.Create(
            new Uri($"pack://application:,,,/Assets/{name}.ico"));

    private static readonly System.Windows.Media.ImageSource IconFocus = LoadIcon("app");
    private static readonly System.Windows.Media.ImageSource IconShort = LoadIcon("app-short");
    private static readonly System.Windows.Media.ImageSource IconLong = LoadIcon("app-long");
    private static readonly System.Windows.Media.ImageSource IconPaused = LoadIcon("app-paused");

    // taskbar / task view icon reflects the current stage
    private void UpdateStageIcon()
    {
        var paused = !_timer.IsRunning && _timer.Remaining < _timer.SegmentLength;
        Icon = paused ? IconPaused : _timer.CurrentSegment switch
        {
            SegmentType.ShortBreak => IconShort,
            SegmentType.LongBreak => IconLong,
            _ => IconFocus,
        };
    }

    private double _lastAngle = 359.99;

    // small per-tick steps get animated so the sweep looks continuous; big jumps
    // (reset, skip, segment change) snap instantly to avoid a full-circle unwind
    private void AnimateArcs(double angle)
    {
        if (Math.Abs(angle - _lastAngle) > 20)
        {
            ProgressArc.BeginAnimation(Wpf.Ui.Controls.Arc.EndAngleProperty, null);
            ElapsedArc.BeginAnimation(Wpf.Ui.Controls.Arc.StartAngleProperty, null);
            ProgressArc.EndAngle = angle;
            ElapsedArc.StartAngle = angle;
        }
        else if (angle != _lastAngle)
        {
            ProgressArc.BeginAnimation(Wpf.Ui.Controls.Arc.EndAngleProperty, Anim.Double(null, angle, 260));
            ElapsedArc.BeginAnimation(Wpf.Ui.Controls.Arc.StartAngleProperty, Anim.Double(null, angle, 260));
        }
        _lastAngle = angle;
    }

    private int _lastDotCount = -1, _lastFilled = -1;

    private void RebuildDots(int count, int filled)
    {
        if (count == _lastDotCount && filled == _lastFilled) return;
        var animateNewest = filled > _lastFilled && _lastFilled >= 0 && count == _lastDotCount;
        // cycle reset: the full set just emptied — cascade the dots back in
        var cascade = filled == 0 && _lastFilled == _lastDotCount && _lastDotCount > 0;
        _lastDotCount = count;
        _lastFilled = filled;

        var accent = (System.Windows.Media.Brush)FindResource("AccentTextFillColorPrimaryBrush");
        var track = (System.Windows.Media.Brush)FindResource("ControlStrongStrokeColorDefaultBrush");

        DotsPanel.Children.Clear();
        for (var i = 0; i < count; i++)
        {
            var isFilled = i < filled;
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 12,
                Height = 12,
                Margin = new Thickness(5, 0, 5, 0),
                Fill = isFilled ? accent : System.Windows.Media.Brushes.Transparent,
                Stroke = isFilled ? accent : track,
                StrokeThickness = 2,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
            };
            // pop-in for the dot that just filled, or a staggered cascade on cycle reset
            if (animateNewest && i == filled - 1)
                Anim.PopIn(dot);
            else if (cascade)
                Anim.PopIn(dot, delayMs: i * 60);
            DotsPanel.Children.Add(dot);
        }
    }

    private void RestoreWindow()
    {
        var wasHidden = !IsVisible;
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        if (wasHidden)
            Anim.FadeSlideIn(this, RootSlide, 12, 220);
    }

    private void ExitApp()
    {
        _exiting = true;
        _tray.Dispose();
        Application.Current.Shutdown();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // FluentWindow's WindowChrome keeps a resize border even with ResizeMode=CanMinimize
        if (System.Windows.Shell.WindowChrome.GetWindowChrome(this) is { } chrome)
            chrome.ResizeBorderThickness = new Thickness(0);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_exiting && Settings.CloseToTray)
        {
            e.Cancel = true;
            Hide();
            if (Settings.NotificationsEnabled)
                _tray.Notify("Still running", "RipenTomato keeps ticking in the tray. Right-click the icon to exit.");
        }
        else if (!_exiting)
        {
            ExitApp();
        }
        base.OnClosing(e);
    }
}
