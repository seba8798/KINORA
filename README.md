<div align="center">

<img src="KINORA/Resources/icon.png" alt="KINORA icon" width="128" height="128">

# KINORA

**A small, good-looking Windows desktop timer that keeps you moving: sit, stand, walk, repeat.**

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-5B6CFF)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Platform](https://img.shields.io/badge/platform-Windows-0078D4?logo=windows&logoColor=white)](#requirements)
[![License: MIT](https://img.shields.io/badge/license-MIT-2EE6A6)](LICENSE)

[Features](#features) · [Getting started](#getting-started) · [Languages](#languages) · [Customize](#customize) · [Project structure](#project-structure)

</div>

---

<!--
  TIP: Add a screenshot here once you have run the app, for example:
  <p align="center"><img src="docs/screenshot.png" alt="KINORA main window" width="900"></p>
-->

## About

Sitting for hours is easy to do without noticing. **KINORA** runs a simple cycle in the background and nudges you at the right moments with a countdown and popup reminders.

The default rhythm:

| Activity        | Default duration |
|-----------------|-----------------:|
| 🪑 Sit down      |       60 minutes |
| 🧍 Stand up      |       15 minutes |
| 🚶 Walk or move  |        2 minutes |

When the last step ends, the cycle starts over automatically. Every duration can be changed in the app.

> This is a habit helper, not medical advice. The default times are just a sensible starting point, so adjust them to what works for you.

## Features

- **Big countdown ring.** It drains as time passes and changes colour for each activity.
- **Automatic cycle.** Sit → Stand → Move → repeat. You can turn off auto-start of the next step.
- **Popup reminders.**
  - A heads-up shortly before a change (1 minute by default, adjustable or off) with a live countdown.
  - A popup when the change happens, with an optional sound, a *Snooze 5 min* button and auto-close.
  - Popups don't steal keyboard focus, so they won't interrupt what you're typing.
- **Adjustable times.** Use +/– on each activity card, or *Restore recommendations* to go back to 60 / 15 / 2.
- **Cycle timeline.** See where you are in the current cycle at a glance.
- **Today's numbers.** Time spent sitting, standing and moving, plus completed cycles. They reset every day.
- **Taskbar integration.** Progress is shown on the taskbar button, and the remaining time appears in the window title.
- **Automatic language.** The UI follows your Windows display language ([see below](#languages)).
- **Remembers your settings.** Everything is stored locally. Nothing is sent anywhere.
- **Scales to your screen.** The window shrinks to fit smaller displays.

## Requirements

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (ships with Visual Studio 2026)

WPF only runs on Windows, so this app is Windows-only.

## Getting started

### Visual Studio

1. Clone the repository, or download it as a ZIP and extract it.
2. Open `KINORA.sln` in Visual Studio 2026.
3. Press **F5** to run.

### Command line

```bash
git clone https://github.com/seba8798/KINORA.git
cd KINORA
dotnet run --project KINORA/KINORA.csproj
```

### Build a standalone executable

```bash
dotnet publish KINORA/KINORA.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

The output ends up in `KINORA/bin/Release/net10.0-windows/win-x64/publish/`. With `--self-contained false`, the .NET 10 Desktop Runtime must be installed on the machine that runs it. Use `--self-contained true` to bundle the runtime (the executable gets considerably larger).

> **Only have .NET 8 installed?** Change `TargetFramework` in `KINORA/KINORA.csproj` from `net10.0-windows` to `net8.0-windows`.

## Languages

The app picks its language automatically from your **Windows display language**. Unsupported languages fall back to English.

| Language | Code |
|----------|:----:|
| Dansk (Danish) | `da` |
| English | `en` |
| Deutsch (German) | `de` |
| Svenska (Swedish) | `sv` |
| Norsk (Norwegian, Bokmål and Nynorsk) | `nb` |
| Français (French) | `fr` |
| Español (Spanish) | `es` |
| Nederlands (Dutch) | `nl` |
| Italiano (Italian) | `it` |

**Try a language without changing Windows:**

```bash
dotnet run --project KINORA/KINORA.csproj -- --lang de
```

In Visual Studio, put `--lang de` in the command line arguments of your debug launch profile. The built `KINORA.exe` accepts the same argument.

### Add or improve a translation

All texts live in one file, [`KINORA/Services/Strings.cs`](KINORA/Services/Strings.cs).

1. Copy an existing language block, for example `["en"] = new() { ... }`.
2. Change the key to your [two-letter language code](https://en.wikipedia.org/wiki/List_of_ISO_639_language_codes) and translate the values.
3. Keep placeholders such as `{0}` and `{1}` as they are.

Any key missing in a language automatically falls back to English. The existing translations were written without native-speaker review, so corrections are very welcome.

## Customize

| What | Where |
|------|-------|
| Default durations | `AppSettings.cs` (`SitMinutes`, `StandMinutes`, `MoveMinutes`) |
| Recommended values and +/– step size | `MainWindow.xaml.cs` → `BuildActivities()` |
| Activity colours | `MainWindow.xaml.cs` → `BuildActivities()` |
| Snooze length | `ReminderWindow.xaml.cs` → `SnoozeMinutes` |
| Popup auto-close time | `ReminderWindow.xaml.cs` → `AutoCloseSeconds` |
| Colours and button styles | `App.xaml` |

### Where settings are stored

Settings and today's statistics are saved as JSON in:

```
%AppData%\KINORA\settings.json
```

Delete the file to reset the app to its defaults.

## Project structure

```
KINORA/
├── KINORA.sln
└── KINORA/
    ├── App.xaml(.cs)            Styles, colours, startup and language selection
    ├── MainWindow.xaml(.cs)     Main window: ring, cards, timeline, stats
    ├── ReminderWindow.xaml(.cs) Popup reminders
    ├── Resources/               App icon (.ico / .png)
    ├── Controls/
    │   └── ProgressRing.cs      Custom-drawn countdown ring
    ├── Models/
    │   ├── ActivityVm.cs        The three activities (Sit / Stand / Move)
    │   └── ObservableObject.cs  Change-notification base class
    └── Services/
        ├── SessionEngine.cs     Timer and cycle logic
        ├── AppSettings.cs       Settings and daily statistics (JSON)
        ├── Loc.cs               Language selection and XAML markup extension
        ├── Strings.cs           All translations
        └── Fmt.cs               Time and duration formatting
```

The timing logic (`SessionEngine`) is kept separate from the UI, which only listens to its events.

## Ideas for the future

These are ideas, not promises:

- Tray icon with start/pause
- Start with Windows
- Pause when the PC is locked
- Weekly history
- A choice of reminder sounds

## Contributing

Issues and pull requests are welcome, including translation fixes. For larger changes, please open an issue first so we can talk it through.

## License

Released under the [MIT License](LICENSE).
