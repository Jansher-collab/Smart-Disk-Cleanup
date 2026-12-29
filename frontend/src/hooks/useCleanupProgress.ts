import { useEffect } from "react";
import { useCleanupStore } from "../store/cleanupStore";

const POLL_INTERVAL_MS = 1200;

export function useCleanupProgress(): void {
  const cleanupId = useCleanupStore((s) => s.progress?.cleanupId);
  const status = useCleanupStore((s) => s.progress?.status);
  const pollProgress = useCleanupStore((s) => s.pollProgress);

  useEffect(() => {
    if (!cleanupId || (status !== "Pending" && status !== "Running")) return;

    const timer = window.setInterval(() => {
      void pollProgress();
    }, POLL_INTERVAL_MS);

    return () => window.clearInterval(timer);
  }, [cleanupId, status, pollProgress]);
}
