<p align="center">
  <img src="docs/assets/readme/banner.png" alt="RipenTomato: a simple, beautiful focus timer for Windows" width="100%">
</p>

<h1 align="center">RipenTomato</h1>

<p align="center">
  <b>A simple, beautiful focus timer for Windows.</b><br>
  Custom presets · mini overlay · tray support · alarm sounds · light &amp; dark
</p>

<p align="center">
  <a href="https://github.com/Anormix/PomodoroTimer/releases/latest"><img alt="Download" src="https://img.shields.io/badge/Download-latest%20release-3aa4ff?style=for-the-badge&logo=windows&logoColor=white"></a>
  <a href="https://anormix.github.io/PomodoroTimer/"><img alt="Website" src="https://img.shields.io/badge/Website-visit-ff6347?style=for-the-badge&logo=googlechrome&logoColor=white"></a>
  <a href="https://buymeacoffee.com/velizarstanev"><img alt="Buy me a coffee" src="https://img.shields.io/badge/Buy%20me%20a%20coffee-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black"></a>
</p>

<p align="center">
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4?logo=windows&logoColor=white">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8-512bd4?logo=dotnet&logoColor=white">
  <img alt="WPF UI" src="https://img.shields.io/badge/UI-WPF%20%2B%20Fluent-3aa4ff">
  <a href="LICENSE"><img alt="MIT license" src="https://img.shields.io/badge/License-MIT-4cae60"></a>
</p>

---

## Take a look

<table>
  <tr>
    <td align="center"><img src="docs/assets/timer-focus.png" alt="Focus timer" width="290"></td>
    <td align="center"><img src="docs/assets/timer-break.png" alt="Short break" width="290"></td>
    <td align="center"><img src="docs/assets/settings.png" alt="Settings" width="290"></td>
  </tr>
  <tr>
    <td align="center"><b>Focus</b><br><sub>The ring is blue while you work</sub></td>
    <td align="center"><b>Breaks</b><br><sub>…and green when you rest</sub></td>
    <td align="center"><b>Settings</b><br><sub>Presets and every length you can tweak</sub></td>
  </tr>
</table>

## Features

| Feature | What it does |
|---|---|
| **Your own rhythm** | Start with the classic **25 · 5 · 15** or **50 · 10 · 20** presets, or set any focus, short break and long break length. Choose how many pomodoros come before a long break. |
| **Flows on its own** | Turn on auto-start and each segment rolls into the next. Dots under the timer show how far you are through the cycle. |
| **Mini overlay** | A small always-on-top timer you can park in any corner of your screen. |
| **Alarms you pick** | Built-in Windows sounds or your own audio file, with a volume slider and a test button. Optional desktop notifications. |
| **Lives in your tray** | Close it to the tray and it keeps ticking. Progress shows on the taskbar icon, and the tray menu has the controls. |
| **Light, dark or auto** | A Fluent design that feels at home on Windows 11, following your system theme or staying how you like it. |
| **Saves as you go** | There's no save button. Change a setting and a small "Changes saved." confirmation appears. |
| **A friendly hello** | Tell it your name and it greets you with a fresh line each morning, afternoon and evening. |

---

### Light &amp; dark

<p align="center">
  <img src="docs/assets/readme/readme-themes.png" alt="The timer in dark and light themes" width="90%">
</p>

### A mini overlay that stays on top

Keep an eye on the clock without switching windows. Pick any of the four corners of your screen.

<p align="center">
  <img src="docs/assets/readme/readme-overlay.png" alt="The mini timer overlay floating over another app" width="90%">
</p>

### Settings that save themselves

<p align="center">
  <img src="docs/assets/readme/readme-autosave.png" alt="The Changes saved confirmation in the settings panel" width="75%">
</p>

---

## Install

<a href="https://apps.microsoft.com/detail/9MXBR09PZ9KC"><img src="https://get.microsoft.com/images/en-us%20dark.svg" alt="Get it from Microsoft" height="52"></a>

Or download it directly:

1. Download the latest build from the [Releases page](https://github.com/Anormix/PomodoroTimer/releases/latest).
2. Run it.

The app isn't code-signed, so Windows SmartScreen may show a warning the first time. Choose **More info**, then **Run anyway**. The full source is right here if you'd like to check it first.

## Build from source

Requires Windows and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/Anormix/PomodoroTimer.git
cd PomodoroTimer
dotnet run --project PomodoroTimer.csproj
```

Built with WPF and [WPF UI](https://github.com/lepoco/wpfui).

## Privacy

RipenTomato does not collect, send or share any data about you. It works entirely on your computer.

- **What it stores:** your settings (timer lengths, theme, alarm sound and volume, the path of a custom alarm file, and the name you enter for the greeting) in `%APPDATA%\PomodoroTimer\settings.json`. The file never leaves your computer, and you can read, edit or delete it any time. Uninstalling does not remove it.
- **What it doesn't do:** no account, no analytics or telemetry, no crash reporting, no ads, no update checks, and no network connections of its own.
- **Links that leave the app:** the coffee button opens my [Buy Me a Coffee page](https://buymeacoffee.com/velizarstanev) in your browser. The app itself sends nothing to it.
- **This website and downloads:** hosted on GitHub Pages and GitHub Releases, so GitHub may log visits under its own [privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).

The full text is on the [privacy page](https://anormix.github.io/PomodoroTimer/privacy.html).

## Status

This is a finished, one-and-done app. I'm not planning to maintain it, so issues and pull requests may go unanswered. You're welcome to fork it and make it your own.

## Support

If it helps you focus, you can say thank you with a coffee.

<p align="center">
  <a href="https://buymeacoffee.com/velizarstanev"><img src="docs/assets/bmc-button.png" alt="Buy me a coffee" height="56"></a>
</p>

## License

Released under the [MIT license](LICENSE).
