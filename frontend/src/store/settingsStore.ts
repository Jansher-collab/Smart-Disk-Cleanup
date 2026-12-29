import { create } from "zustand";
import { settingsService } from "../services/settingsService";
import type { AppSettings } from "../types/phase5";

type SettingsState = {
  settings: AppSettings | null;
  loading: boolean;
  saving: boolean;
  error: string | null;
  loaded: boolean;
  loadSettings: () => Promise<void>;
  saveSettings: (next: AppSettings) => Promise<boolean>;
  clearError: () => void;
};

function toMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

export const useSettingsStore = create<SettingsState>((set) => ({
  settings: null,
  loading: false,
  saving: false,
  error: null,
  loaded: false,

  loadSettings: async () => {
    set({ loading: true, error: null });
    try {
      const settings = await settingsService.get();
      set({ settings, loaded: true });
    } catch (error) {
      // Keep safe defaults in UI if API/Mongo is unavailable.
      set({
        loaded: true,
        error: toMessage(error, "Unable to load settings. Safe defaults are shown."),
        settings: {
          key: "default",
          confirmBeforeCleanup: true,
          sendToRecycleBin: true,
          protectSystemFiles: true,
          requireExplicitAcknowledgement: true,
          showCleanupWarnings: true,
          largeFileThresholdBytes: 100 * 1024 * 1024,
          duplicateMinSizeBytes: 1 * 1024 * 1024,
          defaultTempScanScope: "All",
          defaultDriveName: null,
          dashboardRefreshSeconds: 60,
          showCategoryChart: true,
          showRecentScans: true,
          defaultReportFormat: "csv",
          defaultHistoryPageSize: 20,
          includeErrorSamplesInReports: false,
          enableAnimations: true,
          reducedMotion: false,
        },
      });
    } finally {
      set({ loading: false });
    }
  },

  saveSettings: async (next) => {
    set({ saving: true, error: null });
    try {
      const saved = await settingsService.update(next);
      set({ settings: saved, loaded: true });
      return true;
    } catch (error) {
      set({ error: toMessage(error, "Unable to save settings.") });
      return false;
    } finally {
      set({ saving: false });
    }
  },

  clearError: () => set({ error: null }),
}));
