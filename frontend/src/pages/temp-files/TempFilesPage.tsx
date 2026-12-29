import { useEffect, useState } from "react";
import { AlertTriangle, FolderOpen, Play, RefreshCw, ShieldCheck, Trash2, X } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { FileFindingsTable } from "../../components/findings/FileFindingsTable";
import { FindingScanProgressPanel } from "../../components/findings/FindingScanProgressPanel";
import { FindingWarnings } from "../../components/findings/FindingWarnings";
import { FindingsSummaryCards } from "../../components/findings/FindingsSummaryCards";
import { Button } from "../../components/ui/Button";
import { Card } from "../../components/ui/Card";
import { EmptyState, ErrorState, LoadingState } from "../../components/ui/StateBlocks";
import { useFindingScanProgress } from "../../hooks/useFindingScanProgress";
import { findingScansService } from "../../services/findingScansService";
import { useFindingScanStore } from "../../store/findingScanStore";
import { useSettingsStore } from "../../store/settingsStore";
import type { TempFileScanRequest, TempLocation } from "../../types/findings";
import { formatBytes } from "../../utils/format";

const scopes: { value: TempFileScanRequest["scope"]; label: string; description: string }[] = [
  { value: "All", label: "All Temp Locations", description: "Every allowlisted temp root" },
  { value: "UserTemp", label: "User Temp", description: "Current user and Local AppData temp" },
  { value: "WindowsTemp", label: "Windows Temp", description: "System-wide Windows Temp" },
];

export function TempFilesPage() {
  useFindingScanProgress();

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
  const [scopeOverride, setScopeOverride] = useState<TempFileScanRequest["scope"] | null>(null);
  const [locations, setLocations] = useState<TempLocation[]>([]);
  const [locationsLoading, setLocationsLoading] = useState(true);
  const [locationsError, setLocationsError] = useState<string | null>(null);

  const scope = scopeOverride ?? settings?.defaultTempScanScope ?? "All";

  const loadLocations = async () => {
    try {
      const found = await findingScansService.getTempLocations();
      setLocations(found);
      setLocationsError(null);
    } catch (cause) {
      setLocationsError(
        cause instanceof Error ? cause.message : "Unable to load temporary file locations."
      );
    } finally {
      setLocationsLoading(false);
    }
  };

  useEffect(() => {
    let active = true;
    findingScansService.getTempLocations().then(
      (found) => {
        if (!active) return;
        setLocations(found);
        setLocationsError(null);
        setLocationsLoading(false);
      },
      (cause: unknown) => {
        if (!active) return;
        setLocationsError(
          cause instanceof Error ? cause.message : "Unable to load temporary file locations."
        );
        setLocationsLoading(false);
      }
    );
    return () => {
      active = false;
    };
  }, []);

  const active = progress?.status === "Pending" || progress?.status === "Running";

  const handleStart = () => {
    void startScan("temp-files", () => findingScansService.startTempFileScan({ scope }));
  };

  const categoryStats = results?.categoryStats ?? [];

  return (
    <div className="space-y-6">
      <PageHeader
        title="Temporary Files Scanner"
        description="Identify temporary files inside allowlisted user and Windows temp directories. Every finding is read-only metadata — this tool never deletes files."
        icon={Trash2}
        actions={
          <Button onClick={() => void loadLocations()} icon={<RefreshCw size={15} />}>
            Refresh Locations
          </Button>
        }
      />

      <div className="flex items-start gap-2.5 rounded-xl border border-amber-brand/30 bg-amber-brand/10 px-4 py-3 text-xs text-amber-brand">
        <AlertTriangle size={15} className="mt-0.5 shrink-0" />
        <span>
          <strong>Scan only — no deletion.</strong> Temporary files may still be in use by running
          applications. Review results carefully before taking any action outside this application.
        </span>
      </div>

      {error && (
        <div className="flex items-center justify-between gap-3 rounded-xl border border-rose-500/30 bg-rose-500/10 px-4 py-3 text-xs text-rose-200">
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

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
        <Card
          title="Scan Scope"
          subtitle="Only validated allowlisted temp roots are traversed; protected locations and reparse points are excluded."
          className="lg:col-span-1"
        >
          <div className="space-y-3">
            {scopes.map((option) => (
              <label
                key={option.value}
                className={`flex cursor-pointer items-start gap-3 rounded-xl border p-3 transition-colors ${
                  scope === option.value
                    ? "border-cyan-electric/40 bg-cyan-electric/10"
                    : "border-white/10 bg-midnight/40 hover:border-white/20"
                }`}
              >
                <input
                  type="radio"
                  name="temp-scope"
                  value={option.value}
                  checked={scope === option.value}
                  disabled={active || starting}
                  onChange={() => setScopeOverride(option.value)}
                  className="mt-0.5 accent-cyan-electric"
                />
                <span>
                  <span className="block text-xs font-medium text-off-white">{option.label}</span>
                  <span className="mt-0.5 block text-[11px] text-cool-grey">
                    {option.description}
                  </span>
                </span>
              </label>
            ))}
          </div>

          <Button
            variant="primary"
            loading={starting}
            disabled={active}
            onClick={handleStart}
            icon={<Play size={15} />}
            className="mt-4 w-full"
          >
            Scan Temporary Files
          </Button>
          <p className="mt-3 flex items-center gap-1.5 text-[11px] text-cool-grey">
            <ShieldCheck size={13} className="text-emerald-brand" />
            Capped at 500 entries · live progress · cancellable
          </p>
        </Card>

        <Card
          title="Temp Locations"
          subtitle="Discovered from the local Windows environment."
          className="lg:col-span-2"
        >
          {locationsLoading ? (
            <LoadingState label="Detecting temp directories..." />
          ) : locationsError ? (
            <ErrorState message={locationsError} onRetry={() => void loadLocations()} />
          ) : locations.length === 0 ? (
            <EmptyState
              icon={<FolderOpen size={20} />}
              title="No temp locations found"
              description="The current Windows environment did not expose any allowlisted temp roots."
            />
          ) : (
            <ul className="divide-y divide-white/5 rounded-xl border border-white/10 bg-midnight/40">
              {locations.map((location) => (
                <li
                  key={`${location.name}-${location.path}`}
                  className="flex flex-col gap-1 px-4 py-3 text-xs sm:flex-row sm:items-center sm:justify-between"
                >
                  <div className="flex items-center gap-2 min-w-0">
                    <FolderOpen size={14} className="shrink-0 text-cyan-electric" />
                    <span className="font-medium text-off-white">{location.name}</span>
                    <span
                      className={`rounded-md px-2 py-0.5 text-[10px] ${
                        location.isAvailable
                          ? "bg-emerald-brand/15 text-emerald-brand"
                          : "bg-white/5 text-cool-grey"
                      }`}
                    >
                      {location.isAvailable ? "Available" : "Unavailable"}
                    </span>
                  </div>
                  <span className="truncate font-mono text-[11px] text-cool-grey" title={location.path}>
                    {location.path}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </Card>
      </div>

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
            mode="files"
          />
          {results.summary && <p className="text-xs text-cool-grey">{results.summary}</p>}

          {categoryStats.length > 0 && (
            <Card
              title="Category Overview"
              subtitle="Temporary candidates grouped by classified file category."
            >
              <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3 gap-3">
                {categoryStats.map((stat) => (
                  <div
                    key={stat.category}
                    className="rounded-xl border border-white/10 bg-midnight/40 p-3"
                  >
                    <div className="flex items-center justify-between gap-2 text-xs">
                      <span className="font-medium text-off-white">{stat.category}</span>
                      <span className="text-cyan-electric">{formatBytes(stat.bytes)}</span>
                    </div>
                    <div className="mt-2 h-1.5 w-full overflow-hidden rounded-full bg-white/10">
                      <div
                        className="h-full rounded-full bg-cyan-electric"
                        style={{ width: `${Math.max(2, Math.min(100, stat.percent))}%` }}
                      />
                    </div>
                    <p className="mt-1.5 text-[11px] text-cool-grey">
                      {stat.files.toLocaleString()} files · {stat.percent.toFixed(1)}%
                    </p>
                  </div>
                ))}
              </div>
            </Card>
          )}

          <FileFindingsTable
            entries={results.entries}
            title="Temporary File Results"
            subtitle="Paths, sizes, dates, and originating temp location. No files are deleted or modified."
            showCategory
            showLocation
            emptyTitle="No temporary candidates found"
            emptyDescription="No files matching temporary extensions or naming patterns were found in the selected scope."
          />
          <FindingWarnings errors={progress.scanErrors} errorCount={progress.errorCount} />
        </div>
      ) : (
        !progress && (
          <Card title="Results" subtitle="Results appear here after a scan completes">
            <EmptyState
              icon={<ShieldCheck size={20} />}
              title="No scan selected"
              description="Choose a scope above and start a read-only temporary files scan."
            />
          </Card>
        )
      )}
    </div>
  );
}
