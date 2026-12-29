import { useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { motion } from "framer-motion";
import { HardDrive, LayoutDashboard, RefreshCw, ScanSearch } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { DriveCard } from "../../components/dashboard/DriveCard";
import { DriveUsageChart } from "../../components/dashboard/DriveUsageChart";
import { RecentScansPanel } from "../../components/dashboard/RecentScansPanel";
import { StorageCategoryChart } from "../../components/dashboard/StorageCategoryChart";
import { StorageSummaryCards } from "../../components/dashboard/StorageSummaryCards";
import { ScanProgressPanel } from "../../components/scanner/ScanProgressPanel";
import { Button } from "../../components/ui/Button";
import { Card } from "../../components/ui/Card";
import { ErrorState, LoadingState } from "../../components/ui/StateBlocks";
import { useScanProgress } from "../../hooks/useScanProgress";
import { useStorageStore } from "../../store/storageStore";
import { useSettingsStore } from "../../store/settingsStore";
import { formatTimestamp } from "../../utils/format";

export function DashboardPage() {
  const navigate = useNavigate();
  useScanProgress();

  const summary = useStorageStore((s) => s.summary);
  const drives = useStorageStore((s) => s.drives);
  const recentScans = useStorageStore((s) => s.recentScans);
  const activeScan = useStorageStore((s) => s.activeScan);
  const loading = useStorageStore((s) => s.loading);
  const refreshing = useStorageStore((s) => s.refreshing);
  const cancelling = useStorageStore((s) => s.cancelling);
  const error = useStorageStore((s) => s.error);
  const lastUpdatedUtc = useStorageStore((s) => s.lastUpdatedUtc);
  const loadOverview = useStorageStore((s) => s.loadOverview);
  const cancelActiveScan = useStorageStore((s) => s.cancelActiveScan);
  const clearActiveScan = useStorageStore((s) => s.clearActiveScan);
  const settings = useSettingsStore((s) => s.settings);

  const motionEnabled = (settings?.enableAnimations ?? true) && !(settings?.reducedMotion ?? false);
  const refreshSeconds = settings?.dashboardRefreshSeconds ?? 60;
  const showCategoryChart = settings?.showCategoryChart ?? true;
  const showRecentScans = settings?.showRecentScans ?? true;

  useEffect(() => {
    void loadOverview();
  }, [loadOverview]);

  useEffect(() => {
    if (!refreshSeconds || refreshSeconds < 15) return;
    const id = window.setInterval(() => {
      void loadOverview({ silent: true });
    }, refreshSeconds * 1000);
    return () => window.clearInterval(id);
  }, [loadOverview, refreshSeconds]);

  const latestCategoryScan = recentScans.find(
    (scan) => scan.status === "Completed" && scan.categoryStats.length > 0
  );

  return (
    <div className="space-y-6">
      <PageHeader
        title="Storage Dashboard"
        description="Live Windows drive capacity, usage breakdown, and recorded scan activity from the local backend."
        icon={LayoutDashboard}
        actions={
          <>
            <Button
              onClick={() => void loadOverview({ silent: true })}
              loading={refreshing}
              icon={<RefreshCw size={15} />}
            >
              Refresh
            </Button>
            <Button
              variant="primary"
              onClick={() => navigate("/analyzer")}
              icon={<ScanSearch size={15} />}
            >
              Analyze Drive
            </Button>
          </>
        }
      />

      {error && <ErrorState message={error} onRetry={() => void loadOverview()} />}

      {loading && !summary ? (
        <LoadingState label="Reading drive information from Windows..." />
      ) : summary ? (
        <>
          <StorageSummaryCards summary={summary} />

          <div className={`grid grid-cols-1 gap-4 ${showCategoryChart ? "xl:grid-cols-3" : ""}`}>
            <div className={showCategoryChart ? "xl:col-span-2" : ""}>
              <DriveUsageChart drives={drives} />
            </div>
            {showCategoryChart && <StorageCategoryChart stats={latestCategoryScan?.categoryStats ?? []} />}
          </div>

          {activeScan && (
            <ScanProgressPanel
              scan={activeScan}
              cancelling={cancelling}
              onCancel={() => void cancelActiveScan()}
              onClear={clearActiveScan}
            />
          )}

          <motion.div
            initial={motionEnabled ? { opacity: 0, y: 8 } : false}
            animate={motionEnabled ? { opacity: 1, y: 0 } : undefined}
            transition={motionEnabled ? { duration: 0.25 } : undefined}
          >
            <Card
              title="Drives"
              subtitle={`${summary.readyDriveCount} of ${summary.driveCount} drives ready · Updated ${formatTimestamp(
                lastUpdatedUtc
              )}`}
            >
              {drives.length === 0 ? (
                <p className="text-sm text-cool-grey">
                  No Windows drives were reported by the system.
                </p>
              ) : (
                <div className="grid grid-cols-1 md:grid-cols-2 2xl:grid-cols-3 gap-4">
                  {drives.map((drive) => (
                    <DriveCard
                      key={drive.name}
                      drive={drive}
                      onAnalyze={(selected) =>
                        navigate(`/analyzer?drive=${encodeURIComponent(selected.name)}`)
                      }
                    />
                  ))}
                </div>
              )}
            </Card>
          </motion.div>

          {showRecentScans && <RecentScansPanel scans={recentScans} />}
        </>
      ) : (
        <Card title="No storage data" subtitle="Live drive information is unavailable">
          <p className="text-sm text-cool-grey">
            Start the local backend API, then use Refresh to load real Windows drive data.
          </p>
        </Card>
      )}

      <p className="flex items-center gap-1.5 text-xs text-cool-grey">
        <HardDrive size={12} /> Metadata only — scans never read or modify file contents.
      </p>
    </div>
  );
}
