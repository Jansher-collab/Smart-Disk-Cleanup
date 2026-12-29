# Smart Disk Cleanup & Storage Analyzer

A local-first Windows desktop application for analyzing storage usage and safely cleaning unnecessary files.

## Tech Stack

- **Frontend:** React + TypeScript + Vite + Tailwind CSS v4
- **Backend:** C# / ASP.NET Core (.NET 10) Web API
- **Database:** MongoDB (local) for metadata, scan history, cleanup history, reports, and settings
- **Desktop:** Electron (secure preload, packaged Windows NSIS installer)
- **Testing:** xUnit + Moq + Coverlet (backend), ESLint/TypeScript/Vite build (frontend), CDP-based Electron smoke/route verification

## Safety Principles

- Local-first: user files stay on the user's computer. The API binds to loopback only and MongoDB is restricted to local loopback servers.
- MongoDB stores **metadata only** (never actual file contents).
- No permanent deletion by default; cleanup sends files only to the Windows Recycle Bin via `SHFileOperationW` (`FOF_ALLOWUNDO`), with no fallback if it fails.
- Explicit user confirmation before cleanup actions.
- Protected/system paths, reparse points, symbolic links, and files changed since scanning are excluded from cleanup.

## Repository Structure

```text
backend/    ASP.NET Core Web API (.NET 10)
desktop/    Electron desktop shell + electron-builder packaging
frontend/   React + Vite frontend
docs/       Project documentation
```

## Prerequisites

- Windows 10/11 (x64 for the packaged installer)
- Node.js 20+ and npm
- .NET SDK 10.0+
- MongoDB running locally at `mongodb://localhost:27017`

## Quick Start (Development)

### 1. Start MongoDB
Ensure MongoDB is running locally on the default port. `/health` returns `503 Unhealthy` when MongoDB is unreachable.

### 2. Run the desktop app in dev mode
```cmd
cd desktop
npm install
npm run dev
```
This starts the Vite dev server (`http://localhost:5173`) and Electron; Electron launches and waits for the local backend at `http://127.0.0.1:5295`, and terminates it on exit.

### Alternative: run each layer separately
```cmd
cd backend
dotnet restore
dotnet run --project SmartDiskCleanup.API\SmartDiskCleanup.API.csproj --no-launch-profile --urls http://127.0.0.1:5295
```
```cmd
cd frontend
npm install
npm run dev
```
```cmd
cd desktop
npm install
npm run start
```

## Production (Unpackaged) Desktop Run

Builds frontend and backend into `desktop/resources/` and launches Electron against the built `file://` frontend with production paths independent of dev paths:

```cmd
cd desktop
npm install
npm run start:prod
```

## Build & Test

### Frontend
```cmd
cd frontend
npm run lint
npm run build
```

### Backend
```cmd
cd backend
dotnet restore
dotnet build SmartDiskCleanup.slnx
dotnet test SmartDiskCleanup.slnx
```

### Desktop config and Windows installer
```cmd
cd desktop
npm run check
npm run package:win
```
`package:win` runs `prepare:assets` (frontend build + `dotnet publish -c Release` + staging into `desktop/resources/{frontend,backend}`), then `electron-builder --win nsis --x64`. Outputs:
- `desktop/dist/win-unpacked/Smart Disk Cleanup.exe` (portable unpacked app)
- `desktop/dist/SmartDiskCleanup-Setup-0.1.0.exe` (NSIS per-user installer, allows choosing install directory)

Silent install example (tested):
```cmd
SmartDiskCleanup-Setup-0.1.0.exe /S /D=C:\Path\To\InstallDir
```

## Documentation

- [Project Blueprint](docs/PROJECT_BLUEPRINT.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Database Design](docs/DATABASE_DESIGN.md)
- [API Documentation](docs/API_DOCUMENTATION.md)
- [Development Phases](docs/DEVELOPMENT_PHASES.md)
- [Testing Strategy](docs/TESTING_STRATEGY.md)
- [Security](docs/SECURITY.md)

## Current Status

All six development phases are implemented and verified on Windows with a local MongoDB instance.

- **Phase 1–2:** dashboard, drive enumeration, metadata-only background drive analysis, cancellation, protected-path/reparse-point skipping, MongoDB persistence.
- **Phase 3:** Large File Finder, Temporary Files Scanner, Duplicate File Finder (exact size + full SHA-256 verification), shared safe traversal and background scan lifecycle.
- **Phase 4:** Safe Cleanup Manager — live eligibility/revalidation, Recycle Bin-only deletion, confirmation, duplicate-operation prevention, cleanup progress/history.
- **Phase 5:** Reports, History, Analytics & Settings — real-data reports, DB-side history search/filter/sort/pagination, CSV/PDF exports, persistent settings with non-disableable safety flags.
- **Phase 6:** Electron dev/prod/packaged/installed lifecycle, loopback-only API hardening, MongoDB index/query tuning, security and performance audit, full end-to-end verification.

Verified results (details in [Testing Strategy](docs/TESTING_STRATEGY.md)):
- `dotnet build`: 0 warnings, 0 errors; `dotnet test`: 83/83 passed.
- `npm --prefix frontend run lint` and `npm run build`: pass, no >500 kB chunk warning (largest chunk 481.89 kB).
- 32/32 API/cleanup/report/history/settings checks passed against live local MongoDB and real Windows drives (including a 563,418-file drive scan and 227 SHA-256 verified duplicate groups).
- Electron `dev`, `prod`, `packaged` and `packaged-installed` modes: backend health 200, correct frontend origin, live UI rendered, clean exit code 0 and verified backend shutdown.
- 10/10 packaged hash routes rendered with 0 renderer exceptions.

### Known Limitations
- The installer is **not code-signed** (no certificate configured) and uses the default Electron application icon.
- Full-drive duplicate analysis on C: (563k files) takes several minutes; it runs in the background with live progress and cancellation.
- A MongoDB outage cannot be simulated by stopping the Windows service without administrator privileges in this environment; it was verified via loopback port override (`mongodb://127.0.0.1:27099`) and non-loopback reject (`mongodb://example.com:27017`).
- No automated Vitest/Playwright frontend unit test suite exists yet; frontend verification uses lint, TypeScript build, production bundle checks, and CDP-based route/render verification in the packaged Electron app.
