import { useEffect } from "react";
import { useStorageStore } from "../store/storageStore";

const POLL_INTERVAL_MS = 1200;

export function useScanProgress(): void {
  const scanId = useStorageStore((s) => s.activeScan?.scanId);
  const status = useStorageStore((s) => s.activeScan?.status);
  const pollActiveScan = useStorageStore((s) => s.pollActiveScan);
  const loadOverview = useStorageStore((s) => s.loadOverview);

  useEffect(() => {
    if (!scanId || (status !== "Pending" && status !== "Running")) return;

    const timer = window.setInterval(() => {
      void pollActiveScan();
    }, POLL_INTERVAL_MS);

    return () => window.clearInterval(timer);
  }, [scanId, status, pollActiveScan]);

  useEffect(() => {
    if (!scanId || (status !== "Completed" && status !== "Cancelled" && status !== "Failed")) return;
    void loadOverview({ silent: true });
  }, [scanId, status, loadOverview]);
}
