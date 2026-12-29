import { useEffect, useMemo, useState } from "react";
import { Copy, Hash, Play, RefreshCw, ShieldCheck, X } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { DuplicateGroupsPanel } from "../../components/findings/DuplicateGroupsPanel";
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

const minSizeOptions = [
  { label: "1 KB", bytes: 1024 },
  { label: "1 MB", bytes: MB },
  { label: "10 MB", bytes: 10 * MB },
  { label: "100 MB", bytes: 100 * MB },
  { label: "500 MB", bytes: 500 * MB },
  { label: "1 GB", bytes: GB },
];

const maxSizeOptions = [
  { label: "100 MB", bytes: 100 * MB },
  { label: "512 MB", bytes: 512 * MB },
  { label: "1 GB", bytes: GB },
  { label: "2 GB", bytes: 2 * GB },
  { label: "4 GB", bytes: 4 * GB },
];

export function DuplicatesPage() {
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
  const [maxSizeOverride, setMaxSizeOverride] = useState<number | null>(null);

  useEffect(() => {
    void loadOverview({ silent: true });
  }, [loadOverview]);

  const minSizeBytes = minSizeOverride ?? settings?.duplicateMinSizeBytes ?? MB;
  const preferredDrive = driveNameOverride ?? settings?.defaultDriveName ?? "";

  const selectedDrive =
    drives.find((d) => d.name === preferredDrive && d.isReady)?.name ??
    drives.find((d) => d.isReady)?.name ??
    "";

  const minOptionsWithDefault = useMemo(() => {
    if (minSizeOptions.some((o) => o.bytes === minSizeBytes)) return minSizeOptions;
    return [{ label: `Default (${formatBytes(minSizeBytes)})`, bytes: minSizeBytes }, ...minSizeOptions]
      .sort((a, b) => a.bytes - b.bytes);
  }, [minSizeBytes]);

  const availableMaxOptions = useMemo(
    () => maxSizeOptions.filter((option) => option.bytes >= minSizeBytes),
    [minSizeBytes]
  );

  const selectedMaxBytes = availableMaxOptions.some((option) => option.bytes === (maxSizeOverride ?? 512 * MB))
    ? (maxSizeOverride ?? 512 * MB)
    : (availableMaxOptions[0]?.bytes ?? 4 * GB);

  const active = progress?.status === "Pending" || progress?.status === "Running";

  const handleStart = () => {
    if (!selectedDrive) return;
    void startScan("duplicates", () =>
      findingScansService.startDuplicateScan({
        driveName: selectedDrive,
        minSizeBytes,
        maxFileSizeBytes: selectedMaxBytes,
      })
    );
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Duplicate File Finder"
        description="Detect true duplicates by matching exact file size first, then verifying the full SHA-256 hash. Never uses name or size alone, and never deletes or modifies files."
        icon={Copy}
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
        title="Duplicate Scan Configuration"
        subtitle="Size bounds limit hashing work. Protected system directories and reparse points are skipped automatically."
      >
        <div className="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
          <div className="flex flex-col gap-4 sm:flex-row sm:flex-wrap sm:items-end">
            <DriveSelect value={selectedDrive} onChange={setDriveNameOverride} disabled={active || starting} />
            <SizeSelect
              label="Minimum size"
              value={minSizeBytes}
              options={minOptionsWithDefault}
              onChange={setMinSizeOverride}
              disabled={active || starting}
            />
            <SizeSelect
              label="Maximum size"
              value={selectedMaxBytes}
              options={availableMaxOptions}
              onChange={setMaxSizeOverride}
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
            Find Duplicates
          </Button>
        </div>
        <p className="mt-4 flex items-center gap-1.5 text-xs text-cool-grey">
          <ShieldCheck size={14} className="text-emerald-brand" />
          Range: {formatBytes(minSizeBytes)} – {formatBytes(selectedMaxBytes)} · SHA-256 verification ·
          up to 50,000 candidates, 100 groups, 10 paths per group.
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
            mode="duplicates"
          />
          {results.summary && <p className="text-xs text-cool-grey">{results.summary}</p>}
          <DuplicateGroupsPanel groups={results.duplicateGroups} />
          <FindingWarnings errors={progress.scanErrors} errorCount={progress.errorCount} />
        </div>
      ) : (
        !progress && (
          <Card title="Results" subtitle="Verified duplicate groups appear here after a scan completes">
            <EmptyState
              icon={<Hash size={20} />}
              title="No scan selected"
              description={
                loadingOverview
                  ? "Detecting available Windows drives..."
                  : "Choose a drive and size range above, then start a read-only SHA-256 duplicate scan."
              }
            />
          </Card>
        )
      )}
    </div>
  );
}
