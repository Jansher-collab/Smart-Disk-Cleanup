import { create } from "zustand";
import { findingScansService } from "../services/findingScansService";
import type { FindingsResult, FindingScanType } from "../types/findings";
import type { ScanProgress } from "../types/storage";

type FindingScanState = {
  scanType: FindingScanType | null;
  progress: ScanProgress | null;
  results: FindingsResult | null;
  starting: boolean;
  cancelling: boolean;
  loadingResults: boolean;
  error: string | null;

  startScan: (scanType: FindingScanType, launch: () => Promise<ScanProgress>) => Promise<ScanProgress | null>;
  pollProgress: () => Promise<void>;
  cancelActiveScan: () => Promise<void>;
  loadResults: () => Promise<void>;
  clearScan: () => void;
  dismissError: () => void;
};

function isActive(status: string): boolean {
  return status === "Pending" || status === "Running";
}

function toMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

export const useFindingScanStore = create<FindingScanState>((set, get) => ({
  scanType: null,
  progress: null,
  results: null,
  starting: false,
  cancelling: false,
  loadingResults: false,
  error: null,

  startScan: async (scanType, launch) => {
    set({ starting: true, error: null, results: null });
    try {
      const progress = await launch();
      set({ scanType, progress });
      return progress;
    } catch (error) {
      set({ error: toMessage(error, "Unable to start the scan.") });
      return null;
    } finally {
      set({ starting: false });
    }
  },

  pollProgress: async () => {
    const { scanType, progress } = get();
    if (!scanType || !progress) return;

    try {
      const updated = await findingScansService.getProgress(scanType, progress.scanId);
      const current = get().progress;
      if (!updated || current?.scanId !== progress.scanId || get().scanType !== scanType) return;
      if (!isActive(current.status) && isActive(updated.status)) return;

      set({ progress: updated });
      if (!isActive(updated.status) && get().results?.scanId !== updated.scanId) {
        await get().loadResults();
      }
    } catch (error) {
      set({ error: toMessage(error, "Unable to read scan progress.") });
    }
  },

  cancelActiveScan: async () => {
    const { scanType, progress } = get();
    if (!scanType || !progress) return;

    set({ cancelling: true, error: null });
    try {
      await findingScansService.cancelScan(scanType, progress.scanId);
      const updated = await findingScansService.getProgress(scanType, progress.scanId);
      if (updated && get().progress?.scanId === progress.scanId) {
        set({ progress: updated });
      }
    } catch (error) {
      set({ error: toMessage(error, "Unable to cancel the scan.") });
    } finally {
      set({ cancelling: false });
    }
  },

  loadResults: async () => {
    const { scanType, progress } = get();
    if (!scanType || !progress || get().loadingResults) return;

    set({ loadingResults: true });
    try {
      const results = await findingScansService.getResults(scanType, progress.scanId);
      if (get().progress?.scanId === progress.scanId) {
        set({ results });
      }
    } catch (error) {
      set({ error: toMessage(error, "Unable to load scan results.") });
    } finally {
      set({ loadingResults: false });
    }
  },

  clearScan: () => set({ progress: null, results: null, error: null }),
  dismissError: () => set({ error: null }),
}));
