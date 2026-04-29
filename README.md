# LockIn

Windows WPF app that locks distracting apps behind a 4-level friction gauntlet. Turns a 2-second "are you sure?" bypass into a ~2-minute ordeal so you actually have to mean it.

## Why

Existing app blockers fold to one click. LockIn makes unlocking deliberately tedious — sequential confirmations, typing challenges, a meme quiz, and a password gauntlet — so breaking focus costs more than staying focused.

## Features

- **App locking** — pick running processes or browse for `.exe` files. Locked apps get killed on launch via WMI `Win32_ProcessStartTrace` real-time detection.
- **Four-level unlock flow** (sequential, per-app, no skipping):
  1. **Level 1** — 3 escalating "do you really want to unlock?" confirmations.
  2. **Level 2** — 3 case-sensitive typing challenges.
  3. **Level 3** — 1 random meme/trick quiz question. Wrong = new question.
  4. **Level 4** — password gauntlet: type password → Base64 it → MD5 hash it → type "im not locked in".
- **Timed or manual lock** — auto-unlock when timer expires, or stay locked until the gauntlet is complete.
- **System tray** — runs minimized, right-click for Open / Lock All / Unlock All / Exit. Icon reflects lock state.
- **Auto-start on boot** — optional. Lock state persists across reboots.
- **Dark theme** — Discord/Steam-inspired palette.

## Stack

- C# / .NET 8 WPF (`net8.0-windows`), admin-elevated via `app.manifest`
- `CommunityToolkit.Mvvm` — `ObservableObject`, `[RelayCommand]`, source-generated MVVM
- `System.Management` — WMI process-start events
- `Hardcodet.NotifyIcon.Wpf` — system tray
- xUnit — tests
- Storage: JSON at `%AppData%/LockIn/config.json`, atomic temp-file + `File.Replace`

## Requirements

- Windows 10/11
- .NET 8 SDK
- Admin privileges (needed to kill processes; UAC prompts on launch)

## Commands

```bash
dotnet build src/LockIn/LockIn.sln
dotnet run --project src/LockIn/LockIn/LockIn.csproj
dotnet test src/LockIn/LockIn.sln
dotnet format src/LockIn/LockIn.sln
```

## Structure

```
src/LockIn/
  LockIn.sln
  LockIn/
    App.xaml(.cs)              # entry, singleton service composition
    app.manifest               # UAC admin elevation
    Models/                    # AppConfig, LockedApp, QuizQuestion, Settings
    Services/                  # ProcessMonitor, ConfigService, LockManager,
                               # TimerService, TrayService, StartupService, AppServices
    ViewModels/                # Main, Unlock, Level1-4, AddAppDialog, Settings
    Views/                     # MainWindow, AddAppDialog, TimerDialog,
                               # UnlockWindow, SettingsWindow, QuizQuestionDialog
    Helpers/                   # HashHelper (MD5/Base64), ProcessHelper,
                               # IconHelper, QuizSeed
    Resources/Styles.xaml      # dark theme
  LockIn.Tests/                # xUnit
docs/
  PROJECT_SPEC.md              # full MVP spec
  SPRINT_PLAN.md               # 6 sprints
  QUIZ_QUESTIONS_POOL.md       # Level 3 question pool
  CHANGELOG.md
  decisions.md
  lessons.md
  SESSION_LOG.md
```

## Config

`%AppData%/LockIn/config.json` — locked apps, settings, quiz pool, unlock password (`unlockmylockin`). Written atomically through `ConfigService`.

## Architecture Notes

- Services are singletons composed in `App.xaml.cs`. No DI container.
- WMI handlers run off UI thread — marshal to UI via `Application.Current.Dispatcher.Invoke`.
- Process kills use `Process.Kill(entireProcessTree: true)` in try/catch. Access-denied is expected and swallowed.
- Async/await only — never `.Result` / `.Wait()`.

## Non-Goals

Website blocking, analytics, multi-profile, cloud sync, mobile companion, scheduling, custom unlock plugins, LockIn self-protection (preventing uninstall). See `docs/PROJECT_SPEC.md` for the full list.

## License

MIT
