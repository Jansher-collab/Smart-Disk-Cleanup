export type DriveInfo = {
  name: string;
  label: string;
  rootPath: string;
  driveType: string;
  driveFormat: string;
  isReady: boolean;
  isSystemDrive: boolean;
  totalBytes: number;
  usedBytes: number;
  freeBytes: number;
  usagePercent: number;
};

export type StorageSummary = {
  totalBytes: number;
  usedBytes: number;
  freeBytes: number;
  usagePercent: number;
  driveCount: number;
  readyDriveCount: number;
  generatedAtUtc: string;
  drives: DriveInfo[];
};

export type CategoryStat = {
  category: string;
  bytes: number;
  files: number;
  percent: number;
};

export type FolderStat = {
  path: string;
  bytes: number;
  files: number;
  skipped: number;
};

export type ScanStatus = "Pending" | "Running" | "Completed" | "Cancelled" | "Failed";

export type ScanProgress = {
  scanId: string;
  scanType: "Drive" | "LargeFiles" | "TempFiles" | "Duplicates";
  minFileSizeBytes: number;
  resultCount: number;
  drive?: string | null;
  rootPath?: string | null;
  driveLabel?: string | null;
  driveType?: string | null;
  driveFormat?: string | null;
  driveTotalBytes: number;
  driveUsedBytes: number;
  driveFreeBytes: number;
  usagePercent: number;
  status: ScanStatus;
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  totalFilesScanned: number;
  directoriesScanned: number;
  totalBytesScanned: number;
  errorCount: number;
  scanErrors: string[];
  categoryStats: CategoryStat[];
  topFolders: FolderStat[];
  summary?: string | null;
  errorMessage?: string | null;
};
