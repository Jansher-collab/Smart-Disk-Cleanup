import { useEffect, useMemo, useState } from "react";
import { FileSearch, Play, RefreshCw, ShieldCheck, X } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { FileFindingsTable } from "../../components/findings/FileFindingsTable";
import { FindingScanProgressPanel } from "../../components/findings/FindingScanProgressPanel";
import { FindingWarnings } from "../../components/findings/FindingWarnings";
import { FindingsSummaryCards } from "../../components/findings/FindingsSummaryCards";
import { DriveSelect, GB, MB, SizeSelect } from "../../components/findings/ScanControls";
import { Button } from "../../components/ui/Button";
import { Card } from "../../components/ui/Card";
import { EmptyState } from "../../components/ui/StateBlocks";
import { useFindingScanProgress } from "../../hooks/useFindingScanProgress";
import { findingScansService } from "../../services/findingScansService";
import { useFindingScanStore } from "../../store/findingScanStore";
import { useSettingsStore } from "../../store/settingsStore";
import { useStorageStore } from "../../store/storageStore";
import { formatBytes } from "../../utils/format";

const sizeOptions = [
  { label: "10 MB", bytes: 10 * MB },
  { label: "50 MB", bytes: 50 * MB },
  { label: "100 MB", bytes: 100 * MB },
  { label: "250 MB", bytes: 250 * MB },
  { label: "500 MB", bytes: 500 * MB },
  { label: "1 GB", bytes: GB },
  { label: "2 GB", bytes: 2 * GB },
  { label: "5 GB", bytes: 5 * GB },
];

export function LargeFilesPage() {
  useFindingScanProgress();

  const drives = useStorageStore((s) => s.drives);
  const loadingOverview = useStorageStore((s) => s.loading);
  const loadOverview = useStorageStore((s) => s.loadOverview);
  const progress = useFindingScanStore((s) => s.progress);
  const results = useFindingScanStore((s) => s.results);
  const starting = useFindingScanStore((s) => s.starting);
  const cancelling = useFindingScanStore((s) => s.cancelling);
  const error = useFindingScanStore((s) => s.error);
  const startScan = useFindingScanStore((s) => s.startScan);
  const cancelActiveScan = useFindingScanStore((s) => s.cancelActiveScan);
  const clearScan = useFindingScanStore((s) => s.clearScan);
  const dismissError = useFindingScanStore((s) => s.dismissError);

  const settings = useSettingsStore((s) => s.settings);
  const [driveNameOverride, setDriveNameOverride] = useState<string | null>(null);
  const [minSizeOverride, setMinSizeOverride] = useState<number | null>(null);

  useEffect(() => {
    void loadOverview({ silent: true });
  }, [loadOverview]);

  const minSizeBytes = minSizeOverride ?? settings?.largeFileThresholdBytes ?? 100 * MB;
  const sizeOptionsWithDefault = useMemo(() => {
    if (sizeOptions.some((o) => o.bytes === minSizeBytes)) return sizeOptions;
    return [{ label: `Default (${formatBytes(minSizeBytes)})`, bytes: minSizeBytes }, ...sizeOptions]
      .sort((a, b) => a.bytes - b.bytes);
  }, [minSizeBytes]);

  const preferredDrive = driveNameOverride ?? settings?.defaultDriveName ?? "";
  const selectedDrive =
    drives.find((d) => d.name === preferredDrive && d.isReady)?.name ??
    drives.find((d) => d.isReady)?.name ??
    "";

  const active = progress?.status === "Pending" || progress?.status === "Running";

  const handleStart = () => {
    if (!selectedDrive) return;
    void startScan("large-files", () =>
      findingScansService.startLargeFileScan({ driveName: selectedDrive, minSizeBytes })
    );
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Large File Finder"
        description="Scan a Windows drive for files above a configurable size threshold. Results are read-only metadata and can be sorted and filtered by size, date, name, type, and category."
        icon={FileSearch}
        actions={
          <Button
            onClick={() => void loadOverview({ silent: true })}
            icon={<RefreshCw size={15} />}
          >
            Refresh Drives
          </Button>
        }
      />

      {error && (
        <div className="flex items-center justify-between gap-3 rounded-xl border border-amber-brand/30 bg-amber-brand/10 px-4 py-3 text-xs text-amber-brand">
          <span>{error}</span>
          <button
            type="button"
            onClick={dismissError}
            aria-label="Dismiss error"
            className="p-1 hover:text-off-white transition-colors cursor-pointer"
          >
            <X size={14} />
          </button>
        </div>
      )}

      <Card
        title="Scan Configuration"
        subtitle="Protected system directories and reparse points are skipped automatically. No files are deleted or modified."
      >
        <div className="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-end">
            <DriveSelect value={selectedDrive} onChange={setDriveNameOverride} disabled={active || starting} />
            <SizeSelect
              label="Minimum file size"
              value={minSizeBytes}
              options={sizeOptionsWithDefault}
              onChange={setMinSizeOverride}
              disabled={active || starting}
            />
          </div>
          <Button
            variant="primary"
            loading={starting}
            disabled={!selectedDrive || active}
            onClick={handleStart}
            icon={<Play size={15} />}
          >
            Find Large Files
          </Button>
        </div>
        <p className="mt-4 flex items-center gap-1.5 text-xs text-cool-grey">
          <ShieldCheck size={14} className="text-emerald-brand" />
          Threshold: {formatBytes(minSizeBytes)} · top 500 matches retained · safe background scan
          with live progress and cancellation.
        </p>
      </Card>

      {progress && (
        <FindingScanProgressPanel
          progress={progress}
          cancelling={cancelling}
          onCancel={() => void cancelActiveScan()}
          onClear={clearScan}
        />
      )}

      {results && progress ? (
        <div className="space-y-6">
          <FindingsSummaryCards
            results={results}
            scannedFiles={progress.totalFilesScanned}
            errorCount={progress.errorCount}
            mode="files"
          />
          {results.summary && (
            <p className="text-xs text-cool-grey">{results.summary}</p>
          )}
          <FileFindingsTable
            entries={results.entries}
            title="Largest Files"
            subtitle="Sorted by default from largest to smallest. Filter by file name, path, extension, or category."
            emptyDescription="No files exceeded the selected threshold on this drive."
          />
          <FindingWarnings errors={progress.scanErrors} errorCount={progress.errorCount} />
        </div>
      ) : (
        !progress && (
          <Card title="Results" subtitle="Results appear here after a scan completes">
            <EmptyState
              icon={<ShieldCheck size={20} />}
              title="No scan selected"
              description={
                loadingOverview
                  ? "Detecting available Windows drives..."
                  : "Choose a drive and minimum file size above, then start a read-only scan."
              }
            />
          </Card>
        )
      )}
    </div>
  );
}
