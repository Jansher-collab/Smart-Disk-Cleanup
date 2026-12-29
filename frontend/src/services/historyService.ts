import { apiClient } from "./apiClient";
import type { ApiResponse } from "../types/api";
import type {
  CleanupHistoryDetail,
  CleanupHistoryItem,
  PagedResult,
  ScanHistoryDetail,
  ScanHistoryItem,
} from "../types/phase5";

export type ScanHistoryQuery = {
  search?: string;
  scanType?: string;
  status?: string;
  sortBy?: string;
  sortDirection?: "asc" | "desc";
  page?: number;
  pageSize?: number;
};

export type CleanupHistoryQuery = {
  search?: string;
  status?: string;
  sortBy?: string;
  sortDirection?: "asc" | "desc";
  page?: number;
  pageSize?: number;
};

export const historyService = {
  async getScans(query: ScanHistoryQuery): Promise<PagedResult<ScanHistoryItem>> {
    const { data } = await apiClient.get<ApiResponse<PagedResult<ScanHistoryItem>>>("/api/history/scans", {
      params: query,
    });
    return data.data ?? { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
  },

  async getScanDetail(scanId: string): Promise<ScanHistoryDetail | null> {
    const { data } = await apiClient.get<ApiResponse<ScanHistoryDetail>>(
      `/api/history/scans/${encodeURIComponent(scanId)}`
    );
    return data.data ?? null;
  },

  async getCleanups(query: CleanupHistoryQuery): Promise<PagedResult<CleanupHistoryItem>> {
    const { data } = await apiClient.get<ApiResponse<PagedResult<CleanupHistoryItem>>>("/api/history/cleanups", {
      params: query,
    });
    return data.data ?? { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
  },

  async getCleanupDetail(cleanupId: string): Promise<CleanupHistoryDetail | null> {
    const { data } = await apiClient.get<ApiResponse<CleanupHistoryDetail>>(
      `/api/history/cleanups/${encodeURIComponent(cleanupId)}`
    );
    return data.data ?? null;
  },
};
