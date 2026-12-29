import { apiClient } from "./apiClient";
import type { ApiResponse, HealthResponse, SystemInfo } from "../types/api";

export const systemService = {
  async getInfo(): Promise<SystemInfo | null> {
    const { data } = await apiClient.get<ApiResponse<SystemInfo>>("/api/system/info");
    return data.data ?? null;
  },

  async getHealth(): Promise<HealthResponse | null> {
    const { data } = await apiClient.get<HealthResponse>("/health");
    return data ?? null;
  },
};
