import { apiClient } from "./apiClient";
import type { ApiResponse } from "../types/api";
import type {
  DuplicateScanRequest,
  FindingsResult,
  FindingScanType,
  LargeFileScanRequest,
  TempFileScanRequest,
  TempLocation,
} from "../types/findings";
import type { ScanProgress } from "../types/storage";

function base(scanType: FindingScanType): string {
  return `/api/${scanType}`;
}

function requireData<T>(data: T | undefined | null, fallback: string): T {
  if (!data) throw new Error(fallback);
  return data;
}

export const findingScansService = {
  async getTempLocations(): Promise<TempLocation[]> {
    const { data } = await apiClient.get<ApiResponse<TempLocation[]>>("/api/temp-files/locations");
    return data.data ?? [];
  },

  async startLargeFileScan(request: LargeFileScanRequest): Promise<ScanProgress> {
    const { data } = await apiClient.post<ApiResponse<ScanProgress>>(
      `${base("large-files")}/scans`,
      request
    );
    return requireData(data.data, "Failed to start the large file scan.");
  },

  async startTempFileScan(request: TempFileScanRequest): Promise<ScanProgress> {
    const { data } = await apiClient.post<ApiResponse<ScanProgress>>(
      `${base("temp-files")}/scans`,
      request
    );
    return requireData(data.data, "Failed to start the temporary files scan.");
  },

  async startDuplicateScan(request: DuplicateScanRequest): Promise<ScanProgress> {
    const { data } = await apiClient.post<ApiResponse<ScanProgress>>(
      `${base("duplicates")}/scans`,
      request
    );
    return requireData(data.data, "Failed to start the duplicate file scan.");
  },

  async getProgress(scanType: FindingScanType, scanId: string): Promise<ScanProgress | null> {
    const { data } = await apiClient.get<ApiResponse<ScanProgress>>(
      `${base(scanType)}/scans/${encodeURIComponent(scanId)}`
    );
    return data.data ?? null;
  },

  async cancelScan(scanType: FindingScanType, scanId: string): Promise<void> {
    await apiClient.post(`${base(scanType)}/scans/${encodeURIComponent(scanId)}/cancel`);
  },

  async getResults(scanType: FindingScanType, scanId: string): Promise<FindingsResult | null> {
    const { data } = await apiClient.get<ApiResponse<FindingsResult>>(
      `${base(scanType)}/scans/${encodeURIComponent(scanId)}/results`
    );
    return data.data ?? null;
  },
};
