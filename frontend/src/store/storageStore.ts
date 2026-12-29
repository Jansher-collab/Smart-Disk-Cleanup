import { create } from "zustand";
import { storageService } from "../services/storageService";
import type { DriveInfo, ScanProgress, StorageSummary } from "../types/storage";

type OverviewOptions = { silent?: boolean };

type StorageState = {
  summary: StorageSummary | null;
  drives: DriveInfo[];
  recentScans: ScanProgress[];
  activeScan: ScanProgress | null;
  selectedDriveName: string | null;
  loading: boolean;
  refreshing: boolean;
  starting: boolean;
  cancelling: boolean;
  error: string | null;
  scanError: string | null;
  lastUpdatedUtc: string | null;

  loadOverview: (options?: OverviewOptions) => Promise<void>;
  selectDrive: (driveName: string | null) => void;
  startScan: (driveName: string) => Promise<ScanProgress | null>;
  cancelActiveScan: () => Promise<void>;
  pollActiveScan: () => Promise<void>;
  loadScanById: (scanId: string) => Promise<ScanProgress | null>;
  clearActiveScan: () => void;
};

function isActiveStatus(status: string): boolean {
  return status === "Pending" || status === "Running";
}

function toMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

function upsertScan(scans: ScanProgress[], scan: ScanProgress): ScanProgress[] {
  const existing = scans.filter((s) => s.scanId !== scan.scanId);
  return [scan, ...existing].slice(0, 20);
}

export const useStorageStore = create<StorageState>((set, get) => ({
  summary: null,
  drives: [],
  recentScans: [],
  activeScan: null,
  selectedDriveName: null,
  loading: true,
  refreshing: false,
  starting: false,
  cancelling: false,
  error: null,
  scanError: null,
  lastUpdatedUtc: null,

  loadOverview: async (options = {}) => {
    const { silent = false } = options;
    set({
      loading: silent ? get().loading : true,
      refreshing: silent ? get().refreshing : get().summary !== null,
      error: null,
    });

    try {
      const [summary, recentScans] = await Promise.all([
        storageService.getSummary(),
        storageService.getRecentScans(20),
      ]);

      const currentActive = get().activeScan;
      const inProgress = recentScans.find((s) => isActiveStatus(s.status));
      const activeScan =
        currentActive && isActiveStatus(currentActive.status)
          ? currentActive
          : inProgress ?? (currentActive && !isActiveStatus(currentActive.status) ? currentActive : null);

      set({
        summary,
        drives: summary?.drives ?? [],
        recentScans,
        activeScan,
        lastUpdatedUtc: new Date().toISOString(),
        error: null,
      });
    } catch (error) {
      set({ error: toMessage(error, "Unable to load storage information.") });
    } finally {
      set({ loading: false, refreshing: false });
    }
  },

  selectDrive: (driveName) => set({ selectedDriveName: driveName }),

  startScan: async (driveName) => {
    set({ starting: true, scanError: null });
    try {
      const scan = await storageService.startScan(driveName);
      set({
        activeScan: scan,
        selectedDriveName: scan.drive ?? driveName,
        recentScans: upsertScan(get().recentScans, scan),
      });

      // Keep the recent list fresh without flashing the whole dashboard.
      storageService
        .getRecentScans(20)
        .then((scans) => set({ recentScans: scans }))
        .catch(() => {
          // The active scan already reflects the new record.
        });

      return scan;
    } catch (error) {
      set({ scanError: toMessage(error, "Unable to start the drive analysis.") });
      return null;
    } finally {
      set({ starting: false });
    }
  },

  cancelActiveScan: async () => {
    const scanId = get().activeScan?.scanId;
    if (!scanId) return;

    set({ cancelling: true, scanError: null });
    try {
      await storageService.cancelScan(scanId);
      await get().pollActiveScan();
    } catch (error) {
      set({ scanError: toMessage(error, "Unable to cancel the scan.") });
    } finally {
      set({ cancelling: false });
    }
  },

  pollActiveScan: async () => {
    const scanId = get().activeScan?.scanId;
    if (!scanId) return;

    try {
      const updated = await storageService.getScan(scanId);
      const current = get().activeScan;
      if (!updated || current?.scanId !== scanId) return;
      if (!isActiveStatus(current.status) && isActiveStatus(updated.status)) return;

      set({
        activeScan: updated,
        recentScans: upsertScan(get().recentScans, updated),
      });
    } catch (error) {
      set({ scanError: toMessage(error, "Unable to read scan progress.") });
    }
  },

  loadScanById: async (scanId) => {
    set({ scanError: null });
    try {
      const scan = await storageService.getScan(scanId);
      if (scan) set({ activeScan: scan });
      return scan ?? null;
    } catch (error) {
      set({ scanError: toMessage(error, "Unable to load that scan.") });
      return null;
    }
  },

  clearActiveScan: () => set({ activeScan: null, scanError: null }),
}));
