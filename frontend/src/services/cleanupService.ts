import { apiClient } from "./apiClient";
import type { ApiResponse } from "../types/api";
import type {
  CleanupCandidate,
  CleanupProgress,
  CleanupRequest,
  CleanupResult,
  CleanupValidation,
} from "../types/cleanup";

function requireData<T>(data: T | undefined | null, fallback: string): T {
  if (!data) throw new Error(fallback);
  return data;
}

export const cleanupService = {
  async getCandidates(scanId?: string): Promise<CleanupCandidate[]> {
    const { data } = await apiClient.get<ApiResponse<CleanupCandidate[]>>("/api/cleanup/candidates", {
      params: scanId ? { scanId } : undefined,
    });
    return data.data ?? [];
  },

  async validate(request: CleanupRequest): Promise<CleanupValidation> {
    const { data } = await apiClient.post<ApiResponse<CleanupValidation>>(
      "/api/cleanup/validate",
      request
    );
    return requireData(data.data, "Failed to validate the selected files.");
  },

  async startCleanup(request: CleanupRequest): Promise<CleanupProgress> {
    const { data } = await apiClient.post<ApiResponse<CleanupProgress>>("/api/cleanup", request);
    return requireData(data.data, "Failed to start the cleanup.");
  },

  async getProgress(cleanupId: string): Promise<CleanupProgress | null> {
    const { data } = await apiClient.get<ApiResponse<CleanupProgress>>(
      `/api/cleanup/${encodeURIComponent(cleanupId)}`
    );
    return data.data ?? null;
  },

  async cancelCleanup(cleanupId: string): Promise<void> {
    await apiClient.post(`/api/cleanup/${encodeURIComponent(cleanupId)}/cancel`);
  },

  async getResult(cleanupId: string): Promise<CleanupResult | null> {
    const { data } = await apiClient.get<ApiResponse<CleanupResult>>(
      `/api/cleanup/${encodeURIComponent(cleanupId)}/result`
    );
    return data.data ?? null;
  },

  async getHistory(limit = 10): Promise<CleanupProgress[]> {
    const { data } = await apiClient.get<ApiResponse<CleanupProgress[]>>("/api/cleanup/history", {
      params: { limit },
    });
    return data.data ?? [];
  },
};
