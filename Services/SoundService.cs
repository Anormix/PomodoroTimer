using System.IO;
using PomodoroTimer.Models;

namespace PomodoroTimer.Services;

/// <summary>Plays the segment-end alarm. Uses Windows' built-in sounds from
/// C:\Windows\Media, or a user-chosen audio file.</summary>
public static class SoundService
{
    // one player so a new alarm cuts off the previous one instead of stacking
    private static readonly System.Windows.Media.MediaPlayer Player = new();

    private static string? ResolvePath(AppSettings settings)
    {
        if (settings.AlarmSound == "None") return null;
        if (settings.AlarmSound == "Custom")
            return File.Exists(settings.CustomAlarmPath) ? settings.CustomAlarmPath : null;

        var file = settings.AlarmSound switch
        {
            "Alarm01" => "Alarm01.wav",
            "Alarm02" => "Alarm02.wav",
            "Alarm03" => "Alarm03.wav",
            "Chimes" => "chimes.wav",
            "Tada" => "tada.wav",
            _ => null,
        };
        if (file is null) return null;
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", file);
        return File.Exists(path) ? path : null;
    }

    public static void Play(AppSettings settings)
    {
        try
        {
            var path = ResolvePath(settings);
            if (path is null)
            {
                if (settings.AlarmSound != "None")
                    System.Media.SystemSounds.Exclamation.Play(); // fallback if the file is missing
                return;
            }
            Player.Stop();
            Player.Volume = Math.Clamp(settings.AlarmVolume, 0, 100) / 100.0;
            Player.Open(new Uri(path));
            Player.Play();
        }
        catch
        {
            // a broken audio file should never take the timer down
        }
    }
}
