import { create } from "zustand";
import { cleanupService } from "../services/cleanupService";
import type {
  CleanupCandidate,
  CleanupProgress,
  CleanupRequestItem,
} from "../types/cleanup";

type CleanupState = {
  candidates: CleanupCandidate[];
  selected: Record<string, CleanupRequestItem>;
  scanId: string | null;
  loadingCandidates: boolean;
  candidatesError: string | null;
  progress: CleanupProgress | null;
  history: CleanupProgress[];
  confirmOpen: boolean;
  starting: boolean;
  cancelling: boolean;
  error: string | null;

  loadCandidates: (scanId?: string) => Promise<void>;
  toggleCandidate: (candidate: CleanupCandidate) => void;
  selectAllEligible: () => void;
  clearSelection: () => void;
  openConfirm: () => void;
  closeConfirm: () => void;
  startCleanup: () => Promise<void>;
  pollProgress: () => Promise<void>;
  cancelCleanup: () => Promise<void>;
  loadHistory: (limit?: number) => Promise<void>;
  clearProgress: () => void;
  dismissError: () => void;
};

function toMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

function isActive(status: string): boolean {
  return status === "Pending" || status === "Running";
}

export const useCleanupStore = create<CleanupState>((set, get) => ({
  candidates: [],
  selected: {},
  scanId: null,
  loadingCandidates: false,
  candidatesError: null,
  progress: null,
  history: [],
  confirmOpen: false,
  starting: false,
  cancelling: false,
  error: null,

  loadCandidates: async (scanId) => {
    set({ loadingCandidates: true, candidatesError: null, selected: {}, scanId: scanId ?? null });
    try {
      const candidates = await cleanupService.getCandidates(scanId);
      if (get().scanId === (scanId ?? null)) {
        set({ candidates });
      }
    } catch (error) {
      set({ candidatesError: toMessage(error, "Unable to load cleanup candidates.") });
    } finally {
      set({ loadingCandidates: false });
    }
  },

  toggleCandidate: (candidate) => {
    if (candidate.eligibility !== "Eligible") return;
    set((state) => {
      const next = { ...state.selected };
      if (next[candidate.path]) delete next[candidate.path];
      else {
        next[candidate.path] = {
          path: candidate.path,
          expectedSizeBytes: candidate.sizeBytes,
          expectedModifiedAtUtc: candidate.modifiedAtUtc,
        };
      }
      return { selected: next };
    });
  },

  selectAllEligible: () => {
    const selected: Record<string, CleanupRequestItem> = {};
    for (const candidate of get().candidates) {
      if (candidate.eligibility !== "Eligible") continue;
      selected[candidate.path] = {
        path: candidate.path,
        expectedSizeBytes: candidate.sizeBytes,
        expectedModifiedAtUtc: candidate.modifiedAtUtc,
      };
    }
    set({ selected });
  },

  clearSelection: () => set({ selected: {} }),
  openConfirm: () => set({ confirmOpen: true }),
  closeConfirm: () => set({ confirmOpen: false }),

  startCleanup: async () => {
    const { selected, scanId } = get();
    const items = Object.values(selected);
    if (items.length === 0) return;

    set({ starting: true, error: null });
    try {
      const progress = await cleanupService.startCleanup({
        scanId,
        items,
        confirm: true,
        useRecycleBin: true,
      });
      set({ progress, confirmOpen: false, selected: {} });
      await get().loadHistory();
    } catch (error) {
      set({ error: toMessage(error, "Unable to start the cleanup.") });
    } finally {
      set({ starting: false });
    }
  },

  pollProgress: async () => {
    const currentId = get().progress?.cleanupId;
    if (!currentId) return;

    try {
      const updated = await cleanupService.getProgress(currentId);
      if (!updated || get().progress?.cleanupId !== currentId) return;
      const wasActive = isActive(get().progress?.status ?? "");
      if (!wasActive && isActive(updated.status)) return;

      set({ progress: updated });
      if (!isActive(updated.status)) await get().loadHistory();
    } catch (error) {
      set({ error: toMessage(error, "Unable to read cleanup progress.") });
    }
  },

  cancelCleanup: async () => {
    const cleanupId = get().progress?.cleanupId;
    if (!cleanupId) return;

    set({ cancelling: true, error: null });
    try {
      await cleanupService.cancelCleanup(cleanupId);
      const updated = await cleanupService.getProgress(cleanupId);
      if (updated && get().progress?.cleanupId === cleanupId) {
        set({ progress: updated });
      }
    } catch (error) {
      set({ error: toMessage(error, "Unable to cancel the cleanup.") });
    } finally {
      set({ cancelling: false });
    }
  },

  loadHistory: async (limit = 10) => {
    try {
      const history = await cleanupService.getHistory(limit);
      set({ history });
    } catch {
      // Keep the last known history if MongoDB is temporarily unavailable.
    }
  },

  clearProgress: () => set({ progress: null }),
  dismissError: () => set({ error: null }),
}));
