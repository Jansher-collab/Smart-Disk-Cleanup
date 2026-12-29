import { apiClient } from "./apiClient";
import type { ApiResponse } from "../types/api";
import type { AnalyticsData, StorageReport } from "../types/phase5";

function fileNameFromDisposition(header: string | undefined, fallback: string): string {
  if (!header) return fallback;
  const match = /filename\*?=(?:UTF-8''|"?)([^";]+)/i.exec(header);
  if (!match?.[1]) return fallback;
  try {
    return decodeURIComponent(match[1].replace(/"/g, "").trim());
  } catch {
    return match[1].replace(/"/g, "").trim();
  }
}

function messageFromErrorBlob(text: string): string {
  try {
    const parsed = JSON.parse(text) as { detail?: string; message?: string; title?: string };
    return parsed.detail || parsed.message || parsed.title || "Export failed.";
  } catch {
    return "Export failed.";
  }
}

export const reportService = {
  async getReport(): Promise<StorageReport> {
    const { data } = await apiClient.get<ApiResponse<StorageReport>>("/api/reports");
    if (!data.data) throw new Error("Report data was not returned by the server.");
    return data.data;
  },

  async getAnalytics(): Promise<AnalyticsData> {
    const { data } = await apiClient.get<ApiResponse<AnalyticsData>>("/api/reports/analytics");
    if (!data.data) throw new Error("Analytics data was not returned by the server.");
    return data.data;
  },

  async exportReport(format: "csv" | "pdf"): Promise<void> {
    const response = await apiClient.get<Blob>("/api/reports/export", {
      params: { format },
      responseType: "blob",
    });

    const contentType =
      (response.headers["content-type"] as string | undefined) ??
      (format === "pdf" ? "application/pdf" : "text/csv; charset=utf-8");

    // If backend returned a JSON problem as blob, surface a readable error.
    if (contentType.includes("application/json") || contentType.includes("problem+json")) {
      const text = await response.data.text();
      throw new Error(messageFromErrorBlob(text));
    }

    const blob = new Blob([response.data], { type: contentType });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileNameFromDisposition(
      response.headers["content-disposition"] as string | undefined,
      `SmartDiskCleanup-Report.${format}`
    );
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  },
};
