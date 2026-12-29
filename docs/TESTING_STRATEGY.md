# Testing Strategy

## Principles
- Do not claim features are complete without tests or verification.
- Prefer small, deterministic tests for rules and validators; use live-system harnesses for Windows-specific behavior (drive scanning, Recycle Bin, Electron lifecycle, packaging).
- Never use personal or system files destructively: cleanup tests create disposable files in `$env:TEMP\SmartDiskCleanup_Phase6_Test`, move them to the Windows Recycle Bin, and never empty the Recycle Bin.

## Automated Commands (Phase 6 verified)

From the repository root:

```powershell
dotnet build backend/SmartDiskCleanup.slnx
dotnet test backend/SmartDiskCleanup.slnx --logger "console;verbosity=minimal"
npm --prefix frontend run lint
npm --prefix frontend run build
npm --prefix desktop run check
npm --prefix desktop run prepare:assets
npm --prefix desktop run package:win
```
Note: PowerShell 5.1 does not support `&&`; use `; if ($LASTEXITCODE -eq 0) { ... }`. Stop any running `SmartDiskCleanup.API` process before `dotnet build` to avoid MSB3027 DLL file locks.

## Backend (xUnit + Moq + WebApplicationFactory)
**Result: 83 passed, 0 failed, 0 skipped; build 0 warnings / 0 errors.**

- Unit tests: `MongoDbSettingsValidatorTests`, `ApiConfigurationTests`, `WindowsFileSystemServiceTests`, `SafeDirectoryTraversalTests` (including junction parent reparse-point case), `CleanupEligibilityRulesTests`, `FileExtensionClassifierTests`, `TemporaryFileRulesTests`, `HistoryMappingTests`, `ReportExportWriterTests`, `SettingsServiceTests`.
- Integration tests (`WebApplicationFactory<Program>`): `ApiEndpointsTests`, `DrivesEndpointsTests`, `CleanupEndpointsTests`, `FindingScansEndpointsTests`, `Phase5EndpointsTests` — cover `/health`, `/api/system/info`, drive validation, cleanup safety gating, read-only finding scans, reports/analytics/export/history/settings.

## Live API & Filesystem Harness
Script (outside the repo): `%TEMP%\opencode\phase6_api_test.ps1`, run against `http://127.0.0.1:5295` with local MongoDB.

**Result: 32/32 PASS**, covering:
- Health, system info, drive list/summary/single drive (`400` invalid name, `404` unknown drive).
- Drive analysis (563,418 files / ~39.9 GB scanned), cancellation (`Cancelled` + `POST .../cancel` accepted), large-file scan.
- Duplicate scan (`100` groups / `227` results; full C: duplicate scan with `minSizeBytes=1MB` completed with 227 SHA-256 verified groups in ~4–6 minutes).
- Temp scan and temp locations.
- Cleanup validation and revalidation: eligible candidate, changed-since-scan rejection, protected rejection, missing file (`File is missing.`), non-temp rejection, required `confirm`, permanent delete rejection (`useRecycleBin=false` → 400), Recycle Bin execution (file absent after operation, `usedRecycleBin=true`), revalidation-on-execute for a changed file, overlapping cleanup concurrency conflict.
- Reports, analytics, CSV and PDF exports, invalid export format → 400.
- History scans/cleanups with search, filters, sorting, and pagination; settings PUT with forced safety flags and unsafe-value rejection → 400.

## MongoDB Persistence, Indexes & Outage
- Persistence/restart: with `showCategoryChart=True` and 22 scan records, both values were identical after stopping and restarting the backend (`MATCH=True`).
- Indexes verified via `mongosh` in `SmartDiskCleanupDB`:
  - `scan_records`: `_id_`, `idx_scan_records_created_desc`, `idx_scan_records_type_created_desc`, `idx_scan_records_status_created_desc`
  - `cleanup_records`: `_id_`, `idx_cleanup_records_created_desc`, `idx_cleanup_records_status_created_desc`
  - `app_settings`: `_id_`, `idx_app_settings_key_unique`
  - `scan_findings`: `_id_`, `idx_scan_findings_scan_id`
- History queries execute in MongoDB via `$match`/`$addFields`/`$facet` so only the requested page is deserialized; canonical enum filters use equality to use compound indexes. Verified filtered/sorted/paged history responses (`total=17`, filtered `total=5`, cleanups `total=7`).
- MongoDB outage (simulated with `MongoDB__ConnectionString` override because `Stop-Service MongoDB` requires admin privileges here):
  - `mongodb://127.0.0.1:27099` → app stays alive, `/health` returns `503 Unhealthy`.
  - `mongodb://example.com:27017` → `OptionsValidationException` rejects the non-loopback URL at startup.

## Frontend
- `npm run lint`: PASS (ESLint, 0 errors).
- `npm run build`: PASS (`tsc -b && vite build`), no >500 kB chunk warning; largest chunk `vendor-charts-k1wq9V6R.js` 481.89 kB (gzip 133.98 kB), vendor chunks split via `manualChunks`.
- Production asset wiring: `vite base: "./"`, `HashRouter`, runtime `desktopApi.getBackendUrl()` in `apiClient.ts` (no hard-coded dev port baked into packaged assets).
- Packaged route/render verification (`%TEMP%\opencode\verify-routes.js`, CDP against packaged Electron): **10/10 hash routes PASS, 0 renderer exceptions, clean exit code 0**. Routes: `#/`, `#/analyzer`, `#/large-files`, `#/temp-files`, `#/duplicates`, `#/cleanup`, `#/reports`, `#/analytics`, `#/history`, `#/settings`.

## Electron, Packaging & Installer
- CDP harness (`%TEMP%\opencode\verify-electron.js`) verified `dev`, `prod`, `packaged`: backend health 200, correct page URL (`http://localhost:5173/` or staged/packaged `file://.../index.html`), `desktopApi.getBackendUrl() === http://127.0.0.1:5297`, live UI rendered (`3 drives ready`), clean Electron exit code 0, backend shutdown PASS.
- `electron-builder --win --x64 --publish never`: PASS (`BUILDER_EXIT=0`) producing `desktop/dist/win-unpacked/Smart Disk Cleanup.exe` and `desktop/dist/SmartDiskCleanup-Setup-0.1.0.exe`.
- NSIS silent install (`/S /D=<temp>`) PASS exit 0, 19 installed files including `resources/backend/SmartDiskCleanup.API.exe` and `resources/frontend/index.html`.
- Installed-app smoke test: `INSTALLED_HEALTH=200 Healthy`, `BACKEND_SHUTDOWN=PASS`, temporary install directory removed afterwards.

## Not Yet Implemented
- Vitest component/unit tests and Playwright browser E2E suite.
- Automated CI pipeline and code-signing certificate.
