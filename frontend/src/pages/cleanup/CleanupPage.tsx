import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { AlertTriangle, Play, RefreshCw, ShieldCheck, Sparkles } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { CleanupCandidateTable } from "../../components/cleanup/CleanupCandidateTable";
import { CleanupConfirmationDialog } from "../../components/cleanup/CleanupConfirmationDialog";
import { CleanupHistoryPanel } from "../../components/cleanup/CleanupHistoryPanel";
import { CleanupProgressPanel } from "../../components/cleanup/CleanupProgressPanel";
import { Button } from "../../components/ui/Button";
import { Card } from "../../components/ui/Card";
import { useCleanupProgress } from "../../hooks/useCleanupProgress";
import { cleanupService } from "../../services/cleanupService";
import { ROUTES } from "../../constants/app";
import { useCleanupStore } from "../../store/cleanupStore";
import { useSettingsStore } from "../../store/settingsStore";
import { useStorageStore } from "../../store/storageStore";
import { formatBytes, formatTimestamp } from "../../utils/format";

const controlClass =
  "rounded-lg border border-white/10 bg-midnight/60 px-3 py-2.5 text-xs text-off-white outline-none focus:border-cyan-electric/50 transition-colors";

export function CleanupPage() {
  useCleanupProgress();

  const recentScans = useStorageStore((s) => s.recentScans);
  const loadOverview = useStorageStore((s) => s.loadOverview);

  const candidates = useCleanupStore((s) => s.candidates);
  const selected = useCleanupStore((s) => s.selected);
  const loadingCandidates = useCleanupStore((s) => s.loadingCandidates);
  const candidatesError = useCleanupStore((s) => s.candidatesError);
  const progress = useCleanupStore((s) => s.progress);
  const history = useCleanupStore((s) => s.history);
  const confirmOpen = useCleanupStore((s) => s.confirmOpen);
  const starting = useCleanupStore((s) => s.starting);
  const cancelling = useCleanupStore((s) => s.cancelling);
  const error = useCleanupStore((s) => s.error);
  const loadCandidates = useCleanupStore((s) => s.loadCandidates);
  const toggleCandidate = useCleanupStore((s) => s.toggleCandidate);
  const selectAllEligible = useCleanupStore((s) => s.selectAllEligible);
  const clearSelection = useCleanupStore((s) => s.clearSelection);
  const openConfirm = useCleanupStore((s) => s.openConfirm);
  const closeConfirm = useCleanupStore((s) => s.closeConfirm);
  const startCleanup = useCleanupStore((s) => s.startCleanup);
  const cancelCleanup = useCleanupStore((s) => s.cancelCleanup);
  const loadHistory = useCleanupStore((s) => s.loadHistory);
  const clearProgress = useCleanupStore((s) => s.clearProgress);
  const dismissError = useCleanupStore((s) => s.dismissError);
  const settings = useSettingsStore((s) => s.settings);

  const [scanId, setScanId] = useState("");
  const tempScans = recentScans.filter((s) => s.scanType === "TempFiles");
  const selectedItems = Object.values(selected);
  const selectedBytes = selectedItems.reduce((sum, item) => sum + item.expectedSizeBytes, 0);
  const active = progress?.status === "Pending" || progress?.status === "Running";

  useEffect(() => {
    let activeEffect = true;
    void loadOverview({ silent: true });
    void loadHistory(10);
    cleanupService.getCandidates().then(
      (found) => {
        if (!activeEffect) return;
        useCleanupStore.setState({
          candidates: found,
          loadingCandidates: false,
          candidatesError: null,
          selected: {},
          scanId: null,
        });
      },
      (cause: unknown) => {
        if (!activeEffect) return;
        useCleanupStore.setState({
          loadingCandidates: false,
          candidatesError:
            cause instanceof Error ? cause.message : "Unable to load cleanup candidates.",
        });
      }
    );
    return () => {
      activeEffect = false;
    };
  }, [loadOverview, loadHistory]);

  const handleScanChange = (value: string) => {
    setScanId(value);
    void loadCandidates(value || undefined);
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Safe Cleanup Manager"
        description="Review eligible temporary files from previous scans, select explicitly, confirm, and move them safely to the Windows Recycle Bin."
        icon={Sparkles}
        actions={
          <>
            <Button
              onClick={() => void loadCandidates(scanId || undefined)}
              loading={loadingCandidates}
              icon={<RefreshCw size={15} />}
            >
              Revalidate Candidates
            </Button>
            <Link
              to={ROUTES.tempFiles}
              className="inline-flex items-center gap-2 rounded-xl border border-white/10 bg-white/5 px-4 py-2.5 text-sm text-off-white hover:bg-white/10 hover:border-white/20 transition-colors"
            >
              Run Temp Scan
            </Link>
          </>
        }
      />

      {(settings?.showCleanupWarnings ?? true) && (
        <div className="flex items-start gap-2.5 rounded-xl border border-amber-brand/30 bg-amber-brand/10 px-4 py-3 text-xs text-amber-brand">
          <AlertTriangle size={15} className="mt-0.5 shrink-0" />
          <span>
            <strong>Recycle Bin only — no permanent deletion.</strong> Every selected file is revalidated
            immediately before cleanup. Protected system paths, reparse points, and files that changed
            since scanning are never removed.
          </span>
        </div>
      )}

      {(error || candidatesError) && (
        <div className="flex flex-col gap-2 rounded-xl border border-rose-500/30 bg-rose-500/10 px-4 py-3 text-xs text-rose-200 sm:flex-row sm:items-center sm:justify-between">
          <span className="flex items-center gap-2">
            <AlertTriangle size={14} /> {error ?? candidatesError}
          </span>
          <button
            type="button"
            onClick={dismissError}
            className="self-start text-rose-200 hover:text-off-white transition-colors cursor-pointer"
          >
            Dismiss
          </button>
        </div>
      )}

      <Card
        title="Candidate Source"
        subtitle="Choose a completed Temporary Files scan. Selecting nothing uses the most recent temp scan findings."
      >
        <div className="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
          <label className="flex flex-col gap-1.5">
            <span className="text-xs text-cool-grey">Temporary Files scan</span>
            <select
              aria-label="Select temporary files scan"
              value={scanId}
              disabled={active || tempScans.length === 0}
              onChange={(e) => handleScanChange(e.target.value)}
              className={`${controlClass} min-w-[280px] disabled:opacity-50`}
            >
              <option value="" className="bg-slate-dark">
                {tempScans.length === 0
                  ? "No temp scans yet — run a temp scan first"
                  : `Latest temp scan (${formatTimestamp(tempScans[0].startedAtUtc)})`}
              </option>
              {tempScans.map((scan) => (
                <option key={scan.scanId} value={scan.scanId} className="bg-slate-dark">
                  {formatTimestamp(scan.startedAtUtc)} · {scan.resultCount.toLocaleString()} findings · {scan.status}
                </option>
              ))}
            </select>
          </label>

          <Button
            variant="primary"
            loading={starting}
            disabled={selectedItems.length === 0 || active}
            onClick={openConfirm}
            icon={<Play size={15} />}
          >
            Review &amp; Confirm Cleanup ({selectedItems.length.toLocaleString()} ·{" "}
            {formatBytes(selectedBytes)})
          </Button>
        </div>
        <p className="mt-3 flex items-center gap-1.5 text-xs text-cool-grey">
          <ShieldCheck size={14} className="text-emerald-brand" />
          Nothing is selected by default. Bulk selection applies only to Eligible files; Protected,
          Inaccessible, and Ineligible files stay unselected.
        </p>
      </Card>

      <CleanupCandidateTable
        candidates={candidates}
        selected={selected}
        loading={loadingCandidates}
        onToggle={toggleCandidate}
        onSelectAllEligible={selectAllEligible}
        onClearSelection={clearSelection}
      />

      {progress && (
        <CleanupProgressPanel
          progress={progress}
          cancelling={cancelling}
          onCancel={() => void cancelCleanup()}
          onClear={clearProgress}
        />
      )}

      <CleanupHistoryPanel history={history} />

      {confirmOpen && (
        <CleanupConfirmationDialog
          items={selectedItems}
          loading={starting}
          onCancel={closeConfirm}
          onConfirm={() => void startCleanup()}
          requireAcknowledgement={settings?.requireExplicitAcknowledgement ?? true}
        />
      )}
    </div>
  );
}
