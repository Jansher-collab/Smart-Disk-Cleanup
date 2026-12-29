import { useState } from "react";
import { AlertTriangle, ChevronDown, ChevronUp, HardDrive, Recycle, X, XCircle } from "lucide-react";
import type { CleanupProgress } from "../../types/cleanup";
import { formatBytes, formatDuration, formatTimestamp } from "../../utils/format";
import { Button } from "../ui/Button";
import { StatusBadge } from "../ui/StatusBadge";

type Props = {
  progress: CleanupProgress;
  cancelling: boolean;
  onCancel: () => void;
  onClear: () => void;
};

export function CleanupProgressPanel({ progress, cancelling, onCancel, onClear }: Props) {
  const [showErrors, setShowErrors] = useState(false);
  const active = progress.status === "Pending" || progress.status === "Running";
  const barClass =
    progress.status === "Failed"
      ? "bg-rose-500"
      : progress.status === "Cancelled" || progress.status === "PartiallyCompleted"
        ? "bg-amber-brand"
        : progress.status === "Completed"
          ? "bg-emerald-brand"
          : "w-2/3 animate-pulse bg-cyan-electric";

  const processed = Math.min(progress.filesProcessed, progress.filesRequested);
  const percent = progress.filesRequested > 0 ? Math.round((processed / progress.filesRequested) * 100) : 0;

  return (
    <section className="rounded-2xl border border-cyan-electric/30 bg-cyan-electric/[0.06] p-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="text-base font-semibold text-off-white">Cleanup Progress</h2>
            <StatusBadge status={progress.status} />
          </div>
          <p className="mt-1 text-xs text-cool-grey">
            Started {formatTimestamp(progress.startedAtUtc)} ·{" "}
            {formatDuration(progress.startedAtUtc, progress.completedAtUtc)} ·{" "}
            {progress.usedRecycleBin ? "Windows Recycle Bin" : "Unknown target"}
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
              Cancel Cleanup
            </Button>
          )}
          <Button size="sm" variant="ghost" onClick={onClear} icon={<X size={14} />}>
            Clear
          </Button>
        </div>
      </div>

      <div className="mt-4 h-2 w-full overflow-hidden rounded-full bg-white/10">
        <div
          className={`h-full rounded-full transition-all duration-500 ${barClass}`}
          style={active ? undefined : { width: `${percent}%` }}
        />
      </div>

      <div className="mt-4 grid grid-cols-2 gap-3 sm:grid-cols-3 xl:grid-cols-6">
        {[
          { label: "Requested", value: progress.filesRequested.toLocaleString(), color: "text-off-white" },
          { label: "Processed", value: `${processed.toLocaleString()} (${percent}%)`, color: "text-off-white" },
          { label: "Recycled", value: progress.filesSucceeded.toLocaleString(), color: "text-emerald-brand" },
          { label: "Skipped", value: progress.filesSkipped.toLocaleString(), color: "text-amber-brand" },
          { label: "Failed", value: progress.filesFailed.toLocaleString(), color: "text-rose-300" },
          { label: "Recycled Size", value: formatBytes(progress.bytesReclaimed), color: "text-cyan-electric" },
        ].map((stat) => (
          <div key={stat.label} className="rounded-xl bg-midnight/50 p-3">
            <p className="text-xs text-cool-grey">{stat.label}</p>
            <p className={`mt-1 text-lg font-semibold ${stat.color}`}>{stat.value}</p>
          </div>
        ))}
      </div>

      <div className="mt-3 flex flex-col gap-2 rounded-xl bg-midnight/40 px-4 py-3 text-xs text-cool-grey sm:flex-row sm:items-center sm:justify-between">
        <span className="inline-flex items-center gap-1.5">
          <Recycle size={14} className="text-emerald-brand" />
          {progress.summary ?? (active ? "Revalidating and moving selected files to the Recycle Bin..." : "")}
        </span>
        {progress.bytesBefore > 0 && (
          <span className="inline-flex items-center gap-1.5">
            <HardDrive size={14} />
            Affected drive free space: {formatBytes(progress.bytesBefore)} → {formatBytes(progress.bytesAfter)}
          </span>
        )}
      </div>
      <p className="mt-2 text-[11px] text-cool-grey">
        Recycle Bin files remain on disk until the bin is emptied, so free space may not increase immediately.
      </p>

      {progress.errors.length > 0 && (
        <div className="mt-3">
          <button
            type="button"
            onClick={() => setShowErrors((v) => !v)}
            className="inline-flex items-center gap-1.5 text-xs font-medium text-amber-brand hover:text-amber-300 transition-colors cursor-pointer"
          >
            <AlertTriangle size={14} />
            {progress.errors.length} skipped / failed detail(s)
            {showErrors ? <ChevronUp size={14} /> : <ChevronDown size={14} />}
          </button>
          {showErrors && (
            <ul className="mt-2 max-h-48 space-y-1 overflow-auto rounded-xl bg-midnight/50 p-3 font-mono text-[11px] text-cool-grey">
              {progress.errors.map((error, index) => (
                <li key={`${error}-${index}`} className="break-all">
                  {error}
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </section>
  );
}
