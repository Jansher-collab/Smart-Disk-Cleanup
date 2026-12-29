import { useState } from "react";
import { AlertTriangle, ChevronDown, ChevronUp, Folder, RefreshCw } from "lucide-react";
import type { ScanProgress } from "../../types/storage";
import { formatBytes, formatDuration, formatTimestamp } from "../../utils/format";
import { StorageCategoryChart } from "../dashboard/StorageCategoryChart";
import { Button } from "../ui/Button";
import { Card } from "../ui/Card";
import { StatusBadge } from "../ui/StatusBadge";

type Props = {
  scan: ScanProgress;
  onReanalyze: (driveName: string) => void;
  starting: boolean;
};

export function DriveAnalysisResults({ scan, onReanalyze, starting }: Props) {
  const [showErrors, setShowErrors] = useState(false);
  const hasErrors = scan.scanErrors.length > 0 || Boolean(scan.errorMessage);

  return (
    <div className="space-y-4">
      <Card
        title={`Analysis Results · ${scan.drive ?? "Drive"}`}
        subtitle={`${scan.driveLabel ?? "Unknown label"} · ${scan.driveType ?? "Unknown type"} · ${
          scan.driveFormat ?? "Unknown format"
        }`}
      >
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex flex-wrap items-center gap-2 text-xs text-cool-grey">
            <StatusBadge status={scan.status} />
            <span>Started {formatTimestamp(scan.startedAtUtc)}</span>
            <span>·</span>
            <span>{formatDuration(scan.startedAtUtc, scan.completedAtUtc)}</span>
          </div>
          {scan.drive && (
            <Button
              size="sm"
              onClick={() => onReanalyze(scan.drive!)}
              loading={starting}
              icon={<RefreshCw size={13} />}
            >
              Re-analyze
            </Button>
          )}
        </div>

        <dl className="mt-4 grid grid-cols-2 gap-3 sm:grid-cols-4">
          <div className="rounded-xl bg-midnight/40 p-3">
            <dt className="text-xs text-cool-grey">Drive Capacity</dt>
            <dd className="mt-1 text-sm font-semibold text-off-white">
              {formatBytes(scan.driveTotalBytes)}
            </dd>
          </div>
          <div className="rounded-xl bg-midnight/40 p-3">
            <dt className="text-xs text-cool-grey">Drive Used / Free</dt>
            <dd className="mt-1 text-sm font-semibold text-cyan-electric">
              {formatBytes(scan.driveUsedBytes)} / {formatBytes(scan.driveFreeBytes)}
            </dd>
          </div>
          <div className="rounded-xl bg-midnight/40 p-3">
            <dt className="text-xs text-cool-grey">Files Scanned</dt>
            <dd className="mt-1 text-sm font-semibold text-off-white">
              {scan.totalFilesScanned.toLocaleString()}
            </dd>
          </div>
          <div className="rounded-xl bg-midnight/40 p-3">
            <dt className="text-xs text-cool-grey">Data Scanned</dt>
            <dd className="mt-1 text-sm font-semibold text-violet-electric">
              {formatBytes(scan.totalBytesScanned)}
            </dd>
          </div>
        </dl>

        {scan.summary && <p className="mt-3 text-xs text-cool-grey">{scan.summary}</p>}
      </Card>

      <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
        <StorageCategoryChart
          stats={scan.categoryStats}
          title="Category Distribution"
          subtitle="Based on file extensions from this scan"
        />

        <Card title="Largest Top-Level Folders" subtitle="Top folders by scanned file metadata">
          {scan.topFolders.length === 0 ? (
            <p className="text-sm text-cool-grey">No folder statistics recorded for this scan.</p>
          ) : (
            <ul className="space-y-3">
              {scan.topFolders.map((folder) => (
                <li key={folder.path}>
                  <div className="flex items-center justify-between gap-3 text-xs">
                    <span className="flex min-w-0 items-center gap-2 text-off-white">
                      <Folder size={13} className="shrink-0 text-cyan-electric" />
                      <span className="truncate" title={folder.path}>
                        {folder.path}
                      </span>
                    </span>
                    <span className="shrink-0 font-medium text-cool-grey">
                      {formatBytes(folder.bytes)} · {folder.files.toLocaleString()} files
                    </span>
                  </div>
                  <div className="mt-1.5 h-1.5 w-full overflow-hidden rounded-full bg-white/10">
                    <div
                      className="h-full rounded-full bg-violet-electric"
                      style={{
                        width: `${Math.min(
                          100,
                          scan.totalBytesScanned > 0
                            ? (folder.bytes / scan.totalBytesScanned) * 100
                            : 0
                        )}%`,
                      }}
                    />
                  </div>
                </li>
              ))}
            </ul>
          )}
        </Card>
      </div>

      {hasErrors && (
        <Card title="Scan Warnings" subtitle="Inaccessible items were skipped; no files were modified">
          {scan.errorMessage && (
            <p className="mb-3 text-xs text-rose-300">{scan.errorMessage}</p>
          )}
          <button
            type="button"
            onClick={() => setShowErrors((v) => !v)}
            className="flex items-center gap-2 text-xs font-medium text-amber-brand hover:text-amber-300 transition-colors cursor-pointer"
          >
            <AlertTriangle size={14} />
            {scan.errorCount.toLocaleString()} skipped items
            {showErrors ? <ChevronUp size={14} /> : <ChevronDown size={14} />}
          </button>
          {showErrors && scan.scanErrors.length > 0 && (
            <ul className="mt-3 max-h-56 space-y-1 overflow-auto rounded-xl bg-midnight/50 p-3 font-mono text-[11px] text-cool-grey">
              {scan.scanErrors.map((error, index) => (
                <li key={`${error}-${index}`} className="break-all">
                  {error}
                </li>
              ))}
            </ul>
          )}
        </Card>
      )}
    </div>
  );
}
