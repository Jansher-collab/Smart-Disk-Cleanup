export type CleanupEligibility = "Eligible" | "Protected" | "Inaccessible" | "Ineligible";

export type CleanupStatus =
  | "Pending"
  | "Running"
  | "Completed"
  | "Cancelled"
  | "Failed"
  | "PartiallyCompleted";

export type CleanupCandidate = {
  path: string;
  name: string;
  extension: string;
  sizeBytes: number;
  modifiedAtUtc: string;
  category: string;
  location?: string | null;
  scanId?: string | null;
  scanType?: string | null;
  eligibility: CleanupEligibility;
  reason?: string | null;
};

export type CleanupRequestItem = {
  path: string;
  expectedSizeBytes: number;
  expectedModifiedAtUtc: string;
};

export type CleanupRequest = {
  scanId?: string | null;
  items: CleanupRequestItem[];
  confirm: boolean;
  useRecycleBin: boolean;
};

export type CleanupProgress = {
  cleanupId: string;
  scanId?: string | null;
  status: CleanupStatus;
  driveName?: string | null;
  filesRequested: number;
  filesProcessed: number;
  filesSucceeded: number;
  filesSkipped: number;
  filesFailed: number;
  bytesReclaimed: number;
  bytesBefore: number;
  bytesAfter: number;
  usedRecycleBin: boolean;
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  summary?: string | null;
  errorMessage?: string | null;
  errors: string[];
};

export type CleanupResult = Omit<CleanupProgress, "filesProcessed">;

export type CleanupValidation = {
  validCount: number;
  invalidCount: number;
  items: CleanupCandidate[];
};
