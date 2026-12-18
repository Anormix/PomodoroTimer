# Pomodoro

A simple, beautiful focus timer for Windows.

<p align="center">
  <img src="docs/assets/timer-focus.png" alt="Focus timer" width="260">
  <img src="docs/assets/timer-break.png" alt="Short break" width="260">
  <img src="docs/assets/settings.png" alt="Settings" width="260">
</p>

**Website:** https://anormix.github.io/PomodoroTimer/ &nbsp;·&nbsp; **Download:** [latest release](https://github.com/Anormix/PomodoroTimer/releases/latest)

## Features

- **Your own rhythm.** 25 · 5 · 15 and 50 · 10 · 20 presets, or any focus, short break and long break length. Choose how many pomodoros come before a long break.
- **Flows on its own.** Optional auto-start of the next segment, with dots showing your progress through the cycle.
- **Mini overlay.** A small always-on-top timer you can park in any screen corner.
- **Alarms you pick.** Built-in Windows sounds or your own audio file, with volume control and a preview button. Optional desktop notifications.
- **Lives in your tray.** Close to the tray and it keeps running, with progress on the taskbar icon and controls in the tray menu.
- **Light, dark or auto** theme, in a Fluent design that fits Windows 11.
- Settings save the moment you change them.

## Build from source

Requires Windows and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/Anormix/PomodoroTimer.git
cd PomodoroTimer
dotnet run --project PomodoroTimer.csproj
```

Built with WPF and [WPF UI](https://github.com/lepoco/wpfui).

## Status

This is a finished, one-and-done app. I'm not planning to maintain it, so issues and pull requests may go unanswered. You're welcome to fork it and make it your own.

## Support

If it helps you focus, you can [say thank you with a coffee](https://buymeacoffee.com/velizarstanev).

## License

[MIT](LICENSE)
