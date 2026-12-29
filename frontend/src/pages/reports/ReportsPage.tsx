import { useEffect, useState } from "react";
import { FileSpreadsheet, FileText, RefreshCw, BarChart3 } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { StatusBadge } from "../../components/ui/StatusBadge";
import { EmptyState, ErrorState, LoadingState } from "../../components/ui/StateBlocks";
import { reportService } from "../../services/reportService";
import { useSettingsStore } from "../../store/settingsStore";
import type { StorageReport } from "../../types/phase5";
import { formatBytes, formatTimestamp } from "../../utils/format";

function fmtBytes(v?: number | null): string {
  return v === null || v === undefined ? "Unavailable" : formatBytes(v);
}
function fmtPercent(v?: number | null): string {
  return v === null || v === undefined ? "Unavailable" : `${v.toFixed(1)}%`;
}
function fmtSignedBytes(v?: number | null): string {
  if (v === null || v === undefined) return "Unavailable";
  const sign = v > 0 ? "+" : "";
  return `${sign}${formatBytes(v)}`;
}

export function ReportsPage() {
  const settings = useSettingsStore((s) => s.settings);
  const [report, setReport] = useState<StorageReport | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [exporting, setExporting] = useState<"csv" | "pdf" | null>(null);
  const [exportError, setExportError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      setReport(await reportService.getReport());
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load report.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const next = await reportService.getReport();
        if (!cancelled) setReport(next);
      } catch (e) {
        if (!cancelled) setError(e instanceof Error ? e.message : "Unable to load report.");
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const onExport = async (format: "csv" | "pdf") => {
    setExportError(null);
    setExporting(format);
    try {
      await reportService.exportReport(format);
    } catch (e) {
      setExportError(e instanceof Error ? e.message : "Export failed.");
    } finally {
      setExporting(null);
    }
  };

  const defaultFormat = settings?.defaultReportFormat ?? "csv";

  return (
    <div className="space-y-6">
      <PageHeader
        title="Storage Reports"
        description="Real storage, scan, and cleanup reports from persisted metadata and live drive readings."
        icon={BarChart3}
        actions={
          <>
            <Button variant="secondary" icon={<RefreshCw size={16} />} onClick={() => void load()} loading={loading}>Refresh</Button>
            <Button variant={defaultFormat === "csv" ? "primary" : "secondary"} icon={<FileSpreadsheet size={16} />} onClick={() => void onExport("csv")} loading={exporting === "csv"} disabled={loading || !report}>
              Export CSV
            </Button>
            <Button variant={defaultFormat === "pdf" ? "primary" : "secondary"} icon={<FileText size={16} />} onClick={() => void onExport("pdf")} loading={exporting === "pdf"} disabled={loading || !report}>
              Export PDF
            </Button>
          </>
        }
      />

      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {exportError && <ErrorState message={exportError} />}

      {loading && !report ? (
        <Card title="Loading report"><LoadingState label="Building report from real data..." /></Card>
      ) : !report ? (
        <Card title="Report unavailable"><EmptyState title="No report data" description="The report could not be built." /></Card>
      ) : (
        <>
          <Card title="Report summary" subtitle={`Generated ${formatTimestamp(report.generatedAtUtc)}. Values match exported report data.`}>
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              <Metric label="Total capacity" value={report.liveStorage ? formatBytes(report.liveStorage.totalBytes) : "Unavailable"} />
              <Metric label="Used" value={report.liveStorage ? formatBytes(report.liveStorage.usedBytes) : "Unavailable"} />
              <Metric label="Free" value={report.liveStorage ? formatBytes(report.liveStorage.freeBytes) : "Unavailable"} />
              <Metric label="Usage" value={report.liveStorage ? `${report.liveStorage.usagePercent.toFixed(1)}%` : "Unavailable"} />
              <Metric label="Scan records" value={String(report.historicalSummary.scanCount)} />
              <Metric label="Cleanup records" value={String(report.historicalSummary.cleanupCount)} />
              <Metric label="Recycled (verified)" value={formatBytes(report.cleanupSummary.bytesReclaimed)} />
              <Metric label="Reliable before/after ops" value={String(report.cleanupSummary.reliableBeforeAfterCount)} />
            </div>
            <div className="mt-4 rounded-xl border border-amber-brand/30 bg-amber-brand/10 px-4 py-3 text-sm text-amber-200">
              Recycled file size is the verified size of files moved to the Recycle Bin. It is <span className="font-semibold">not</span> the same as actual freed disk space. Free space may not increase until the Recycle Bin is emptied.
            </div>
          </Card>

          <Card title="Drive-wise storage" subtitle="Live local drive snapshot (when available).">
            {!report.liveStorage || report.liveStorage.drives.length === 0 ? (
              <EmptyState title="Live drive data unavailable" description="No live drive snapshot could be read. Persisted drive reports may still be available below." />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full min-w-[760px] text-left text-sm">
                  <thead className="text-xs text-cool-grey">
                    <tr className="border-b border-white/10">
                      <th className="py-2 pr-3 font-medium">Drive</th>
                      <th className="py-2 pr-3 font-medium">Label</th>
                      <th className="py-2 pr-3 font-medium">Type</th>
                      <th className="py-2 pr-3 font-medium">Total</th>
                      <th className="py-2 pr-3 font-medium">Used</th>
                      <th className="py-2 pr-3 font-medium">Free</th>
                      <th className="py-2 font-medium">Usage</th>
                    </tr>
                  </thead>
                  <tbody>
                    {report.liveStorage.drives.map((d) => (
                      <tr key={d.name} className="border-b border-white/5">
                        <td className="py-2 pr-3 text-off-white">{d.name}</td>
                        <td className="py-2 pr-3 text-cool-grey">{d.label || "—"}</td>
                        <td className="py-2 pr-3 text-cool-grey">{d.isReady ? d.driveType : "Not ready"}</td>
                        <td className="py-2 pr-3 text-cool-grey">{d.isReady ? formatBytes(d.totalBytes) : "Unavailable"}</td>
                        <td className="py-2 pr-3 text-cool-grey">{d.isReady ? formatBytes(d.usedBytes) : "Unavailable"}</td>
                        <td className="py-2 pr-3 text-cool-grey">{d.isReady ? formatBytes(d.freeBytes) : "Unavailable"}</td>
                        <td className="py-2 text-cool-grey">{d.isReady ? `${d.usagePercent.toFixed(1)}%` : "Unavailable"}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Card>

          <div className="grid grid-cols-1 gap-6 xl:grid-cols-2">
            <Card title="Category breakdown" subtitle={report.categoryBreakdown ? `Source scan ${report.categoryBreakdown.sourceScanId} (${formatTimestamp(report.categoryBreakdown.sourceScannedAtUtc)})` : "No completed drive analysis with categories."}>
              {!report.categoryBreakdown || report.categoryBreakdown.categories.length === 0 ? (
                <EmptyState title="No category data" description="Run a drive analysis to store category metadata." />
              ) : (
                <div className="space-y-2">
                  {report.categoryBreakdown.categories.map((c) => (
                    <div key={c.category} className="flex items-center justify-between gap-4 rounded-lg border border-white/5 bg-white/[0.02] px-3 py-2 text-sm">
                      <div>
                        <p className="text-off-white">{c.category}</p>
                        <p className="text-xs text-cool-grey">{c.files.toLocaleString()} files</p>
                      </div>
                      <div className="text-right">
                        <p className="text-off-white">{formatBytes(c.bytes)}</p>
                        <p className="text-xs text-cool-grey">{c.percent.toFixed(1)}%</p>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </Card>

            <Card title="Drive analysis reports" subtitle="Latest completed drive scan per drive (persisted).">
              {report.driveReports.length === 0 ? (
                <EmptyState title="No drive analysis reports" description="Complete a drive analysis to create a persisted report." />
              ) : (
                <div className="space-y-3">
                  {report.driveReports.map((d) => (
                    <div key={d.scanId} className="rounded-xl border border-white/10 bg-white/[0.02] p-3 text-sm">
                      <div className="flex items-center justify-between gap-3">
                        <p className="font-medium text-off-white">{d.drive} {d.driveLabel ? <span className="text-cool-grey">({d.driveLabel})</span> : null}</p>
                        <span className="text-xs text-cool-grey">{formatTimestamp(d.scannedAtUtc)}</span>
                      </div>
                      <p className="mt-1 text-xs text-cool-grey">
                        Total {fmtBytes(d.totalBytes)} • Used {fmtBytes(d.usedBytes)} • Free {fmtBytes(d.freeBytes)} • Usage {fmtPercent(d.usagePercent)}
                      </p>
                      <p className="mt-1 text-xs text-cool-grey">Files scanned: {d.filesScanned.toLocaleString()} • Bytes scanned: {formatBytes(d.bytesScanned)}</p>
                    </div>
                  ))}
                </div>
              )}
            </Card>
          </div>

          <div className="grid grid-cols-1 gap-6 xl:grid-cols-3">
            <FindingCard title="Large files summary" summary={report.largeFilesSummary} empty="No completed large-file scan recorded." />
            <FindingCard title="Temporary files summary" summary={report.tempFilesSummary} empty="No completed temp-file scan recorded." />
            <Card title="Duplicate files summary" subtitle={report.duplicatesSummary ? `Scan ${report.duplicatesSummary.scanId}` : "No completed duplicate scan recorded."}>
              {!report.duplicatesSummary ? (
                <EmptyState title="No duplicate summary" description="Run a duplicate scan to include duplicate metadata." />
              ) : (
                <div className="space-y-2 text-sm">
                  <InfoLine label="Scanned" value={formatTimestamp(report.duplicatesSummary.scannedAtUtc)} />
                  <InfoLine label="Groups" value={String(report.duplicatesSummary.groupCount)} />
                  <InfoLine label="Duplicate files" value={String(report.duplicatesSummary.duplicateFileCount)} />
                  <InfoLine label="Redundant size" value={formatBytes(report.duplicatesSummary.redundantBytes)} />
                  <InfoLine label="Findings metadata" value={report.duplicatesSummary.findingsAvailable ? "Available" : "Unavailable"} />
                  <InfoLine label="Truncated" value={report.duplicatesSummary.truncated ? "Yes" : "No"} />
                  {report.duplicatesSummary.summary && <p className="pt-2 text-xs text-cool-grey">{report.duplicatesSummary.summary}</p>}
                </div>
              )}
            </Card>
          </div>

          <Card title="Cleanup operations" subtitle="Recent cleanup operations. Before/after free space is shown only when reliably recorded.">
            {report.cleanupOperations.length === 0 ? (
              <EmptyState title="No cleanup operations" description="Safe cleanup operations will appear here after they run." />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full min-w-[980px] text-left text-sm">
                  <thead className="text-xs text-cool-grey">
                    <tr className="border-b border-white/10">
                      <th className="py-2 pr-3 font-medium">When</th>
                      <th className="py-2 pr-3 font-medium">Status</th>
                      <th className="py-2 pr-3 font-medium">Drive</th>
                      <th className="py-2 pr-3 font-medium">Recycled</th>
                      <th className="py-2 pr-3 font-medium">Skipped/Failed</th>
                      <th className="py-2 pr-3 font-medium">Recycled size</th>
                      <th className="py-2 pr-3 font-medium">Free before → after</th>
                      <th className="py-2 font-medium">Observed change</th>
                    </tr>
                  </thead>
                  <tbody>
                    {report.cleanupOperations.map((op) => (
                      <tr key={op.cleanupId} className="border-b border-white/5">
                        <td className="py-2 pr-3 text-cool-grey whitespace-nowrap">{formatTimestamp(op.startedAtUtc)}</td>
                        <td className="py-2 pr-3"><StatusBadge status={op.status} /></td>
                        <td className="py-2 pr-3 text-cool-grey">{op.driveName ?? "—"}</td>
                        <td className="py-2 pr-3 text-cool-grey">{op.filesSucceeded}</td>
                        <td className="py-2 pr-3 text-cool-grey">{op.filesSkipped}/{op.filesFailed}</td>
                        <td className="py-2 pr-3 text-cool-grey">{formatBytes(op.bytesReclaimed)}</td>
                        <td className="py-2 pr-3 text-cool-grey">{op.bytesBefore != null && op.bytesAfter != null ? `${formatBytes(op.bytesBefore)} → ${formatBytes(op.bytesAfter)}` : "Unavailable"}</td>
                        <td className="py-2 text-cool-grey">{fmtSignedBytes(op.observedFreeSpaceChange)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Card>

          <Card title="Notes" subtitle="Data-handling and reliability notes.">
            <ul className="list-disc space-y-2 pl-5 text-sm text-cool-grey">
              {report.notes.map((note) => <li key={note}>{note}</li>)}
            </ul>
          </Card>
        </>
      )}
    </div>
  );
}

function FindingCard({ title, summary, empty }: { title: string; summary: StorageReport["largeFilesSummary"]; empty: string }) {
  return (
    <Card title={title} subtitle={summary ? `Scan ${summary.scanId}` : empty}>
      {!summary ? (
        <EmptyState title="No data" description={empty} />
      ) : (
        <div className="space-y-2 text-sm">
          <InfoLine label="Scanned" value={formatTimestamp(summary.scannedAtUtc)} />
          <InfoLine label="Results" value={String(summary.resultCount)} />
          <InfoLine label="Flagged size" value={formatBytes(summary.totalFlaggedBytes)} />
          <InfoLine label="Findings metadata" value={summary.findingsAvailable ? "Available" : "Unavailable"} />
          <InfoLine label="Truncated" value={summary.truncated ? "Yes" : "No"} />
          {summary.topFiles.length > 0 && (
            <div className="pt-2">
              <p className="mb-2 text-xs font-medium text-off-white">Top files</p>
              <ul className="space-y-1 text-xs text-cool-grey">
                {summary.topFiles.slice(0, 5).map((f) => (
                  <li key={`${f.path}-${f.sizeBytes}`} className="flex justify-between gap-3">
                    <span className="truncate" title={f.path}>{f.name}</span>
                    <span className="shrink-0">{formatBytes(f.sizeBytes)}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}
    </Card>
  );
}

function Metric({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl border border-white/10 bg-white/[0.02] px-3 py-3">
      <p className="text-xs text-cool-grey">{label}</p>
      <p className="mt-1 text-lg font-semibold text-off-white">{value}</p>
    </div>
  );
}

function InfoLine({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-center justify-between gap-3">
      <span className="text-cool-grey">{label}</span>
      <span className="text-off-white">{value}</span>
    </div>
  );
}
