# Database Design

## Database
- **Name:** `SmartDiskCleanupDB`
- **Connection:** `mongodb://localhost:27017` (local)
- **Driver:** MongoDB.Driver

## Principles
- Store **metadata only**. Never store actual file contents.
- Keep records small and auditable.
- Prefer explicit timestamps (UTC).
- Use safe defaults for cleanup-related settings.

## Collections

### `scan_records` (`ScanRecord`)
Stores metadata for all scan runs — drive analysis and Phase 3 finding scans. Never stores file contents or file path lists beyond capped error samples and top-folder aggregates.
- `_id` (ObjectId string, generated per scan)
- `scanType` (`Drive` default, `LargeFiles`, `TempFiles`, `Duplicates`)
- `minFileSizeBytes`, `resultCount` (finding scans)
- `drive`, `rootPath`, `driveLabel`, `driveType`, `driveFormat`
- `driveTotalBytes`, `driveUsedBytes`, `driveFreeBytes`, `usagePercent`
- `status` (Pending/Running/Completed/Cancelled/Failed)
- `startedAtUtc`, `completedAtUtc`
- `totalFilesScanned`, `directoriesScanned`, `totalBytesScanned`, `totalBytesFlagged`
- `errorCount`, `scanErrors` (up to 25 "reason: path" samples)
- `categoryStats` (`StorageCategoryStat[]`: category, bytes, files, percent)
- `topFolders` (`FolderUsageStat[]`: path, bytes, files, skipped; top 10)
- `summary`, `errorMessage`
- `createdAtUtc`, `updatedAtUtc`

### `scan_findings` (`ScanFindingDocument`)
Stores capped per-scan finding metadata for Phase 3 scans so `scan_records` history stays lightweight. Never stores file contents.
- `_id` (ObjectId string)
- `scanId` (string, unique index pointing to `scan_records._id`)
- `scanType` (`LargeFiles`, `TempFiles`, `Duplicates`)
- `totalFlaggedBytes`, `totalResultCount`, `truncated`, `summary`
- `entries` (`FileFindingDto[]`: path, name, extension, sizeBytes, modifiedAtUtc, category, location, hashSha256; up to 500)
- `duplicateGroups` (`DuplicateGroupDto[]`: hashSha256, sizeBytes, totalBytes, redundantBytes, files; up to 100 groups × 10 files)
- `categoryStats` (`StorageCategoryStat[]`)
- `createdAtUtc`, `updatedAtUtc`

### `cleanup_records` (`CleanupRecord`)
Stores metadata and summarized outcomes for Recycle Bin cleanup operations. Never stores file contents.
- `_id` (ObjectId string)
- `scanId` (string?)
- `status` (Pending/Running/Completed/Cancelled/Failed/PartiallyCompleted)
- `startedAtUtc`, `completedAtUtc`
- `driveName` (string?)
- `filesRequested`, `filesProcessed`, `filesDeleted` (= files verified moved to Recycle Bin), `filesSkipped`, `filesFailed`
- `bytesReclaimed`, `bytesBefore`, `bytesAfter`
- `usedRecycleBin` (always true)
- `cleanupErrors` (up to 25 "Skipped/Failed (reason): path" samples)
- `notes`, `summary`, `errorMessage`
- `createdAtUtc`, `updatedAtUtc`

### `app_settings` (`AppSettingsDocument`)
Stores persisted application preferences (single keyed document, `key = "default"`). Metadata only; no secrets or file contents.
- `_id` (string, same as `key`, default `default`)
- `key` (unique, default `default`)
- Safety (enforced): `confirmBeforeCleanup` (true), `sendToRecycleBin` (true), `protectSystemFiles` (true)
- Cleanup UX: `requireExplicitAcknowledgement` (true), `showCleanupWarnings` (true)
- Scan defaults: `largeFileThresholdBytes` (default 104857600 / 100 MB), `duplicateMinSizeBytes` (default 1048576 / 1 MB), `defaultTempScanScope` (`All|UserTemp|WindowsTemp`), `defaultDriveName` (nullable)
- Dashboard: `dashboardRefreshSeconds` (0 = manual, else 15-300), `showCategoryChart`, `showRecentScans`
- Reports/history: `defaultReportFormat` (`csv|pdf`), `defaultHistoryPageSize` (5-50), `includeErrorSamplesInReports`
- Appearance: `enableAnimations`, `reducedMotion`
- `createdAtUtc`, `updatedAtUtc`

## Future Collections (Planned)
- `file_candidates` (explicit user-selected cleanup candidates, metadata only) - if needed beyond current scan-findings flow
- `reports` (materialized report snapshots) - current Phase 5 reports are generated on demand from persisted metadata

## Indexing
Created by `MongoDbInitializer` on startup:
- `scan_records.createdAtUtc` desc - `idx_scan_records_created_desc`
- `scan_records.scanType` asc + `createdAtUtc` desc - `idx_scan_records_type_created_desc`
- `scan_records.status` asc + `createdAtUtc` desc - `idx_scan_records_status_created_desc` (history filters)
- `scan_findings.scanId` asc (unique) - `idx_scan_findings_scan_id`
- `cleanup_records.createdAtUtc` desc - `idx_cleanup_records_created_desc`
- `cleanup_records.status` asc + `createdAtUtc` desc - `idx_cleanup_records_status_created_desc` (history filters)
- `app_settings.key` asc (unique) - `idx_app_settings_key_unique`
