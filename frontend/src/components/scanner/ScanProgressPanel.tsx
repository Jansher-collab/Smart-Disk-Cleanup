import { AlertTriangle, FolderTree, HardDrive, FileText, X, XCircle } from "lucide-react";
import type { ScanProgress } from "../../types/storage";
import { formatBytes, formatDuration, formatTimestamp } from "../../utils/format";
import { Button } from "../ui/Button";
import { StatusBadge } from "../ui/StatusBadge";

type Props = {
  scan: ScanProgress;
  cancelling: boolean;
  onCancel: () => void;
  onClear: () => void;
};

export function ScanProgressPanel({ scan, cancelling, onCancel, onClear }: Props) {
  const active = scan.status === "Pending" || scan.status === "Running";

  const barClass =
    scan.status === "Failed"
      ? "bg-rose-500"
      : scan.status === "Cancelled"
        ? "bg-amber-brand"
        : scan.status === "Completed"
          ? "bg-emerald-brand"
          : "w-2/3 animate-pulse bg-cyan-electric";

  return (
    <section className="rounded-2xl border border-cyan-electric/30 bg-cyan-electric/[0.06] p-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="text-base font-semibold text-off-white">Drive Analysis</h2>
            <StatusBadge status={scan.status} />
          </div>
          <p className="mt-1 text-xs text-cool-grey">
            {scan.drive ?? "Drive"}
            {scan.driveLabel ? ` · ${scan.driveLabel}` : ""} — started {formatTimestamp(scan.startedAtUtc)} ·{" "}
            {formatDuration(scan.startedAtUtc, scan.completedAtUtc)}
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

      <div className="mt-4 grid grid-cols-2 gap-3 sm:grid-cols-4">
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <FileText size={13} /> Files
          </p>
          <p className="mt-1 text-lg font-semibold text-off-white">
            {scan.totalFilesScanned.toLocaleString()}
          </p>
        </div>
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <FolderTree size={13} /> Directories
          </p>
          <p className="mt-1 text-lg font-semibold text-off-white">
            {scan.directoriesScanned.toLocaleString()}
          </p>
        </div>
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <HardDrive size={13} /> Data Scanned
          </p>
          <p className="mt-1 text-lg font-semibold text-cyan-electric">
            {formatBytes(scan.totalBytesScanned)}
          </p>
        </div>
        <div className="rounded-xl bg-midnight/50 p-3">
          <p className="flex items-center gap-1.5 text-xs text-cool-grey">
            <AlertTriangle size={13} /> Skipped / Errors
          </p>
          <p className="mt-1 text-lg font-semibold text-amber-brand">{scan.errorCount.toLocaleString()}</p>
        </div>
      </div>

      <p className="mt-3 text-xs text-cool-grey">
        {scan.summary ?? (active ? "Reading file metadata in the background. API requests stay responsive." : "")}
      </p>
    </section>
  );
}
