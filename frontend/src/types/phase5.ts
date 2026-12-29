import type { CategoryStat, DriveInfo, ScanProgress } from "./storage";
import type { FileFinding } from "./findings";
import type { CleanupStatus } from "./cleanup";

export type AppSettings = {
  key: string;
  confirmBeforeCleanup: boolean;
  sendToRecycleBin: boolean;
  protectSystemFiles: boolean;
  requireExplicitAcknowledgement: boolean;
  showCleanupWarnings: boolean;
  largeFileThresholdBytes: number;
  duplicateMinSizeBytes: number;
  defaultTempScanScope: "All" | "UserTemp" | "WindowsTemp";
  defaultDriveName?: string | null;
  dashboardRefreshSeconds: number;
  showCategoryChart: boolean;
  showRecentScans: boolean;
  defaultReportFormat: "csv" | "pdf";
  defaultHistoryPageSize: number;
  includeErrorSamplesInReports: boolean;
  enableAnimations: boolean;
  reducedMotion: boolean;
  updatedAtUtc?: string | null;
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

export type ScanHistoryItem = {
  scanId: string;
  scanType: string;
  status: string;
  drive?: string | null;
  rootPath?: string | null;
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  durationSeconds?: number | null;
  resultCount: number;
  totalBytesFlagged: number;
  totalFilesScanned: number;
  totalBytesScanned: number;
  errorCount: number;
  driveTotalBytes?: number | null;
  driveUsedBytes?: number | null;
  driveFreeBytes?: number | null;
  usagePercent?: number | null;
  isPartial: boolean;
  summary?: string | null;
  errorMessage?: string | null;
};

export type ScanHistoryDetail = {
  item: ScanHistoryItem;
  scan: ScanProgress;
  findings?: {
    scanId: string;
    scanType: string;
    totalFlaggedBytes: number;
    totalResultCount: number;
    truncated: boolean;
    summary?: string | null;
    entries: FileFinding[];
    duplicateGroups: {
      hashSha256: string;
      sizeBytes: number;
      totalBytes: number;
      redundantBytes: number;
      files: FileFinding[];
    }[];
    categoryStats: CategoryStat[];
  } | null;
  dataAvailabilityNote?: string | null;
};

export type CleanupHistoryItem = {
  cleanupId: string;
  scanId?: string | null;
  status: CleanupStatus | string;
  driveName?: string | null;
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  durationSeconds?: number | null;
  filesRequested: number;
  filesProcessed: number;
  filesSucceeded: number;
  filesSkipped: number;
  filesFailed: number;
  bytesReclaimed: number;
  bytesBefore?: number | null;
  bytesAfter?: number | null;
  observedFreeSpaceChange?: number | null;
  usedRecycleBin: boolean;
  isPartial: boolean;
  errorSampleCount: number;
  summary?: string | null;
  errorMessage?: string | null;
};

export type CleanupHistoryDetail = {
  item: CleanupHistoryItem;
  errorSamples: string[];
  notes?: string | null;
  dataAvailabilityNote?: string | null;
};

export type StorageReport = {
  generatedAtUtc: string;
  liveStorage?: {
    generatedAtUtc: string;
    totalBytes: number;
    usedBytes: number;
    freeBytes: number;
    usagePercent: number;
    driveCount: number;
    readyDriveCount: number;
    drives: DriveInfo[];
  } | null;
  driveReports: {
    drive: string;
    driveLabel?: string | null;
    scanId: string;
    scannedAtUtc?: string | null;
    totalBytes?: number | null;
    usedBytes?: number | null;
    freeBytes?: number | null;
    usagePercent?: number | null;
    filesScanned: number;
    bytesScanned: number;
    categoryStats: CategoryStat[];
    topFolders: { path: string; bytes: number; files: number; skipped: number }[];
  }[];
  categoryBreakdown?: {
    sourceScanId: string;
    sourceScannedAtUtc?: string | null;
    categories: CategoryStat[];
  } | null;
  largeFilesSummary?: FindingSummary | null;
  tempFilesSummary?: FindingSummary | null;
  duplicatesSummary?: {
    scanId: string;
    scannedAtUtc?: string | null;
    groupCount: number;
    duplicateFileCount: number;
    redundantBytes: number;
    truncated: boolean;
    findingsAvailable: boolean;
    summary?: string | null;
  } | null;
  cleanupSummary: {
    operationCount: number;
    filesSucceeded: number;
    filesSkipped: number;
    filesFailed: number;
    bytesReclaimed: number;
    reliableBeforeAfterCount: number;
  };
  cleanupOperations: {
    cleanupId: string;
    scanId?: string | null;
    status: string;
    driveName?: string | null;
    startedAtUtc?: string | null;
    completedAtUtc?: string | null;
    filesSucceeded: number;
    filesSkipped: number;
    filesFailed: number;
    bytesReclaimed: number;
    bytesBefore?: number | null;
    bytesAfter?: number | null;
    observedFreeSpaceChange?: number | null;
    errorSamples: string[];
    summary?: string | null;
  }[];
  historicalSummary: HistoricalSummary;
  notes: string[];
};

export type FindingSummary = {
  scanId: string;
  scanType: string;
  scannedAtUtc?: string | null;
  resultCount: number;
  totalFlaggedBytes: number;
  minSizeBytes?: number | null;
  truncated: boolean;
  findingsAvailable: boolean;
  summary?: string | null;
  topFiles: FileFinding[];
};

export type HistoricalSummary = {
  scanCount: number;
  cleanupCount: number;
  scansByType: Record<string, number>;
  scansByStatus: Record<string, number>;
  cleanupsByStatus: Record<string, number>;
  oldestRecordUtc?: string | null;
  newestRecordUtc?: string | null;
  hasHistory: boolean;
};

export type AnalyticsData = {
  generatedAtUtc: string;
  hasData: boolean;
  historicalSummary: HistoricalSummary;
  storageUsageTrend: {
    date: string;
    scanId: string;
    drive: string;
    scannedAtUtc?: string | null;
    totalBytes: number;
    usedBytes: number;
    freeBytes: number;
    usagePercent: number;
  }[];
  scanActivity: { date: string; total: number; byType: Record<string, number> }[];
  cleanupActivity: {
    date: string;
    operations: number;
    filesSucceeded: number;
    filesSkipped: number;
    filesFailed: number;
    bytesReclaimed: number;
  }[];
  recycledSizeTrend: { date: string; bytesReclaimed: number; operations: number }[];
  categoryDistribution: CategoryStat[];
  driveComparison: {
    name: string;
    label: string;
    totalBytes: number;
    usedBytes: number;
    freeBytes: number;
    usagePercent: number;
    isReady: boolean;
  }[];
  notes: string[];
};
