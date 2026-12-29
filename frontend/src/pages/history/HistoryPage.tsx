import { useEffect, useState } from "react";
import { Clock3, Eye, Filter, RefreshCw, Search } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { StatusBadge } from "../../components/ui/StatusBadge";
import { EmptyState, ErrorState, LoadingState } from "../../components/ui/StateBlocks";
import { historyService } from "../../services/historyService";
import { useSettingsStore } from "../../store/settingsStore";
import type { CleanupHistoryDetail, CleanupHistoryItem, ScanHistoryDetail, ScanHistoryItem } from "../../types/phase5";
import { formatBytes, formatTimestamp } from "../../utils/format";

type Tab = "scans" | "cleanups";

function formatDuration(seconds?: number | null): string {
  if (seconds === null || seconds === undefined) return "—";
  if (seconds < 60) return `${seconds}s`;
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  if (m < 60) return `${m}m ${s}s`;
  const h = Math.floor(m / 60);
  return `${h}h ${m % 60}m`;
}

export function HistoryPage() {
  const settings = useSettingsStore((s) => s.settings);
  const [tab, setTab] = useState<Tab>("scans");

  // Scan history state
  const [scanSearch, setScanSearch] = useState("");
  const [scanType, setScanType] = useState("All");
  const [scanStatus, setScanStatus] = useState("All");
  const [scanSortBy, setScanSortBy] = useState("date");
  const [scanSortDir, setScanSortDir] = useState<"asc" | "desc">("desc");
  const [scanPage, setScanPage] = useState(1);
  const [scanPageSizeOverride, setScanPageSizeOverride] = useState<number | null>(null);
  const scanPageSize = scanPageSizeOverride ?? settings?.defaultHistoryPageSize ?? 20;
  const [scanItems, setScanItems] = useState<ScanHistoryItem[]>([]);
  const [scanTotal, setScanTotal] = useState(0);
  const [scanTotalPages, setScanTotalPages] = useState(0);
  const [scanLoading, setScanLoading] = useState(false);
  const [scanError, setScanError] = useState<string | null>(null);
  const [scanDetail, setScanDetail] = useState<ScanHistoryDetail | null>(null);
  const [scanDetailLoading, setScanDetailLoading] = useState(false);
  const [scanReloadKey, setScanReloadKey] = useState(0);

  // Cleanup history state
  const [cleanupSearch, setCleanupSearch] = useState("");
  const [cleanupStatus, setCleanupStatus] = useState("All");
  const [cleanupSortBy, setCleanupSortBy] = useState("date");
  const [cleanupSortDir, setCleanupSortDir] = useState<"asc" | "desc">("desc");
  const [cleanupPage, setCleanupPage] = useState(1);
  const [cleanupPageSizeOverride, setCleanupPageSizeOverride] = useState<number | null>(null);
  const cleanupPageSize = cleanupPageSizeOverride ?? settings?.defaultHistoryPageSize ?? 20;
  const [cleanupItems, setCleanupItems] = useState<CleanupHistoryItem[]>([]);
  const [cleanupTotal, setCleanupTotal] = useState(0);
  const [cleanupTotalPages, setCleanupTotalPages] = useState(0);
  const [cleanupLoading, setCleanupLoading] = useState(false);
  const [cleanupError, setCleanupError] = useState<string | null>(null);
  const [cleanupDetail, setCleanupDetail] = useState<CleanupHistoryDetail | null>(null);
  const [cleanupDetailLoading, setCleanupDetailLoading] = useState(false);
  const [cleanupReloadKey, setCleanupReloadKey] = useState(0);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setScanLoading(true);
      setScanError(null);
      try {
        const result = await historyService.getScans({
          search: scanSearch || undefined,
          scanType: scanType === "All" ? undefined : scanType,
          status: scanStatus === "All" ? undefined : scanStatus,
          sortBy: scanSortBy,
          sortDirection: scanSortDir,
          page: scanPage,
          pageSize: scanPageSize,
        });
        if (cancelled) return;
        setScanItems(result.items);
        setScanTotal(result.totalCount);
        setScanTotalPages(result.totalPages);
      } catch (e) {
        if (!cancelled) setScanError(e instanceof Error ? e.message : "Unable to load scan history.");
      } finally {
        if (!cancelled) setScanLoading(false);
      }
    })();
    return () => { cancelled = true; };
  }, [scanSearch, scanType, scanStatus, scanSortBy, scanSortDir, scanPage, scanPageSize, scanReloadKey]);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setCleanupLoading(true);
      setCleanupError(null);
      try {
        const result = await historyService.getCleanups({
          search: cleanupSearch || undefined,
          status: cleanupStatus === "All" ? undefined : cleanupStatus,
          sortBy: cleanupSortBy,
          sortDirection: cleanupSortDir,
          page: cleanupPage,
          pageSize: cleanupPageSize,
        });
        if (cancelled) return;
        setCleanupItems(result.items);
        setCleanupTotal(result.totalCount);
        setCleanupTotalPages(result.totalPages);
      } catch (e) {
        if (!cancelled) setCleanupError(e instanceof Error ? e.message : "Unable to load cleanup history.");
      } finally {
        if (!cancelled) setCleanupLoading(false);
      }
    })();
    return () => { cancelled = true; };
  }, [cleanupSearch, cleanupStatus, cleanupSortBy, cleanupSortDir, cleanupPage, cleanupPageSize, cleanupReloadKey]);

  const openScanDetail = async (id: string) => {
    setScanDetailLoading(true);
    try {
      setScanDetail(await historyService.getScanDetail(id));
    } catch (e) {
      setScanError(e instanceof Error ? e.message : "Unable to load scan details.");
    } finally {
      setScanDetailLoading(false);
    }
  };

  const openCleanupDetail = async (id: string) => {
    setCleanupDetailLoading(true);
    try {
      setCleanupDetail(await historyService.getCleanupDetail(id));
    } catch (e) {
      setCleanupError(e instanceof Error ? e.message : "Unable to load cleanup details.");
    } finally {
      setCleanupDetailLoading(false);
    }
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="History"
        description="Review past scan and cleanup metadata stored in MongoDB. Records are metadata-only."
        icon={Clock3}
        actions={
          <Button
            variant="secondary"
            icon={<RefreshCw size={16} />}
            onClick={() => { setScanReloadKey((k) => k + 1); setCleanupReloadKey((k) => k + 1); }}
            loading={scanLoading || cleanupLoading}
          >
            Refresh
          </Button>
        }
      />

      <div className="flex gap-2">
        {(["scans", "cleanups"] as Tab[]).map((t) => (
          <button
            key={t}
            type="button"
            onClick={() => setTab(t)}
            className={`rounded-xl px-4 py-2 text-sm font-medium transition-colors ${
              tab === t ? "bg-cyan-electric/15 text-cyan-electric border border-cyan-electric/30" : "text-cool-grey hover:bg-white/5 border border-transparent"
            }`}
          >
            {t === "scans" ? "Scan history" : "Cleanup history"}
          </button>
        ))}
      </div>

      {tab === "scans" ? (
        <div className="space-y-6">
          <Card title="Scan history" subtitle="Search, filter, sort, and inspect past scans.">
            <div className="mb-4 grid grid-cols-1 gap-3 md:grid-cols-5">
              <label className="md:col-span-2">
                <span className="mb-1 block text-xs text-cool-grey">Search</span>
                <div className="relative">
                  <Search size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-cool-grey" />
                  <input value={scanSearch} onChange={(e) => { setScanPage(1); setScanSearch(e.target.value); }} placeholder="Drive, path, summary, id..." className="w-full rounded-xl border border-white/10 bg-midnight py-2 pl-9 pr-3 text-sm text-off-white outline-none focus:border-cyan-electric/50" />
                </div>
              </label>
              <Select label="Type" value={scanType} onChange={(v) => { setScanPage(1); setScanType(v); }} options={["All", "Drive", "LargeFiles", "TempFiles", "Duplicates"]} />
              <Select label="Status" value={scanStatus} onChange={(v) => { setScanPage(1); setScanStatus(v); }} options={["All", "Pending", "Running", "Completed", "Cancelled", "Failed"]} />
              <Select label="Sort" value={`${scanSortBy}:${scanSortDir}`} onChange={(v) => { const [by, dir] = v.split(":"); setScanSortBy(by); setScanSortDir(dir as "asc" | "desc"); setScanPage(1); }} options={["date:desc", "date:asc", "duration:desc", "duration:asc", "results:desc", "results:asc", "type:asc", "status:asc"]} />
            </div>

            {scanError && <ErrorState message={scanError} onRetry={() => setScanReloadKey((k) => k + 1)} />}
            {scanLoading && scanItems.length === 0 ? (
              <LoadingState label="Loading scan history..." />
            ) : scanItems.length === 0 ? (
              <EmptyState title="No scan history found" description="Run a scan, or adjust filters. Incomplete/cancelled/failed scans are recorded when available." />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full min-w-[900px] text-left text-sm">
                  <thead className="text-xs text-cool-grey">
                    <tr className="border-b border-white/10">
                      <th className="py-2 pr-3 font-medium">When</th>
                      <th className="py-2 pr-3 font-medium">Type</th>
                      <th className="py-2 pr-3 font-medium">Status</th>
                      <th className="py-2 pr-3 font-medium">Target</th>
                      <th className="py-2 pr-3 font-medium">Duration</th>
                      <th className="py-2 pr-3 font-medium">Results</th>
                      <th className="py-2 pr-3 font-medium">Summary</th>
                      <th className="py-2 font-medium"> </th>
                    </tr>
                  </thead>
                  <tbody>
                    {scanItems.map((item) => (
                      <tr key={item.scanId} className="border-b border-white/5 align-top">
                        <td className="py-3 pr-3 text-cool-grey whitespace-nowrap">{formatTimestamp(item.startedAtUtc ?? item.completedAtUtc)}</td>
                        <td className="py-3 pr-3">{item.scanType}</td>
                        <td className="py-3 pr-3"><StatusBadge status={item.status} /></td>
                        <td className="py-3 pr-3 text-cool-grey">{item.drive ?? item.rootPath ?? "—"}</td>
                        <td className="py-3 pr-3 text-cool-grey">{formatDuration(item.durationSeconds)}</td>
                        <td className="py-3 pr-3 text-cool-grey">{item.resultCount > 0 ? `${item.resultCount} items` : item.totalFilesScanned > 0 ? `${item.totalFilesScanned.toLocaleString()} files` : "—"}{item.totalBytesFlagged > 0 ? ` • ${formatBytes(item.totalBytesFlagged)}` : ""}</td>
                        <td className="py-3 pr-3 text-cool-grey max-w-[280px] truncate" title={item.summary ?? item.errorMessage ?? ""}>{item.summary ?? item.errorMessage ?? (item.isPartial ? "Incomplete record" : "—")}</td>
                        <td className="py-3">
                          <Button variant="ghost" size="sm" icon={<Eye size={14} />} onClick={() => void openScanDetail(item.scanId)}>Details</Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}

            <Pager page={scanPage} totalPages={scanTotalPages} total={scanTotal} pageSize={scanPageSize} onPage={setScanPage} onPageSize={(n) => { setScanPage(1); setScanPageSizeOverride(n); }} />
          </Card>

          <Card title="Scan details" subtitle={scanDetail ? `Scan ${scanDetail.item.scanId}` : "Select a scan to view details."}>
            {scanDetailLoading ? (
              <LoadingState label="Loading scan details..." />
            ) : !scanDetail ? (
              <EmptyState icon={<Filter size={20} />} title="No scan selected" description="Choose a scan record to view its metadata and findings summary." />
            ) : (
              <div className="space-y-4 text-sm">
                {scanDetail.dataAvailabilityNote && (
                  <div className="rounded-xl border border-amber-brand/30 bg-amber-brand/10 px-4 py-3 text-amber-200">{scanDetail.dataAvailabilityNote}</div>
                )}
                <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
                  <Info label="Type" value={scanDetail.item.scanType} />
                  <Info label="Status" value={scanDetail.item.status} />
                  <Info label="Started" value={formatTimestamp(scanDetail.item.startedAtUtc)} />
                  <Info label="Duration" value={formatDuration(scanDetail.item.durationSeconds)} />
                  <Info label="Files scanned" value={scanDetail.item.totalFilesScanned.toLocaleString()} />
                  <Info label="Flagged size" value={formatBytes(scanDetail.item.totalBytesFlagged)} />
                  <Info label="Errors" value={String(scanDetail.item.errorCount)} />
                  <Info label="Target" value={scanDetail.item.drive ?? scanDetail.item.rootPath ?? "—"} />
                </div>
                {scanDetail.scan.scanErrors?.length > 0 && (
                  <div>
                    <p className="mb-2 font-medium text-off-white">Error samples</p>
                    <ul className="list-disc space-y-1 pl-5 text-xs text-cool-grey">
                      {scanDetail.scan.scanErrors.slice(0, 10).map((err, i) => <li key={i}>{err}</li>)}
                    </ul>
                  </div>
                )}
                {scanDetail.findings && (
                  <div>
                    <p className="mb-2 font-medium text-off-white">Findings summary</p>
                    <p className="text-cool-grey">{scanDetail.findings.summary ?? "No summary available."}</p>
                    <p className="mt-1 text-xs text-cool-grey">
                      {scanDetail.findings.totalResultCount} result(s), {formatBytes(scanDetail.findings.totalFlaggedBytes)} flagged{scanDetail.findings.truncated ? " (truncated)" : ""}.
                    </p>
                  </div>
                )}
              </div>
            )}
          </Card>
        </div>
      ) : (
        <div className="space-y-6">
          <Card title="Cleanup history" subtitle="Recycle Bin cleanup operations with before/after availability.">
            <div className="mb-4 grid grid-cols-1 gap-3 md:grid-cols-4">
              <label className="md:col-span-2">
                <span className="mb-1 block text-xs text-cool-grey">Search</span>
                <div className="relative">
                  <Search size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-cool-grey" />
                  <input value={cleanupSearch} onChange={(e) => { setCleanupPage(1); setCleanupSearch(e.target.value); }} placeholder="Status, drive, summary, id..." className="w-full rounded-xl border border-white/10 bg-midnight py-2 pl-9 pr-3 text-sm text-off-white outline-none focus:border-cyan-electric/50" />
                </div>
              </label>
              <Select label="Status" value={cleanupStatus} onChange={(v) => { setCleanupPage(1); setCleanupStatus(v); }} options={["All", "Pending", "Running", "Completed", "Cancelled", "Failed", "PartiallyCompleted"]} />
              <Select label="Sort" value={`${cleanupSortBy}:${cleanupSortDir}`} onChange={(v) => { const [by, dir] = v.split(":"); setCleanupSortBy(by); setCleanupSortDir(dir as "asc" | "desc"); setCleanupPage(1); }} options={["date:desc", "date:asc", "size:desc", "size:asc", "files:desc", "files:asc", "status:asc"]} />
            </div>

            {cleanupError && <ErrorState message={cleanupError} onRetry={() => setCleanupReloadKey((k) => k + 1)} />}
            {cleanupLoading && cleanupItems.length === 0 ? (
              <LoadingState label="Loading cleanup history..." />
            ) : cleanupItems.length === 0 ? (
              <EmptyState title="No cleanup history found" description="Cleanup operations will appear here. Records are preserved even when operations fail or are cancelled." />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full min-w-[980px] text-left text-sm">
                  <thead className="text-xs text-cool-grey">
                    <tr className="border-b border-white/10">
                      <th className="py-2 pr-3 font-medium">When</th>
                      <th className="py-2 pr-3 font-medium">Status</th>
                      <th className="py-2 pr-3 font-medium">Files</th>
                      <th className="py-2 pr-3 font-medium">Recycled size</th>
                      <th className="py-2 pr-3 font-medium">Before/After free</th>
                      <th className="py-2 pr-3 font-medium">Summary</th>
                      <th className="py-2 font-medium"> </th>
                    </tr>
                  </thead>
                  <tbody>
                    {cleanupItems.map((item) => (
                      <tr key={item.cleanupId} className="border-b border-white/5 align-top">
                        <td className="py-3 pr-3 text-cool-grey whitespace-nowrap">{formatTimestamp(item.startedAtUtc ?? item.completedAtUtc)}</td>
                        <td className="py-3 pr-3"><StatusBadge status={item.status} /></td>
                        <td className="py-3 pr-3 text-cool-grey">
                          <span className="text-emerald-brand">{item.filesSucceeded} ok</span>
                          {item.filesSkipped > 0 ? <span className="text-amber-brand"> / {item.filesSkipped} skipped</span> : null}
                          {item.filesFailed > 0 ? <span className="text-rose-300"> / {item.filesFailed} failed</span> : null}
                        </td>
                        <td className="py-3 pr-3 text-cool-grey">{formatBytes(item.bytesReclaimed)}</td>
                        <td className="py-3 pr-3 text-cool-grey">
                          {item.bytesBefore != null && item.bytesAfter != null
                            ? `${formatBytes(item.bytesBefore)} → ${formatBytes(item.bytesAfter)}`
                            : <span title="Reliable before/after free-space reading was not recorded">Unavailable</span>}
                        </td>
                        <td className="py-3 pr-3 text-cool-grey max-w-[280px] truncate" title={item.summary ?? item.errorMessage ?? ""}>{item.summary ?? item.errorMessage ?? "—"}</td>
                        <td className="py-3">
                          <Button variant="ghost" size="sm" icon={<Eye size={14} />} onClick={() => void openCleanupDetail(item.cleanupId)}>Details</Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}

            <Pager page={cleanupPage} totalPages={cleanupTotalPages} total={cleanupTotal} pageSize={cleanupPageSize} onPage={setCleanupPage} onPageSize={(n) => { setCleanupPage(1); setCleanupPageSizeOverride(n); }} />
          </Card>

          <Card title="Cleanup details" subtitle={cleanupDetail ? `Cleanup ${cleanupDetail.item.cleanupId}` : "Select a cleanup record to view details."}>
            {cleanupDetailLoading ? (
              <LoadingState label="Loading cleanup details..." />
            ) : !cleanupDetail ? (
              <EmptyState icon={<Filter size={20} />} title="No cleanup selected" description="Choose a cleanup record to inspect outcomes and error samples." />
            ) : (
              <div className="space-y-4 text-sm">
                {cleanupDetail.dataAvailabilityNote && (
                  <div className="rounded-xl border border-amber-brand/30 bg-amber-brand/10 px-4 py-3 text-amber-200">{cleanupDetail.dataAvailabilityNote}</div>
                )}
                <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
                  <Info label="Status" value={cleanupDetail.item.status} />
                  <Info label="Started" value={formatTimestamp(cleanupDetail.item.startedAtUtc)} />
                  <Info label="Duration" value={formatDuration(cleanupDetail.item.durationSeconds)} />
                  <Info label="Drive" value={cleanupDetail.item.driveName ?? "—"} />
                  <Info label="Recycled files" value={String(cleanupDetail.item.filesSucceeded)} />
                  <Info label="Skipped / Failed" value={`${cleanupDetail.item.filesSkipped} / ${cleanupDetail.item.filesFailed}`} />
                  <Info label="Recycled size" value={formatBytes(cleanupDetail.item.bytesReclaimed)} />
                  <Info label="Observed free-space change" value={cleanupDetail.item.observedFreeSpaceChange == null ? "Unavailable" : `${cleanupDetail.item.observedFreeSpaceChange >= 0 ? "+" : ""}${formatBytes(cleanupDetail.item.observedFreeSpaceChange)}`} />
                </div>
                <p className="text-xs text-cool-grey">
                  Recycled size is the verified size of files moved to the Recycle Bin. Actual freed disk space may differ and may not increase until the Recycle Bin is emptied.
                </p>
                {cleanupDetail.errorSamples.length > 0 && (
                  <div>
                    <p className="mb-2 font-medium text-off-white">Error samples</p>
                    <ul className="list-disc space-y-1 pl-5 text-xs text-cool-grey">
                      {cleanupDetail.errorSamples.map((err, i) => <li key={i} className="break-all">{err}</li>)}
                    </ul>
                  </div>
                )}
                {cleanupDetail.notes && (
                  <div>
                    <p className="mb-1 font-medium text-off-white">Notes</p>
                    <p className="text-cool-grey">{cleanupDetail.notes}</p>
                  </div>
                )}
              </div>
            )}
          </Card>
        </div>
      )}
    </div>
  );
}

function Select({ label, value, onChange, options }: { label: string; value: string; onChange: (v: string) => void; options: string[] }) {
  return (
    <label className="block">
      <span className="mb-1 block text-xs text-cool-grey">{label}</span>
      <select value={value} onChange={(e) => onChange(e.target.value)} className="w-full rounded-xl border border-white/10 bg-midnight px-3 py-2 text-sm text-off-white outline-none focus:border-cyan-electric/50">
        {options.map((o) => <option key={o} value={o}>{o}</option>)}
      </select>
    </label>
  );
}

function Pager({ page, totalPages, total, pageSize, onPage, onPageSize }: { page: number; totalPages: number; total: number; pageSize: number; onPage: (p: number) => void; onPageSize: (n: number) => void }) {
  return (
    <div className="mt-4 flex flex-col gap-3 border-t border-white/10 pt-4 text-sm text-cool-grey sm:flex-row sm:items-center sm:justify-between">
      <div className="flex items-center gap-3">
        <span>{total.toLocaleString()} record(s)</span>
        <label className="flex items-center gap-2">
          <span className="text-xs">Page size</span>
          <select value={pageSize} onChange={(e) => onPageSize(Number(e.target.value))} className="rounded-lg border border-white/10 bg-midnight px-2 py-1 text-xs text-off-white">
            {[10, 20, 50].map((n) => <option key={n} value={n}>{n}</option>)}
          </select>
        </label>
      </div>
      <div className="flex items-center gap-2">
        <Button variant="secondary" size="sm" onClick={() => onPage(Math.max(1, page - 1))} disabled={page <= 1}>Previous</Button>
        <span className="text-xs">Page {totalPages === 0 ? 0 : page} / {totalPages}</span>
        <Button variant="secondary" size="sm" onClick={() => onPage(Math.min(totalPages || 1, page + 1))} disabled={totalPages === 0 || page >= totalPages}>Next</Button>
      </div>
    </div>
  );
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl border border-white/10 bg-white/[0.02] px-3 py-2">
      <p className="text-xs text-cool-grey">{label}</p>
      <p className="mt-1 text-sm text-off-white break-words">{value}</p>
    </div>
  );
}
