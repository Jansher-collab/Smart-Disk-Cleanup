export const APP_NAME = "Smart Disk Cleanup";

export const ROUTES = {
  dashboard: "/",
  analyzer: "/analyzer",
  largeFiles: "/large-files",
  tempFiles: "/temp-files",
  duplicates: "/duplicates",
  cleanup: "/cleanup",
  reports: "/reports",
  analytics: "/analytics",
  history: "/history",
  settings: "/settings",
} as const;

export const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL?.trim() || "http://localhost:5295";
