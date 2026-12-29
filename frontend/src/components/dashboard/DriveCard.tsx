import { AlertTriangle, Cpu, HardDrive, Play, Server } from "lucide-react";
import type { DriveInfo } from "../../types/storage";
import { formatBytes } from "../../utils/format";
import { Button } from "../ui/Button";
import { StatusBadge } from "../ui/StatusBadge";
import { UsageBar } from "../ui/UsageBar";

type Props = {
  drive: DriveInfo;
  selected?: boolean;
  busy?: boolean;
  actionLabel?: string;
  onAnalyze?: (drive: DriveInfo) => void;
};

export function DriveCard({ drive, selected = false, busy = false, actionLabel = "Analyze", onAnalyze }: Props) {
  const highlight = selected
    ? "border-cyan-electric/50 bg-cyan-electric/5 shadow-[0_0_24px_rgba(6,182,212,0.08)]"
    : "border-white/10 bg-slate-dark/60 hover:border-white/20";

  return (
    <article
      className={`rounded-2xl border p-5 transition-all duration-200 ${highlight} ${
        drive.isReady ? "" : "opacity-80"
      }`}
    >
      <div className="flex items-start justify-between gap-3">
        <div className="flex items-center gap-3 min-w-0">
          <div
            className={`flex h-11 w-11 shrink-0 items-center justify-center rounded-xl ${
              drive.isReady
                ? "bg-cyan-electric/15 text-cyan-electric"
                : "bg-white/5 text-cool-grey"
            }`}
          >
            <HardDrive size={20} />
          </div>
          <div className="min-w-0">
            <div className="flex items-center gap-2">
              <h3 className="text-base font-semibold text-off-white">{drive.name}</h3>
              {drive.isSystemDrive && (
                <span className="inline-flex items-center gap-1 rounded-md bg-violet-electric/15 px-1.5 py-0.5 text-[10px] font-medium text-violet-electric">
                  <Server size={10} /> System
                </span>
              )}
            </div>
            <p className="truncate text-xs text-cool-grey" title={drive.label}>
              {drive.label}
            </p>
          </div>
        </div>
        <StatusBadge status={drive.isReady ? "Ready" : "Unavailable"} />
      </div>

      <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-cool-grey">
        <span className="inline-flex items-center gap-1.5">
          <Cpu size={12} /> {drive.driveType}
        </span>
        <span className="inline-flex items-center gap-1.5">
          <HardDrive size={12} /> {drive.driveFormat}
        </span>
      </div>

      {drive.isReady ? (
        <>
          <div className="mt-4">
            <UsageBar percent={drive.usagePercent} showLabel />
          </div>
          <dl className="mt-4 grid grid-cols-3 gap-2 text-xs">
            <div>
              <dt className="text-cool-grey">Total</dt>
              <dd className="mt-0.5 font-medium text-off-white">{formatBytes(drive.totalBytes)}</dd>
            </div>
            <div>
              <dt className="text-cool-grey">Used</dt>
              <dd className="mt-0.5 font-medium text-cyan-electric">{formatBytes(drive.usedBytes)}</dd>
            </div>
            <div>
              <dt className="text-cool-grey">Free</dt>
              <dd className="mt-0.5 font-medium text-emerald-brand">{formatBytes(drive.freeBytes)}</dd>
            </div>
          </dl>
        </>
      ) : (
        <p className="mt-4 flex items-center gap-2 text-xs text-cool-grey">
          <AlertTriangle size={14} className="text-amber-brand" />
          Drive is not ready. Check the media or connection before analyzing.
        </p>
      )}

      {onAnalyze && (
        <div className="mt-4">
          <Button
            size="sm"
            variant={selected ? "primary" : "secondary"}
            onClick={() => onAnalyze(drive)}
            disabled={!drive.isReady || busy}
            loading={busy && selected}
            icon={<Play size={13} />}
            className="w-full"
          >
            {drive.isReady ? actionLabel : "Drive unavailable"}
          </Button>
        </div>
      )}
    </article>
  );
}
