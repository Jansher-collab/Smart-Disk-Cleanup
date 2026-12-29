import { Link } from "react-router-dom";
import { Activity, AlertTriangle, ArrowUpRight, Clock } from "lucide-react";
import type { ScanProgress } from "../../types/storage";
import { formatBytes, formatDuration, formatTimestamp } from "../../utils/format";
import { Card } from "../ui/Card";
import { EmptyState } from "../ui/StateBlocks";
import { StatusBadge } from "../ui/StatusBadge";

type Props = {
  scans: ScanProgress[];
};

export function RecentScansPanel({ scans }: Props) {
  return (
    <Card title="Recent Scan Activity" subtitle="Scan metadata saved in local MongoDB (no file contents)">
      {scans.length === 0 ? (
        <EmptyState
          icon={<Activity size={20} />}
          title="No scans recorded yet"
          description="Start a drive analysis to record scan statistics and history."
        />
      ) : (
        <ul className="divide-y divide-white/5">
          {scans.map((scan) => {
            const inner = (
              <>
                <div className="flex items-center gap-3 min-w-0">
                  <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-white/5 text-cyan-electric">
                    <Activity size={16} />
                  </div>
                  <div className="min-w-0">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="text-sm font-medium text-off-white">
                        {scan.drive ?? "Unknown drive"}
                        {scan.driveLabel ? ` · ${scan.driveLabel}` : ""}
                      </span>
                      <StatusBadge status={scan.status} />
                    </div>
                    <p className="mt-0.5 flex flex-wrap items-center gap-x-3 gap-y-0.5 text-xs text-cool-grey">
                      <span className="inline-flex items-center gap-1">
                        <Clock size={11} /> {formatTimestamp(scan.startedAtUtc)} ·{" "}
                        {formatDuration(scan.startedAtUtc, scan.completedAtUtc)}
                      </span>
                      <span>{scan.totalFilesScanned.toLocaleString()} files</span>
                      <span>{formatBytes(scan.totalBytesScanned)}</span>
                      {scan.errorCount > 0 && (
                        <span className="inline-flex items-center gap-1 text-amber-brand">
                          <AlertTriangle size={11} /> {scan.errorCount} skipped
                        </span>
                      )}
                    </p>
                  </div>
                </div>
                <ArrowUpRight size={16} className="shrink-0 text-cool-grey group-hover:text-cyan-electric transition-colors" />
              </>
            );

            return (
              <li key={scan.scanId}>
                <Link
                  to={`/analyzer?scan=${encodeURIComponent(scan.scanId)}`}
                  className="group flex items-center justify-between gap-3 px-1 py-3 transition-colors hover:bg-white/[0.03] rounded-lg"
                >
                  {inner}
                </Link>
              </li>
            );
          })}
        </ul>
      )}
    </Card>
  );
}
