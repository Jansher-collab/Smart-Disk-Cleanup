# API Documentation

Base URL (loopback only): `http://127.0.0.1:5295` (`http://localhost:5295` is also accepted). Startup rejects any non-loopback binding URL. The packaged Electron app chooses a free loopback port and injects it at runtime via `desktopApi.getBackendUrl()`.

## Health
### `GET /health`
ASP.NET Core health check endpoint including a `local-mongodb` check.
- **200 OK** (`Healthy`) when the API and local MongoDB are running.
- **503 Service Unavailable** (`Unhealthy`) when local MongoDB is unreachable while the API remains alive.

## System
### `GET /api/system/info`
Returns basic service/runtime info.

Response (example):
```json
{
  "success": true,
  "message": null,
  "data": {
    "name": "Smart Disk Cleanup & Storage Analyzer",
    "version": "1.0.0.0",
    "machineName": "...",
    "os": "Microsoft Windows ...",
    "framework": ".NET 10.0..."
  },
  "errors": null
}
```

## Drives
All drive data comes from `System.IO.DriveInfo` on the local Windows machine.

### `GET /api/drives`
Returns all detected drives (`ApiResponse<DriveInfo[]>`), including unavailable drives with `isReady: false`.

### `GET /api/drives/summary`
Returns aggregated capacity (`totalBytes`, `usedBytes`, `freeBytes`, `usagePercent`, `driveCount`, `readyDriveCount`, `generatedAtUtc`) plus the full `drives` list. Only ready drives are included in capacity totals.

### `GET /api/drives/{driveName}`
Returns a single drive by letter (for example `C:` or `C`). Returns `400 Bad Request` for invalid names and `404 Not Found` for unknown drives.

## Scans
Scan execution is non-blocking: `POST /api/scans` returns `202 Accepted` immediately with a `Location` header pointing to `/api/scans/{scanId}`. Progress can be polled while `status` is `Pending` or `Running`. All scan metadata is stored in MongoDB `scan_records`; file contents are never read or stored.

### `GET /api/scans?limit=20`
Returns the most recent scan records as `ApiResponse<ScanProgressDto[]>` (newest first). `limit` is clamped to `1..100`.

### `GET /api/scans/{scanId}`
Returns the current `ScanProgressDto` snapshot (live for active jobs in memory, historical from MongoDB otherwise) or `404 Not Found`.

### `POST /api/scans`
Starts a background metadata-only analysis of a drive.
- Request body: `{ "driveName": "C:" }`
- Response: `202 Accepted` with `ApiResponse<ScanProgressDto>` and `Location: /api/scans/{scanId}`
- Returns `400 Bad Request` if the drive name is invalid, missing, or the drive is not ready.

### `POST /api/scans/{scanId}/cancel`
Requests cancellation of a `Pending` or `Running` scan via `CancellationToken`.
- Response: `200 OK` with `ApiResponse<bool>` when cancellation was requested.
- Response: `409 Conflict` when the scan is not active or was not found.

`ScanProgressDto` fields include: `scanId`, `scanType` (`Drive`, `LargeFiles`, `TempFiles`, `Duplicates`), `minFileSizeBytes`, `resultCount`, `drive`, `rootPath`, `driveLabel`, `driveType`, `driveFormat`, `driveTotalBytes`, `driveUsedBytes`, `driveFreeBytes`, `usagePercent`, `status`, `startedAtUtc`, `completedAtUtc`, `totalFilesScanned`, `directoriesScanned`, `totalBytesScanned`, `errorCount`, `scanErrors` (capped at 25), `categoryStats`, `topFolders` (top 10), `summary`, `errorMessage`.

Protected roots (Windows, Program Files, Program Files (x86), ProgramData), `$Recycle.Bin`, `System Volume Information`, `Recovery`, `$WinREAgent`, `Config.Msi`, and reparse points/symlinks are skipped. Access-denied and locked files are counted and skipped without interrupting the scan. Phase 3 finding scans reuse the shared `SafeDirectoryTraversal` helper and record their history in `scan_records` alongside drive scans (distinguished by `scanType`).

## Finding Scans (Phase 3)
All three finding scanners share the same background lifecycle: `POST .../scans` returns `202 Accepted` with a `Location` header to `GET .../scans/{scanId}`, `GET .../scans/{scanId}` returns live `ScanProgressDto`, `POST .../scans/{scanId}/cancel` cancels via a linked `CancellationToken` (`409 Conflict` if not active), and `GET .../scans/{scanId}/results` returns `ApiResponse<FindingsResultDto>` (`404 Not Found` if unavailable). Partial results are retained on cancellation. `FindingsResultDto` fields: `scanId`, `scanType`, `totalFlaggedBytes`, `totalResultCount`, `truncated`, `summary`, `entries` (`FileFindingDto[]`), `duplicateGroups` (`DuplicateGroupDto[]`), `categoryStats` (`StorageCategoryStat[]`). `FileFindingDto` contains `path`, `name`, `extension`, `sizeBytes`, `modifiedAtUtc`, `category`, `location`, `hashSha256`. All endpoints are **read-only**: no files are deleted, moved, or modified.

### Large File Finder
- `POST /api/large-files/scans` — body `{ "driveName": "C:", "minSizeBytes": 104857600 }` (size clamped to `1 KB..4 GB`; returns `400 Bad Request` for invalid or non-ready drives). Retains the top 500 largest files via a bounded priority queue.
- `GET /api/large-files/scans/{scanId}`
- `GET /api/large-files/scans/{scanId}/results`
- `POST /api/large-files/scans/{scanId}/cancel`

### Temporary Files Scanner
- `GET /api/temp-files/locations` — returns `ApiResponse<TempLocationDto[]>` (`name`, `path`, `isAvailable`) for allowlisted temp roots only (`User Temp`, `Local AppData Temp`, `Windows Temp`).
- `POST /api/temp-files/scans` — body `{ "scope": "All" | "UserTemp" | "WindowsTemp" }` (optional body defaults to `All`; any other scope returns `400 Bad Request`). Only allowlisted roots are traversed; reparse points and sensitive directory segments are skipped. Matches common temp extensions/patterns and retains up to 500 entries with temp location labels and category stats.
- `GET /api/temp-files/scans/{scanId}`
- `GET /api/temp-files/scans/{scanId}/results`
- `POST /api/temp-files/scans/{scanId}/cancel`

### Duplicate File Finder
- `POST /api/duplicates/scans` — body `{ "driveName": "C:", "minSizeBytes": 1048576, "maxFileSizeBytes": 536870912 }` (sizes clamped to `1 KB..4 GB`; returns `400 Bad Request` for invalid or non-ready drives). Groups by exact byte length first, then verifies with full SHA-256 — never name or size alone. Capped at 50,000 hash candidates, 100 groups, and 10 paths per group; files that change or cannot be hashed are counted and skipped safely.
- `GET /api/duplicates/scans/{scanId}`
- `GET /api/duplicates/scans/{scanId}/results`
- `POST /api/duplicates/scans/{scanId}/cancel`

## Safe Cleanup Manager (Phase 4)
Cleanup is **Recycle Bin only** and requires explicit confirmation. Every candidate is evaluated live against shared safety rules; permanent deletion is never supported (requests with `useRecycleBin: false` return `400 Bad Request`, and Recycle Bin failures never fall back to permanent delete).

Cleanup eligibility requires all of the following: a fully qualified local drive path with no traversal (`..`), wildcards, or invalid characters; not inside protected roots (`Windows`, `Program Files`, `Program Files (x86)`, `ProgramData`), `$Recycle.Bin`, `System Volume Information`, `Recovery`, `$WinREAgent`, or `Config.Msi`; not a reparse point/symbolic link or directory; inside a non-protected allowlisted user temp location (`User Temp`, `Local AppData Temp` - `Windows Temp` is protected from cleanup); a regular readable file matching `TemporaryFileRules`; and unchanged size/modified time since scanning. Windows Temp findings from Phase 3 are shown as `Protected` and cannot be selected.

### `GET /api/cleanup/candidates?scanId=...`
Returns `ApiResponse<CleanupCandidateDto[]>` with live eligibility (`Eligible`, `Protected`, `Inaccessible`, `Ineligible`) and reasons, based on a Phase 3 `scan_findings` document. When `scanId` is omitted, the most recent `TempFiles` scan findings are used. Unknown `scanId` returns `404 Not Found`. No files are selected automatically by the backend or frontend.

### `POST /api/cleanup/validate`
Read-only live revalidation of a `CleanupRequestDto` selection. Returns `ApiResponse<CleanupValidationDto>` with `validCount`, `invalidCount`, and per-item `CleanupCandidateDto` results. Never moves or deletes files.

### `POST /api/cleanup`
Starts a background Recycle Bin cleanup.
- Request body: `{ "scanId": ".", "confirm": true, "useRecycleBin": true, "items": [ { "path": "C:\\.\\scratch.tmp", "expectedSizeBytes": 1024, "expectedModifiedAtUtc": "2026-01-01T00:00:00Z" } ] }` (1-500 items).
- `confirm: true` and `useRecycleBin: true` are mandatory; unsafe/protected/ineligible paths return `400 Bad Request`; overlapping active cleanup paths return `409 Conflict`.
- Response: `202 Accepted` with `ApiResponse<CleanupProgressDto>` and `Location: /api/cleanup/{cleanupId}`.
- Each file is revalidated immediately before the Shell Recycle Bin call; changed, locked, missing, or access-denied files are skipped or reported as failures without ever being permanently deleted. Only files verified absent after the Recycle Bin operation are counted as succeeded.

### `GET /api/cleanup/{cleanupId}`
Returns live `ApiResponse<CleanupProgressDto>` (`cleanupId`, `scanId`, `status`, `filesRequested`, `filesProcessed`, `filesSucceeded`, `filesSkipped`, `filesFailed`, `bytesReclaimed`, `bytesBefore`, `bytesAfter`, `driveName`, `usedRecycleBin`, `startedAtUtc`, `completedAtUtc`, `summary`, `errorMessage`, `errors` capped at 25), or `404 Not Found`.

### `POST /api/cleanup/{cleanupId}/cancel`
Requests cancellation via linked `CancellationToken` (checked between files). Returns `200 OK` when requested, `409 Conflict` when not active. Partial results are preserved accurately.

### `GET /api/cleanup/{cleanupId}/result`
Returns `ApiResponse<CleanupResultDto>` final summary, or `404 Not Found`.

### `GET /api/cleanup/history?limit=20`
Returns recent cleanup metadata (`ApiResponse<CleanupProgressDto[]>`), `limit` clamped to `1..50`.

`bytesBefore` / `bytesAfter` reflect free space on affected drives around the operation. Because files in the Recycle Bin still occupy disk space until the bin is emptied, free space may not increase immediately; `bytesReclaimed` is the size of files verified moved to the bin.

## History (Phase 5)
Metadata-only scan and cleanup history. Missing/incomplete records are handled gracefully (no fabricated values). Filtering, sorting, counting, and pagination are executed in MongoDB via `$match`/`$addFields`/`$facet` so only the requested page is deserialized; canonical enum filters use equality to leverage compound indexes.

### `GET /api/history/scans`
Query params: `search`, `scanType` (`Drive|LargeFiles|TempFiles|Duplicates|All`), `status`, `sortBy` (`date|duration|results|type|status`), `sortDirection` (`asc|desc`), `page`, `pageSize`.

Returns `ApiResponse<PagedResultDto<ScanHistoryItemDto>>`.

### `GET /api/history/scans/{scanId}`
Returns `ApiResponse<ScanHistoryDetailDto>` with the scan record, progress DTO, and persisted findings (when available). Returns 404 when the scan record does not exist.

### `GET /api/history/cleanups`
Query params: `search`, `status`, `sortBy` (`date|size|files|status`), `sortDirection`, `page`, `pageSize`.

Returns `ApiResponse<PagedResultDto<CleanupHistoryItemDto>>`. `bytesReclaimed` is the verified recycled file size; `observedFreeSpaceChange` is present only when reliable before/after readings exist.

### `GET /api/history/cleanups/{cleanupId}`
Returns `ApiResponse<CleanupHistoryDetailDto>` including error samples and data-availability notes. Returns 404 when not found.

## Reports & Analytics (Phase 5)
Reports are built from the same real persisted data used by history/analytics and live drive readings. No unavailable values are estimated.

### `GET /api/reports`
Returns `ApiResponse<StorageReportDto>` with:
- live storage snapshot (when available)
- drive-wise latest completed drive-analysis reports
- category breakdown (latest completed drive analysis with categories)
- large/temp/duplicate summaries
- cleanup summary + recent operations (before/after only when reliable)
- historical summary and data notes

### `GET /api/reports/analytics`
Returns `ApiResponse<AnalyticsDto>` with storage-usage trend, scan activity, cleanup activity, recycled-size trend, category distribution, drive comparison, and historical summary.

### `GET /api/reports/export?format=csv|pdf`
Exports the same `StorageReportDto` as CSV or PDF (file download). `format` defaults to `csv`.
- CSV: UTF-8 with BOM, RFC 4180 escaping.
- PDF: dependency-free PDF 1.4 document (built-in Helvetica fonts).
- Exported values match the displayed report values and include generation timestamp and data notes.

## Settings (Phase 5)
MongoDB-backed persistent settings (`app_settings`, key `default`). No secrets or file contents are stored.

### `GET /api/settings`
Returns persisted settings, or safe defaults for first-time users.

### `PUT /api/settings`
Validates and persists settings. Safety guarantees cannot be disabled (`confirmBeforeCleanup`, `sendToRecycleBin`, `protectSystemFiles` must remain `true`).

Request body (example):
```json
{
  "confirmBeforeCleanup": true,
  "sendToRecycleBin": true,
  "protectSystemFiles": true,
  "requireExplicitAcknowledgement": true,
  "showCleanupWarnings": true,
  "largeFileThresholdBytes": 104857600,
  "duplicateMinSizeBytes": 1048576,
  "defaultTempScanScope": "All",
  "defaultDriveName": "C:",
  "dashboardRefreshSeconds": 60,
  "showCategoryChart": true,
  "showRecentScans": true,
  "defaultReportFormat": "csv",
  "defaultHistoryPageSize": 20,
  "includeErrorSamplesInReports": false,
  "enableAnimations": true,
  "reducedMotion": false
}
```

Validation highlights:
- `largeFileThresholdBytes` / `duplicateMinSizeBytes`: 1 KB to 4 GB.
- `defaultTempScanScope`: `All | UserTemp | WindowsTemp`.
- `defaultDriveName`: optional Windows drive letter (`C:`) or null.
- `dashboardRefreshSeconds`: `0` (manual) or `15..300`.
- `defaultHistoryPageSize`: clamped to `5..50`.
- `defaultReportFormat`: `csv | pdf`.

## Error Handling
Errors are returned as `application/problem+json` (RFC 7807-style ProblemDetails) with a `traceId` extension. Client-facing messages are sanitized (no stack traces or connection strings); unexpected server errors return a generic `500` message.

## Security Notes
- API is loopback-only and unauthenticated by design for the local desktop model; non-loopback startup URLs and non-loopback MongoDB connection strings are rejected.
- CORS allows only `http://localhost:5173`, `http://127.0.0.1:5173`, and the packaged Electron `file://` origin (`null`).
- Phase 1–3 scan endpoints are strictly read-only; temp scanning is restricted to validated allowlisted temp roots.
- Cleanup accepts only explicitly selected, revalidated file paths inside non-protected user temp locations, checks reparse points in every parent path segment, and sends files to the Windows Recycle Bin via `SHFileOperationW` (`FOF_ALLOWUNDO`), never permanent deletion.
- Overlapping active cleanups are rejected with `409 Conflict`, and cancellation is checked between files without permanent fallback.
