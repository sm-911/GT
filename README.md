# GamePlayTracker

Local-first Windows desktop game library and playtime tracker for standalone, DRM-free, repacked, and non-platform PC games.

## What it does
- Detects running games via Windows process enumeration (`PID + StartTimeUtc`) without requiring Steam/Epic/GOG or admin rights.
- Groups related executables by role (`Gameplay`, `Launcher`, `Updater`, `CrashReporter`, `AntiCheat`, `Installer`); only `Gameplay` counts toward playtime.
- Counts process runtime (including minimized/background); **no idle-time detection**.
- Recovers stale sessions conservatively at `LastHeartbeatAtUtc` after crashes or shutdowns.
- Keeps history locally in SQLite (`%LOCALAPPDATA%\GamePlayTracker\Database\gameplay.db`); removing a game installation never deletes history.
- Runs quietly in the Windows system tray and serves the dashboard on loopback only (`http://127.0.0.1:5088`).

## Stack
- **Backend / Tray / API / Data:** C# / `.NET 10 LTS`, WinForms (`NotifyIcon`), ASP.NET Core Minimal APIs, EF Core 10, SQLite
- **Dashboard:** React 19 + TypeScript + Vite (built into `web/dist` and served by Kestrel)
- **Theme:** `Dark (Amber)` & `Dark (Cobalt)` tokens in [`docs/DESIGN_TOKENS.json`](docs/DESIGN_TOKENS.json)

## Structure
```text
src/
  GamePlayTracker.Core/      # Domain models & enums
  GamePlayTracker.Tracker/   # Process enumeration, matching, folder scan, session manager
  GamePlayTracker.Data/      # EF Core 10 DbContext & SQLite initializer
  GamePlayTracker.Api/       # Loopback REST endpoints (/api/*)
  GamePlayTracker.Desktop/   # WinForms tray host + embedded Kestrel + 5s monitor loop
web/                         # React + TypeScript dashboard (Vite)
tests/
  GamePlayTracker.Core.Tests/
scripts/
  package-release.ps1
```

## Build & Run
Prerequisites: **.NET 10 SDK**, **Node.js 20+**.

```powershell
# Build & test backend
dotnet build GamePlayTracker.slnx
dotnet test tests/GamePlayTracker.Core.Tests/GamePlayTracker.Core.Tests.csproj

# Build frontend (served automatically by the tray app)
cd web
npm install
npm run build

# Run tray app + loopback dashboard (http://127.0.0.1:5088)
cd ..
dotnet run --project src/GamePlayTracker.Desktop

# Publish release build to ./publish
.\scripts\package-release.ps1
```

## API Endpoints
- `GET /api/health`
- `GET /api/games` | `POST /api/games`
- `PATCH /api/games/{id}/completion`
- `GET /api/games/{id}/sessions`
- `GET /api/stats`
- `GET /api/processes`
- `POST /api/scan`

## Out of Scope
- Idle-time tracking
- Achievements / progress tracking (only manual completion status: `Not Started`, `In Progress`, `Completed`, `100% Completed`)
- Cloud accounts / sync
- Steam integration
