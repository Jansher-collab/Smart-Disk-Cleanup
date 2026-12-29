import { apiClient } from "./apiClient";
import type { ApiResponse } from "../types/api";
import type { DriveInfo, ScanProgress, StorageSummary } from "../types/storage";

export const storageService = {
  async getDrives(): Promise<DriveInfo[]> {
    const { data } = await apiClient.get<ApiResponse<DriveInfo[]>>("/api/drives");
    return data.data ?? [];
  },

  async getSummary(): Promise<StorageSummary | null> {
    const { data } = await apiClient.get<ApiResponse<StorageSummary>>("/api/drives/summary");
    return data.data ?? null;
  },

  async getDrive(driveName: string): Promise<DriveInfo | null> {
    const { data } = await apiClient.get<ApiResponse<DriveInfo>>(
      `/api/drives/${encodeURIComponent(driveName)}`
    );
    return data.data ?? null;
  },

  async getRecentScans(limit = 20): Promise<ScanProgress[]> {
    const { data } = await apiClient.get<ApiResponse<ScanProgress[]>>("/api/scans", {
      params: { limit },
    });
    return data.data ?? [];
  },

  async getScan(scanId: string): Promise<ScanProgress | null> {
    const { data } = await apiClient.get<ApiResponse<ScanProgress>>(
      `/api/scans/${encodeURIComponent(scanId)}`
    );
    return data.data ?? null;
  },

  async startScan(driveName: string): Promise<ScanProgress> {
    const { data } = await apiClient.post<ApiResponse<ScanProgress>>("/api/scans", {
      driveName,
    });
    if (!data.data) throw new Error(data.message || "Failed to start scan.");
    return data.data;
  },

  async cancelScan(scanId: string): Promise<void> {
    await apiClient.post(`/api/scans/${encodeURIComponent(scanId)}/cancel`);
  },
};
