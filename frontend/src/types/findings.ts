import type { CategoryStat } from "./storage";

export type FindingScanType = "large-files" | "temp-files" | "duplicates";

export type FileFinding = {
  path: string;
  name: string;
  extension: string;
  sizeBytes: number;
  modifiedAtUtc: string;
  category: string;
  location?: string | null;
  hashSha256?: string | null;
};

export type DuplicateGroup = {
  hashSha256: string;
  sizeBytes: number;
  totalBytes: number;
  redundantBytes: number;
  files: FileFinding[];
};

export type FindingsResult = {
  scanId: string;
  scanType: string;
  totalFlaggedBytes: number;
  totalResultCount: number;
  truncated: boolean;
  summary?: string | null;
  entries: FileFinding[];
  duplicateGroups: DuplicateGroup[];
  categoryStats: CategoryStat[];
};

export type TempLocation = {
  name: string;
  path: string;
  isAvailable: boolean;
};

export type LargeFileScanRequest = {
  driveName: string;
  minSizeBytes: number;
};

export type TempFileScanRequest = {
  scope: "All" | "UserTemp" | "WindowsTemp";
};

export type DuplicateScanRequest = {
  driveName: string;
  minSizeBytes: number;
  maxFileSizeBytes: number;
};
