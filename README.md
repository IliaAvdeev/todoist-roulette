# Todoist Roulette

**Stop staring at your task list. Let the app pick one for you.**

Todoist Roulette is a lightweight Windows tray app that randomly selects a task from your Todoist account using an intelligent priority-based algorithm. Press a global hotkey from anywhere on your desktop and instantly get a task to work on — no more decision paralysis.

![Main window](docs/screenshots/main-window-clean.png)

---

## Why?

Most productivity systems fail at the last step: actually starting a task. When you open your task list, you instinctively skip the uncomfortable ones and end up re-reading the list instead of working. Todoist Roulette removes that choice. It picks for you — and it's smart enough to surface overdue and today's tasks first.

---

## Features

- **Random task selection** — picks from your Todoist tasks based on priority and due date
- **Smart prioritization** — overdue tasks come first, then today's, then future, then undated
- **Global hotkey** — press `Ctrl+Alt+T` (configurable) from anywhere to open/show the app
- **System tray** — lives quietly in your notification area; double-click to show/hide
- **Open in Todoist** — one click opens the task in the Todoist desktop app via deep link
- **Mark as done** — complete tasks directly from the app without switching to Todoist
- **Re-sync** — refresh your task cache with the latest from the Todoist API
- **Auto dark/light theme** — follows your Windows system appearance setting
- **English and Russian UI** — switch language in Settings
- **Secure token storage** — your API token is encrypted at rest using Windows DPAPI
- **Single-instance** — only one copy runs; clicking the taskbar icon toggles the window
- **Starts with Windows** — registers itself at startup automatically

---

## Screenshots

### Main window

![Todoist Roulette main window](docs/screenshots/main-window-clean.png)

The main window shows the currently selected task with:
- **Project name** and **priority pill** (P1–P4)
- **Task title** (up to 4 lines with overflow ellipsis)
- **Due date** — contextual: "Today", "Overdue by 5 days · 13 Jun", "Tomorrow · 20 Jun", or "No date"
- A **colored left stripe** — red for overdue tasks, indigo for everything else
- **Next** (⏭) to pick another task from the cache
- **Sync** (↻) to re-fetch tasks from the Todoist API
- **Done** to mark the current task complete
- **Open** to launch the task in the Todoist desktop app

### Settings

![Settings dialog](docs/screenshots/settings-clean.png)

Configure your Todoist API token, global hotkey, and UI language.

---

## How It Works

Todoist Roulette fetches your tasks from the Todoist REST API and caches them locally. When you ask for a task, it walks down a strict priority ladder of buckets, always serving a random task from the highest bucket that still has tasks you have not been shown yet:

1. **Date urgency first**: **overdue → due today → due in the future → no date**
2. Inside each date bucket, tasks assigned to **you** come first, then tasks **not assigned to anyone**
3. Tasks assigned to **other people** come last, after all of your own and unassigned work, whatever their date
4. Skipping is remembered: once every task in a bucket has been shown, the next bucket down is used — the app never jumps back to the tasks you just skipped
5. The same task is never shown twice in a row; after every task has been shown once, the cycle starts over from the top bucket

So if you have a few overdue tasks you keep skipping, pressing "next task" walks you through them once, then moves on to today's tasks, then future ones, then undated ones — instead of serving the same overdue few over and over.

---

## Requirements

- **Windows 10 or later** (64-bit)
- **.NET 10 Desktop Runtime** — [download here](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
  - *Or use the self-contained build (see below) which needs no runtime installed*
- A **Todoist account** with an API token

---

## Getting Started

### Option 1: Download the pre-built EXE

Download `TodoistRoulette.exe` from the [Releases](../../releases) page and run it directly — no installation needed.

> **Windows SmartScreen warning:** Since the EXE isn't signed with a purchased certificate, Windows may show a "Windows protected your PC" dialog on first launch. Click **More info → Run anyway** to proceed. The app is safe; you can review the full source code in this repository.
>
> Alternatively, the app will offer to install a **local self-signed certificate** on first run, which removes the warning for your machine. See the [Code Signing](#code-signing) section for details.

### Option 2: Build from source

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), Windows 10+

```powershell
# Clone the repo
git clone https://github.com/your-username/todoist-roulette.git
cd todoist-roulette

# Restore and build
dotnet build TodoistRoulette.slnx -c Release

# Run
dotnet run --project src/TodoistRoulette.WinForms -c Release
```

**Publish a self-contained single EXE** (no .NET runtime required on the target machine):

```powershell
dotnet publish src/TodoistRoulette.WinForms/TodoistRoulette.WinForms.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -o dist
# Output: dist/TodoistRoulette.exe
```

**Run tests:**

```powershell
dotnet test tests/TodoistRoulette.Tests/TodoistRoulette.Tests.csproj -c Release
```

---

## Usage

### First run

1. Launch `TodoistRoulette.exe`
2. The app minimizes to the **system tray** — look for the indigo icon in the notification area
3. The **Settings** dialog opens automatically if no API token is configured
4. Paste your Todoist API token (get it from **Todoist → Settings → Integrations → Developer**)
5. Click **Check** to verify the token, then **Save**
6. Press `Ctrl+Alt+T` (or your configured hotkey) to show the app and get your first task

### Getting your Todoist API token

1. Open Todoist in your browser
2. Go to **Settings → Integrations → Developer**
3. Copy the API token shown at the top of the page

### Daily use

| Action | How |
|--------|-----|
| Pick a task | Press `Ctrl+Alt+T` (global hotkey, works from any app) |
| Pick a different task | Click **⏭** (Next) |
| Refresh tasks from Todoist | Click **↻** (Sync) |
| Mark task done | Click **Done** |
| Open task in Todoist | Click **Open** |
| Show/hide window | Double-click the tray icon, or press the hotkey |
| Change settings | Click the **⚙** gear icon in the title bar |
| Exit | Right-click the tray icon → **Exit** |

### Configuring the hotkey

1. Open **Settings** (gear icon in the title bar)
2. Click **Change** next to the Hotkey field
3. Press the key combination you want (e.g. `Ctrl+Alt+R`)
4. Click **Save**

If your chosen hotkey is already taken by another app, the app will try several fallback combinations automatically.

---

## Code Signing

`TodoistRoulette.exe` is not signed with a commercial certificate, so Windows SmartScreen shows a warning on first launch. You have two options:

**Option A — Run anyway (quick):** Click **More info → Run anyway** in the SmartScreen dialog.

**Option B — Local self-signed certificate (permanent fix for your machine):** On first run, the app will offer to install a self-signed certificate and re-sign the EXE automatically. This makes the warning go away for all future launches on your machine. It does not affect other users or machines.

You can also trigger the local signing manually:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Install-LocalCodeSigning.ps1 -TrustCurrentUser
```

> Note: After each `dotnet publish`, run the signing step again since publishing overwrites the EXE bytes.

---

## Tech Stack

| Component | Details |
|-----------|---------|
| Language | C# 13 |
| Runtime | .NET 10 (`net10.0-windows`) |
| UI framework | Windows Forms with custom owner-drawn controls |
| Todoist API | REST API v1 (tasks, projects) + Sync v9 (user info) |
| Token storage | Windows DPAPI (per-user encryption, no plaintext on disk) |
| Theme | Auto-detected from Windows registry (`AppsUseLightTheme`) |
| Localization | English and Russian (switchable at runtime) |
| Distribution | Single self-contained `.exe`, no installer |

---

## Project Structure

```
src/
  TodoistRoulette.Core/       # Business logic, API client, task selection, settings, localization
  TodoistRoulette.WinForms/   # UI: main window, settings dialog, tray, custom controls, theme
tests/
  TodoistRoulette.Tests/      # 50+ tests: task selection, API parsing, hotkey, localization, theme
dist/
  TodoistRoulette.exe         # Pre-built release binary
```

---

## License

MIT
