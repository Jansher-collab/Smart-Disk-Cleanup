import { apiClient } from "./apiClient";
import type { ApiResponse } from "../types/api";
import type { AppSettings } from "../types/phase5";

export const settingsService = {
  async get(): Promise<AppSettings> {
    const { data } = await apiClient.get<ApiResponse<AppSettings>>("/api/settings");
    if (!data.data) throw new Error("Settings were not returned by the server.");
    return data.data;
  },

  async update(settings: AppSettings): Promise<AppSettings> {
    const { data } = await apiClient.put<ApiResponse<AppSettings>>("/api/settings", settings);
    if (!data.data) throw new Error("Updated settings were not returned by the server.");
    return data.data;
  },
};
