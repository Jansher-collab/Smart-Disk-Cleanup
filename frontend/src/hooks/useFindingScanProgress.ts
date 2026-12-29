import { useEffect } from "react";
import { useFindingScanStore } from "../store/findingScanStore";

const POLL_INTERVAL_MS = 1200;

export function useFindingScanProgress(): void {
  const scanId = useFindingScanStore((s) => s.progress?.scanId);
  const status = useFindingScanStore((s) => s.progress?.status);
  const pollProgress = useFindingScanStore((s) => s.pollProgress);
  const loadResults = useFindingScanStore((s) => s.loadResults);
  const resultsScanId = useFindingScanStore((s) => s.results?.scanId);

  useEffect(() => {
    if (!scanId || (status !== "Pending" && status !== "Running")) return;

    const timer = window.setInterval(() => {
      void pollProgress();
    }, POLL_INTERVAL_MS);

    return () => window.clearInterval(timer);
  }, [scanId, status, pollProgress]);

  useEffect(() => {
    if (!scanId || (status !== "Completed" && status !== "Cancelled" && status !== "Failed")) return;
    if (resultsScanId !== scanId) void loadResults();
  }, [scanId, status, resultsScanId, loadResults]);
}
