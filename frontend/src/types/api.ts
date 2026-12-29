export type ApiResponse<T> = {
  success: boolean;
  message?: string | null;
  data?: T;
  errors?: unknown;
};

export type HealthResponse = {
  status: string;
  service?: string;
  timestampUtc?: string;
};

export type SystemInfo = {
  name: string;
  version: string;
  machineName: string;
  os: string;
  framework: string;
};
