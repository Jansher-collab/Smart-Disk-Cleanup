import { useEffect, useState } from "react";
import { Save, Settings, ShieldCheck } from "lucide-react";
import { PageHeader } from "../../components/common/PageHeader";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { ErrorState, LoadingState } from "../../components/ui/StateBlocks";
import { useSettingsStore } from "../../store/settingsStore";
import type { AppSettings } from "../../types/phase5";
import { formatBytes } from "../../utils/format";

const SCOPE_OPTIONS: AppSettings["defaultTempScanScope"][] = ["All", "UserTemp", "WindowsTemp"];

function clampNumber(value: number, min: number, max: number): number {
  if (!Number.isFinite(value)) return min;
  return Math.min(max, Math.max(min, value));
}

export function SettingsPage() {
  const { settings, loading, saving, error, loaded, loadSettings, saveSettings, clearError } = useSettingsStore();
  const [localDraft, setLocalDraft] = useState<AppSettings | null>(null);
  const [savedMessage, setSavedMessage] = useState<string | null>(null);
  const draft = localDraft ?? settings;

  useEffect(() => {
    if (!loaded) void loadSettings();
  }, [loaded, loadSettings]);

  const update = <K extends keyof AppSettings>(key: K, value: AppSettings[K]) => {
    setSavedMessage(null);
    setLocalDraft((prev) => {
      const base = prev ?? settings;
      return base ? { ...base, [key]: value } : prev;
    });
  };

  const onSave = async () => {
    if (!draft) return;
    clearError();
    const ok = await saveSettings({
      ...draft,
      largeFileThresholdBytes: clampNumber(draft.largeFileThresholdBytes, 1024, 4 * 1024 * 1024 * 1024),
      duplicateMinSizeBytes: clampNumber(draft.duplicateMinSizeBytes, 1024, 4 * 1024 * 1024 * 1024),
      dashboardRefreshSeconds: draft.dashboardRefreshSeconds === 0 ? 0 : clampNumber(draft.dashboardRefreshSeconds, 15, 300),
      defaultHistoryPageSize: clampNumber(draft.defaultHistoryPageSize, 5, 50),
    });
    if (ok) {
      setLocalDraft(null);
      setSavedMessage("Settings saved to local MongoDB.");
    }
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="Application Settings"
        description="Configure preferences stored locally in MongoDB. Safety guarantees remain enforced by the backend."
        icon={Settings}
        actions={
          <Button variant="primary" icon={<Save size={16} />} onClick={() => void onSave()} loading={saving} disabled={!draft}>
            Save settings
          </Button>
        }
      />

      {error && <ErrorState message={error} />}
      {savedMessage && (
        <div className="rounded-xl border border-emerald-brand/30 bg-emerald-brand/10 px-4 py-3 text-sm text-emerald-brand">
          {savedMessage}
        </div>
      )}

      {loading && !draft ? (
        <Card title="Loading settings">
          <LoadingState label="Loading persisted settings..." />
        </Card>
      ) : !draft ? (
        <Card title="Settings unavailable">
          <p className="text-sm text-cool-grey">Settings could not be loaded.</p>
        </Card>
      ) : (
        <div className="grid grid-cols-1 gap-6 xl:grid-cols-2">
          <Card title="Cleanup safety" subtitle="These protections are enforced and cannot be disabled.">
            <div className="space-y-3 text-sm">
              <LockedRow label="Confirm before cleanup" value={draft.confirmBeforeCleanup} />
              <LockedRow label="Send deleted files to Recycle Bin only" value={draft.sendToRecycleBin} />
              <LockedRow label="Protect system and critical paths" value={draft.protectSystemFiles} />
              <ToggleRow
                label="Require explicit acknowledgement"
                description="Show the typed confirmation step before cleanup."
                checked={draft.requireExplicitAcknowledgement}
                onChange={(v) => update("requireExplicitAcknowledgement", v)}
              />
              <ToggleRow
                label="Show cleanup warnings"
                description="Display safety and data-availability warnings in cleanup flows."
                checked={draft.showCleanupWarnings}
                onChange={(v) => update("showCleanupWarnings", v)}
              />
              <div className="flex items-start gap-2 rounded-xl border border-cyan-electric/20 bg-cyan-electric/5 p-3 text-xs text-cool-grey">
                <ShieldCheck size={16} className="mt-0.5 text-cyan-electric shrink-0" />
                <span>Permanent deletion is not supported. Cleanup only moves eligible files to the Windows Recycle Bin after validation.</span>
              </div>
            </div>
          </Card>

          <Card title="Default scan preferences" subtitle="Used as defaults for scan forms.">
            <div className="space-y-4">
              <NumberField
                label="Large file threshold (MB)"
                value={Math.round(draft.largeFileThresholdBytes / (1024 * 1024))}
                min={1}
                max={4096 * 1024}
                onChange={(mb) => update("largeFileThresholdBytes", Math.round(mb * 1024 * 1024))}
                hint={`Current: ${formatBytes(draft.largeFileThresholdBytes)}`}
              />
              <NumberField
                label="Duplicate minimum size (MB)"
                value={Math.round(draft.duplicateMinSizeBytes / (1024 * 1024))}
                min={1}
                max={4096 * 1024}
                onChange={(mb) => update("duplicateMinSizeBytes", Math.round(mb * 1024 * 1024))}
                hint={`Current: ${formatBytes(draft.duplicateMinSizeBytes)}`}
              />
              <label className="block">
                <span className="mb-1.5 block text-sm text-off-white">Default temp scan scope</span>
                <select
                  value={draft.defaultTempScanScope}
                  onChange={(e) => update("defaultTempScanScope", e.target.value as AppSettings["defaultTempScanScope"])}
                  className="w-full rounded-xl border border-white/10 bg-midnight px-3 py-2.5 text-sm text-off-white outline-none focus:border-cyan-electric/50"
                >
                  {SCOPE_OPTIONS.map((scope) => (
                    <option key={scope} value={scope}>{scope}</option>
                  ))}
                </select>
              </label>
              <label className="block">
                <span className="mb-1.5 block text-sm text-off-white">Default drive (optional)</span>
                <input
                  value={draft.defaultDriveName ?? ""}
                  onChange={(e) => update("defaultDriveName", e.target.value || null)}
                  placeholder="e.g. C:"
                  className="w-full rounded-xl border border-white/10 bg-midnight px-3 py-2.5 text-sm text-off-white outline-none placeholder:text-cool-grey/60 focus:border-cyan-electric/50"
                />
                <p className="mt-1 text-xs text-cool-grey">Leave empty to use automatic drive selection.</p>
              </label>
            </div>
          </Card>

          <Card title="Dashboard preferences" subtitle="Control dashboard behavior.">
            <div className="space-y-4">
              <NumberField
                label="Auto-refresh interval (seconds)"
                value={draft.dashboardRefreshSeconds}
                min={0}
                max={300}
                onChange={(v) => update("dashboardRefreshSeconds", Math.round(v))}
                hint="Use 0 to disable auto-refresh. Otherwise 15-300 seconds."
              />
              <ToggleRow
                label="Show category chart"
                description="Display the category chart on the dashboard."
                checked={draft.showCategoryChart}
                onChange={(v) => update("showCategoryChart", v)}
              />
              <ToggleRow
                label="Show recent scans"
                description="Display recent scan activity on the dashboard."
                checked={draft.showRecentScans}
                onChange={(v) => update("showRecentScans", v)}
              />
            </div>
          </Card>

          <Card title="Reports & history" subtitle="Defaults for reporting and history views.">
            <div className="space-y-4">
              <label className="block">
                <span className="mb-1.5 block text-sm text-off-white">Default report export format</span>
                <select
                  value={draft.defaultReportFormat}
                  onChange={(e) => update("defaultReportFormat", e.target.value as "csv" | "pdf")}
                  className="w-full rounded-xl border border-white/10 bg-midnight px-3 py-2.5 text-sm text-off-white outline-none focus:border-cyan-electric/50"
                >
                  <option value="csv">CSV</option>
                  <option value="pdf">PDF</option>
                </select>
              </label>
              <NumberField
                label="Default history page size"
                value={draft.defaultHistoryPageSize}
                min={5}
                max={50}
                onChange={(v) => update("defaultHistoryPageSize", Math.round(v))}
                hint="Used when history pages load."
              />
              <ToggleRow
                label="Include error samples in exports"
                description="Include cleanup error samples in CSV/PDF reports."
                checked={draft.includeErrorSamplesInReports}
                onChange={(v) => update("includeErrorSamplesInReports", v)}
              />
            </div>
          </Card>

          <Card title="Appearance & motion" subtitle="Accessibility and motion preferences.">
            <div className="space-y-3">
              <ToggleRow
                label="Enable animations"
                description="Allow UI transitions and chart/page animations."
                checked={draft.enableAnimations}
                onChange={(v) => update("enableAnimations", v)}
              />
              <ToggleRow
                label="Reduced motion"
                description="Minimize motion effects even when animations are enabled."
                checked={draft.reducedMotion}
                onChange={(v) => update("reducedMotion", v)}
              />
              <p className="text-xs text-cool-grey">
                Motion preferences are applied to the app shell. Some chart library transitions may still be minimal.
              </p>
            </div>
          </Card>

          <Card title="Metadata note" subtitle="Privacy and storage.">
            <ul className="list-disc space-y-2 pl-5 text-sm text-cool-grey">
              <li>Settings are stored locally in MongoDB as metadata only.</li>
              <li>No secrets, credentials, or file contents are stored.</li>
              <li>Scan/cleanup history records also contain metadata only.</li>
            </ul>
          </Card>
        </div>
      )}
    </div>
  );
}

function ToggleRow({
  label,
  description,
  checked,
  onChange,
}: {
  label: string;
  description: string;
  checked: boolean;
  onChange: (value: boolean) => void;
}) {
  return (
    <label className="flex items-start justify-between gap-4 rounded-xl border border-white/10 bg-white/[0.02] px-4 py-3">
      <div>
        <p className="text-sm text-off-white">{label}</p>
        <p className="mt-0.5 text-xs text-cool-grey">{description}</p>
      </div>
      <input
        type="checkbox"
        checked={checked}
        onChange={(e) => onChange(e.target.checked)}
        className="mt-1 h-4 w-4 accent-cyan-electric"
      />
    </label>
  );
}

function LockedRow({ label, value }: { label: string; value: boolean }) {
  return (
    <div className="flex items-center justify-between gap-4 rounded-xl border border-white/10 bg-white/[0.02] px-4 py-3">
      <div>
        <p className="text-sm text-off-white">{label}</p>
        <p className="mt-0.5 text-xs text-cool-grey">Enforced by backend safety policy.</p>
      </div>
      <span className={`rounded-full px-2.5 py-1 text-xs font-medium ${value ? "bg-emerald-brand/15 text-emerald-brand" : "bg-rose-500/15 text-rose-300"}`}>
        {value ? "Enabled" : "Locked"}
      </span>
    </div>
  );
}

function NumberField({
  label,
  value,
  min,
  max,
  onChange,
  hint,
}: {
  label: string;
  value: number;
  min: number;
  max: number;
  onChange: (value: number) => void;
  hint?: string;
}) {
  return (
    <label className="block">
      <span className="mb-1.5 block text-sm text-off-white">{label}</span>
      <input
        type="number"
        min={min}
        max={max}
        value={value}
        onChange={(e) => onChange(Number(e.target.value))}
        className="w-full rounded-xl border border-white/10 bg-midnight px-3 py-2.5 text-sm text-off-white outline-none focus:border-cyan-electric/50"
      />
      {hint && <p className="mt-1 text-xs text-cool-grey">{hint}</p>}
    </label>
  );
}
