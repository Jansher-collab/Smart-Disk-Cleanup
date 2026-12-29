import axios from "axios";
import { API_BASE_URL } from "../constants/app";

interface DesktopApi {
  getBackendUrl?: () => Promise<string>;
}

declare global {
  interface Window {
    desktopApi?: DesktopApi;
  }
}

let backendUrlPromise: Promise<string> | null = null;

/** Resolve the backend URL at runtime from Electron IPC when available. */
export function getBackendUrl(): Promise<string> {
  if (!backendUrlPromise) {
    backendUrlPromise = (async () => {
      try {
        const url = await window.desktopApi?.getBackendUrl?.();
        if (url && /^https?:\/\/(localhost|127\.0\.0\.1)(:\d+)?$/i.test(url)) {
          return url;
        }
      } catch {
        // Fall back to the configured dev URL.
      }
      return API_BASE_URL;
    })();
  }
  return backendUrlPromise;
}

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  timeout: 30000,
  headers: {
    "Content-Type": "application/json",
  },
});

apiClient.interceptors.request.use(async (config) => {
  config.baseURL = await getBackendUrl();
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    // Normalize errors so UI can display a friendly message.
    const message =
      error?.response?.data?.detail ||
      error?.response?.data?.message ||
      error?.message ||
      "An unexpected network error occurred.";
    return Promise.reject(new Error(message));
  }
);
