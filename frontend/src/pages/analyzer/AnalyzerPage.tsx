import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { motion } from "framer-motion";
import { AlertTriangle, HardDrive, RefreshCw, ShieldCheck, X } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { DriveCard } from "../../components/dashboard/DriveCard";
import { DriveAnalysisResults } from "../../components/scanner/DriveAnalysisResults";
import { ScanProgressPanel } from "../../components/scanner/ScanProgressPanel";
import { Button } from "../../components/ui/Button";
import { Card } from "../../components/ui/Card";
import { EmptyState, ErrorState, LoadingState } from "../../components/ui/StateBlocks";
import { useScanProgress } from "../../hooks/useScanProgress";
import { useStorageStore } from "../../store/storageStore";

export function AnalyzerPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  useScanProgress();

  const drives = useStorageStore((s) => s.drives);
  const summary = useStorageStore((s) => s.summary);
  const activeScan = useStorageStore((s) => s.activeScan);
  const selectedDriveName = useStorageStore((s) => s.selectedDriveName);
  const loading = useStorageStore((s) => s.loading);
  const refreshing = useStorageStore((s) => s.refreshing);
  const starting = useStorageStore((s) => s.starting);
  const cancelling = useStorageStore((s) => s.cancelling);
  const error = useStorageStore((s) => s.error);
  const scanError = useStorageStore((s) => s.scanError);
  const loadOverview = useStorageStore((s) => s.loadOverview);
  const selectDrive = useStorageStore((s) => s.selectDrive);
  const startScan = useStorageStore((s) => s.startScan);
  const cancelActiveScan = useStorageStore((s) => s.cancelActiveScan);
  const clearActiveScan = useStorageStore((s) => s.clearActiveScan);
  const loadScanById = useStorageStore((s) => s.loadScanById);

  useEffect(() => {
    void loadOverview({ silent: true });
  }, [loadOverview]);

  useEffect(() => {
    const requestedScan = searchParams.get("scan");
    const requestedDrive = searchParams.get("drive");

    if (requestedScan) {
      void loadScanById(requestedScan);
    }
    if (requestedDrive) {
      selectDrive(requestedDrive);
    }
    // Run once for the incoming navigation parameters.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const scanRunning = activeScan?.status === "Pending" || activeScan?.status === "Running";
  const showResults =
    activeScan &&
    !scanRunning &&
    (activeScan.categoryStats.length > 0 || activeScan.topFolders.length > 0 || activeScan.errorMessage);

  const handleAnalyze = async (driveName: string) => {
    selectDrive(driveName);
    await startScan(driveName);
    if (searchParams.has("drive") || searchParams.has("scan")) {
      setSearchParams({}, { replace: true });
    }
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Drive Analyzer"
        description="Select a Windows drive to run a safe background metadata scan with live progress, cancellation, category distribution, and error reporting."
        icon={HardDrive}
        actions={
          <Button
            onClick={() => void loadOverview({ silent: true })}
            loading={refreshing}
            icon={<RefreshCw size={15} />}
          >
            Refresh Drives
          </Button>
        }
      />

      {error && <ErrorState message={error} onRetry={() => void loadOverview()} />}

      {scanError && (
        <div className="flex items-center justify-between gap-3 rounded-xl border border-amber-brand/30 bg-amber-brand/10 px-4 py-3 text-xs text-amber-brand">
          <span className="flex items-center gap-2">
            <AlertTriangle size={14} /> {scanError}
          </span>
          <button
            type="button"
            onClick={() => useStorageStore.setState({ scanError: null })}
            className="p-1 hover:text-off-white transition-colors cursor-pointer"
            aria-label="Dismiss scan error"
          >
            <X size={14} />
          </button>
        </div>
      )}

      {loading && !summary ? (
        <LoadingState label="Detecting Windows drives..." />
      ) : (
        <motion.div
          initial={{ opacity: 0, y: 8 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.25 }}
        >
          <Card
            title="Select a Drive"
            subtitle="Unavailable drives are disabled. Protected system locations and reparse points are skipped automatically."
          >
            {drives.length === 0 ? (
              <EmptyState
                title="No drives detected"
                description="Refresh drives once the local backend is running."
              />
            ) : (
              <div className="grid grid-cols-1 md:grid-cols-2 2xl:grid-cols-3 gap-4">
                {drives.map((drive) => (
                  <DriveCard
                    key={drive.name}
                    drive={drive}
                    selected={selectedDriveName === drive.name}
                    busy={starting || Boolean(scanRunning)}
                    onAnalyze={(selected) => void handleAnalyze(selected.name)}
                  />
                ))}
              </div>
            )}
          </Card>
        </motion.div>
      )}

      {activeScan && (
        <ScanProgressPanel
          scan={activeScan}
          cancelling={cancelling}
          onCancel={() => void cancelActiveScan()}
          onClear={clearActiveScan}
        />
      )}

      {showResults && activeScan ? (
        <DriveAnalysisResults
          scan={activeScan}
          onReanalyze={(driveName) => void handleAnalyze(driveName)}
          starting={starting}
        />
      ) : (
        !activeScan && (
          <Card title="Analysis Results" subtitle="Results appear here after a scan completes">
            <EmptyState
              icon={<ShieldCheck size={20} />}
              title="No analysis selected"
              description="Choose a drive above and start a scan. Only file metadata is read — no file contents are accessed, and protected system paths are skipped."
            />
          </Card>
        )
      )}
    </div>
  );
}
