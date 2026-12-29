import { AlertTriangle, FolderTree, HardDrive, Search, X, XCircle } from "lucide-react";
import type { ScanProgress } from "../../types/storage";
import { formatBytes, formatDuration, formatTimestamp } from "../../utils/format";
import { Button } from "../ui/Button";
import { StatusBadge } from "../ui/StatusBadge";

type Props = {
  progress: ScanProgress;
  cancelling: boolean;
  onCancel: () => void;
  onClear: () => void;
};

const titles: Record<string, string> = {
  LargeFiles: "Large File Scan",
  TempFiles: "Temporary Files Scan",
  Duplicates: "Duplicate File Scan",
};

export function FindingScanProgressPanel({ progress, cancelling, onCancel, onClear }: Props) {
  const active = progress.status === "Pending" || progress.status === "Running";
  const barClass =
    progress.status === "Failed"
      ? "bg-rose-500"
      : progress.status === "Cancelled"
        ? "bg-amber-brand"
        : progress.status === "Completed"
          ? "bg-emerald-brand"
          : "w-2/3 animate-pulse bg-cyan-electric";

  return (
    <section className="rounded-2xl border border-cyan-electric/30 bg-cyan-electric/[0.06] p-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="text-base font-semibold text-off-white">
              {titles[progress.scanType] ?? "Scan"}
            </h2>
            <StatusBadge status={progress.status} />
          </div>
          <p className="mt-1 text-xs text-cool-grey">
            {progress.drive ? `${progress.drive} · ` : ""}
            Started {formatTimestamp(progress.startedAtUtc)} ·{" "}
            {formatDuration(progress.startedAtUtc, progress.completedAtUtc)}
          </p>
        </div>
        <div className="flex items-center gap-2">
          {active && (
            <Button
              size="sm"
              variant="danger"
              loading={cancelling}
              onClick={onCancel}
              icon={<XCircle size={14} />}
            >
              Cancel Scan
            </Button>
          )}
          <Button size="sm" variant="ghost" onClick={onClear} icon={<X size={14} />}>
            Clear
          </Button>
        </div>
      </div>

      <div className="mt-4 h-2 w-full overflow-hidden rounded-full bg-white/10">
        <div className={`h-full rounded-full transition-all duration-500 ${barClass}`} />
      </div>

      <div className="mt-4 grid grid-cols-2 gap-3 sm:grid-cols-5">
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <FolderTree size={13} /> Files Scanned
          </p>
          <p className="mt-1 text-lg font-semibold text-off-white">
            {progress.totalFilesScanned.toLocaleString()}
          </p>
        </div>
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <FolderTree size={13} /> Folders
          </p>
          <p className="mt-1 text-lg font-semibold text-off-white">
            {progress.directoriesScanned.toLocaleString()}
          </p>
        </div>
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <HardDrive size={13} /> Data Read
          </p>
          <p className="mt-1 text-lg font-semibold text-cyan-electric">
            {formatBytes(progress.totalBytesScanned)}
          </p>
        </div>
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <Search size={13} /> Findings
          </p>
          <p className="mt-1 text-lg font-semibold text-violet-electric">
            {progress.resultCount.toLocaleString()}
          </p>
        </div>
        <div className="col-span-2 rounded-xl bg-midnight/50 p-3 sm:col-span-1">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <AlertTriangle size={13} /> Skipped / Errors
          </p>
          <p className="mt-1 text-lg font-semibold text-amber-brand">
            {progress.errorCount.toLocaleString()}
          </p>
        </div>
      </div>

      <p className="mt-3 text-xs text-cool-grey">
        {progress.summary ??
          (active ? "Scanning metadata in the background. API requests stay responsive." : "")}
      </p>
    </section>
  );
}
