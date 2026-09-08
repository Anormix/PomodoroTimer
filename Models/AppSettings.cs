namespace PomodoroTimer.Models;

public class AppSettings
{
    public int FocusMinutes { get; set; } = 25;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int PomodorosBeforeLongBreak { get; set; } = 4;
    public bool AutoStartNextSegment { get; set; } = false;
    public bool CloseToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public bool ShowMiniTimer { get; set; } = false;
    /// <summary>"Auto", "Light" or "Dark".</summary>
    public string Theme { get; set; } = "Auto";
    public string UserName { get; set; } = "";
    /// <summary>"TopLeft", "TopRight", "BottomLeft" or "BottomRight".</summary>
    public string MiniTimerCorner { get; set; } = "BottomRight";
    /// <summary>"None", "Alarm01".."Alarm03", "Chimes", "Tada" or "Custom".</summary>
    public string AlarmSound { get; set; } = "Alarm01";
    public string CustomAlarmPath { get; set; } = "";
    /// <summary>0..100</summary>
    public int AlarmVolume { get; set; } = 80;
    public bool NotificationsEnabled { get; set; } = true;
}
