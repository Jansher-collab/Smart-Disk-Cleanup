# Architecture

## Overview
The app uses a local desktop architecture:

- **Electron** (desktop shell) launches the UI and manages the local backend process in production.
- **React frontend** renders the UI and calls the local ASP.NET Core API.
- **ASP.NET Core API** exposes local endpoints for system info, scans, cleanup, settings, and reports.
- **MongoDB (local)** stores metadata only.

## Component Responsibilities

### Frontend (`frontend/`)
- UI rendering, routing, and user interaction.
- Calls backend via typed API services (`src/services/apiClient.ts`, `storageService.ts`, `systemService.ts`, `findingScansService.ts`, `cleanupService.ts`, `settingsService.ts`, `historyService.ts`, `reportService.ts`).
- State management with Zustand (`src/store/appStore.ts`, `storageStore.ts`, `findingScanStore.ts`, `cleanupStore.ts`, `settingsStore.ts`) and live polling (`src/hooks/useScanProgress.ts`, `useFindingScanProgress.ts`, `useCleanupProgress.ts`).
- Reusable UI components (`src/components/ui`), dashboard widgets (`src/components/dashboard`), scanner panels (`src/components/scanner`), finding components (`src/components/findings`), and cleanup components (`src/components/cleanup`).
- Dashboard, Drive Analyzer, Large File Finder, Temporary Files Scanner, Duplicate File Finder, Safe Cleanup Manager, Reports, Analytics, History, and Settings pages (`src/pages/dashboard`, `analyzer`, `large-files`, `temp-files`, `duplicates`, `cleanup`, `reports`, `analytics`, `history`, `settings`).

### Backend (`backend/`)
- `SmartDiskCleanup.API`: HTTP API (`DrivesController`, `ScansController`, `FindingScansControllerBase` + `LargeFilesController`, `TempFilesController`, `DuplicatesController`, `CleanupController`, `SettingsController`, `HistoryController`, `ReportsController`, system controller), middleware (`GlobalExceptionMiddleware` including `409 Conflict`), DI composition.
- `SmartDiskCleanup.Core`: domain models (`ScanRecord` with `ScanType`, `ScanFindingDocument`, `CleanupRecord`, `StorageCategoryStat`, `FolderUsageStat`, `AppSettingsDocument`), DTOs (drives/scans/findings/cleanup plus `AppSettingsDto`, `PagedResultDto`, scan/cleanup history DTOs, `StorageReportDto`/`AnalyticsDto`), interfaces (`IDriveInfoService`, `IDriveAnalysisService`, finding scan services, `ICleanupService`, `IRecycleBinService`, `ISettingsService`, `IHistoryService`, `IReportService`, repositories), enums (`CleanupEligibility`, `CleanupStatus`, ...), exceptions (`ConflictException`, ...).
- `SmartDiskCleanup.Infrastructure`: MongoDB context/config/index initializer, repositories, `WindowsDriveInfoService`, `BackgroundDriveAnalysisService`, `FindingScanServiceBase` + three finding scanners, `BackgroundCleanupService`, `WindowsRecycleBinService` (`SHFileOperationW`), `SettingsService` (Mongo-backed), `HistoryService`, `ReportService`, `ReportExportWriter` (CSV/PDF), `HistoryMapping`, `SafeDirectoryTraversal`, `DriveNameParser`, `FileMetadataReader`, `TemporaryFileRules`, `CleanupEligibilityRules`, `FileExtensionClassifier`, file-system/hash services, DI registration.
- `SmartDiskCleanup.Tests`: xUnit tests (unit + integration).

### Desktop (`desktop/`)
- `src/main.js`: Electron main process, secure window creation, backend lifecycle.
- `src/preload.js`: minimal safe IPC bridge via `contextBridge`.
- `src/backendManager.js`: starts/stops local backend and health checks.

## Runtime Flow

### Development
1. Start MongoDB locally.
2. Start ASP.NET Core API on `http://localhost:5295`.
3. Start Vite dev server on `http://localhost:5173`.
4. Electron loads the Vite URL and uses the local API.

### Production (planned packaging)
1. Electron starts.
2. Electron launches the published backend executable (`backend/publish/SmartDiskCleanup.API.exe`).
3. Electron waits for `/health`.
4. Electron loads the built frontend (`frontend/dist/index.html`).

## Runtime Flow: Drive Analysis
1. `POST /api/scans` validates the drive, creates a `Pending` `ScanRecord`, inserts it into MongoDB `scan_records`, and starts a background `Task.Run` job with a linked `CancellationToken` (request cancellation + application stopping). Returns `202 Accepted` immediately.
2. `BackgroundDriveAnalysisService` traverses the drive iteratively with a stack, reading only `FileInfo.Length`/attributes, skipping protected roots, `$Recycle.Bin`, `System Volume Information`, `Recovery`, `$WinREAgent`, `Config.Msi`, and reparse points. Access-denied/locked items are counted and skipped.
3. The UI polls `GET /api/scans/{scanId}` every 1.2s while `Pending`/`Running` for live counters; `POST /api/scans/{scanId}/cancel` cancels the token.
4. On completion/cancellation/failure, cumulative category and top-folder stats are applied and the final `ScanRecord` is persisted to MongoDB.

## Runtime Flow: Phase 3 Finding Scans
1. A finding request (`POST /api/large-files/scans`, `/api/temp-files/scans`, or `/api/duplicates/scans`) validates the drive or temp scope, inserts a `Pending` `ScanRecord` with its `ScanType`, starts a background job with a linked `CancellationToken` (request cancellation + application stopping), and returns `202 Accepted`.
2. `FindingScanServiceBase` owns job lifecycle, live `ScanProgressDto` snapshots, cancellation, capped error samples (25), partial-result retention on cancellation, and MongoDB persistence.
3. `BackgroundLargeFileScanService` uses a bounded priority queue to retain the top 500 files above the configured threshold. `BackgroundTempFileScanService` traverses only allowlisted temp roots using `TemporaryFileRules`. `BackgroundDuplicateFileScanService` groups candidates by exact size, then verifies full SHA-256 hashes before reporting groups (bounded to 50,000 candidates, 100 groups × 10 paths).
4. Summarized findings are stored in `scan_findings` keyed by unique `scanId`; file contents are never read for large/temp scans, and duplicate hashing reads files only for size-verified candidates.
5. The UI polls `GET .../scans/{scanId}` every 1.2s while active, calls `POST .../scans/{scanId}/cancel` when requested, and loads `GET .../scans/{scanId}/results` on terminal status.

## Runtime Flow: Safe Cleanup
1. `GET /api/cleanup/candidates` loads a Phase 3 `scan_findings` document and revalidates each `FileFindingDto` with `CleanupEligibilityRules` plus scanned size/modified-time comparison. Only `Eligible` files can be selected in the UI; nothing is selected by default.
2. `POST /api/cleanup/validate` performs the same read-only revalidation on a proposed selection.
3. `POST /api/cleanup` requires `confirm: true` and `useRecycleBin: true`, rejects unsafe/protected/ineligible paths (`400`) and overlapping active cleanup jobs (`409`), inserts a `Pending` `CleanupRecord` into `cleanup_records`, and starts a background `Task.Run` with a linked `CancellationToken`.
4. Before each file, `BackgroundCleanupService` rechecks path safety, protected/allowlisted temp root, reparse points, readable metadata, and exact match to the scanned size and modified time. Files that changed or cannot be read are skipped; never deleted.
5. `WindowsRecycleBinService` invokes `SHFileOperationW` with `FO_DELETE` + `FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI`, and the file must be absent afterwards to count as succeeded. There is no permanent-deletion fallback.
6. Progress is polled via `GET /api/cleanup/{cleanupId}` with `POST /api/cleanup/{cleanupId}/cancel`; final counters, capped error samples, and before/after drive free space are persisted to `cleanup_records`, and the UI shows history from `GET /api/cleanup/history`.

## Runtime Flow: Reports, History, Analytics & Settings (Phase 5)
1. `SettingsService` persists validated settings in MongoDB `app_settings` (`key=default`) and enforces safety guarantees (`ConfirmBeforeCleanup`, `SendToRecycleBin`, `ProtectSystemFiles` always true). `BackgroundLargeFileScanService` reads the configured default large-file threshold when a request omits `minSizeBytes`.
2. `HistoryService` reads `scan_records`/`scan_findings`/`cleanup_records` metadata only and returns paged, filtered, sorted summaries plus detail DTOs. Missing/incomplete values are represented as unavailable (not fabricated).
3. `ReportService` builds `StorageReportDto`/`AnalyticsDto` from persisted history plus a live `IDriveInfoService` snapshot. Before/after free-space change is reported only when both readings exist; recycled file size is always reported separately.
4. `ReportsController` exposes JSON report/analytics endpoints and `GET /api/reports/export?format=csv|pdf`. `ReportExportWriter` generates CSV/PDF from the same `StorageReportDto` with the same byte-formatting rules as the frontend.
5. Frontend loads settings via `settingsStore` (safe defaults on failure), applies them to dashboard refresh/motion and scan defaults, and provides Reports/Analytics/History/Settings pages backed by the Phase 5 endpoints.

## Safety Boundaries
- Backend binds to localhost.
- Electron uses `contextIsolation: true`, `nodeIntegration: false`, `sandbox: true`.
- Preload exposes only explicit methods.
- File operations must go through backend services that enforce protected-path and confirmation rules.
- Drive, large-file, and temp scans read file metadata only — no file contents are opened, and no files are modified or deleted.
- Duplicate detection hashes only same-size candidates after size prefiltering; hash failures and files that change mid-scan are skipped safely. No finding scan deletes or modifies files.
- Cleanup is Recycle Bin-only (`SHFileOperationW` with `FOF_ALLOWUNDO`) and requires explicit confirmation (`confirm: true`, `useRecycleBin: true`); there is no permanent-deletion fallback.
- `CleanupEligibilityRules` rejects non-local or drive-root paths, traversal (`..`), wildcards, null/invalid characters, protected roots (`Windows`, `Program Files`, `Program Files (x86)`, `ProgramData`), skipped system directories, reparse points/symlinks, directories, non-temp files, and files whose size or modified time changed since scanning.
- Only regular temp files inside non-protected allowlisted user temp roots are eligible; `Windows Temp` findings are classified `Protected` for cleanup.
- Every file is revalidated again immediately before its Recycle Bin call; locked, missing, access-denied, or failed operations are skipped/failed without bypassing Windows permissions, and only files verified absent afterwards are reported as succeeded.
- Overlapping active cleanup paths are rejected with `409 Conflict`; cancellation is checked between files via a linked `CancellationToken`; error samples and history metadata are capped.
