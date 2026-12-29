import { useState } from "react";
import { AlertTriangle, CheckCircle2, Recycle, ShieldCheck, X } from "lucide-react";
import type { CleanupRequestItem } from "../../types/cleanup";
import { formatBytes } from "../../utils/format";
import { Button } from "../ui/Button";

type Props = {
  items: CleanupRequestItem[];
  loading: boolean;
  onConfirm: () => void;
  onCancel: () => void;
  requireAcknowledgement?: boolean;
};

export function CleanupConfirmationDialog({ items, loading, onConfirm, onCancel, requireAcknowledgement = true }: Props) {
  const [acknowledged, setAcknowledged] = useState(!requireAcknowledgement);
  const totalBytes = items.reduce((sum, item) => sum + item.expectedSizeBytes, 0);

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4 backdrop-blur-sm"
      role="dialog"
      aria-modal="true"
      aria-labelledby="cleanup-confirm-title"
    >
      <div className="w-full max-w-xl rounded-2xl border border-white/15 bg-slate-dark p-6 shadow-2xl">
        <div className="flex items-start justify-between gap-4">
          <div className="flex items-start gap-3">
            <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-amber-brand/15 text-amber-brand">
              <AlertTriangle size={20} />
            </div>
            <div>
              <h2 id="cleanup-confirm-title" className="text-lg font-semibold text-off-white">
                Confirm Safe Cleanup
              </h2>
              <p className="mt-1 text-xs text-cool-grey">
                Explicit confirmation is required before any file is touched.
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={onCancel}
            aria-label="Close confirmation"
            className="rounded-lg p-1 text-cool-grey hover:bg-white/10 hover:text-off-white transition-colors cursor-pointer"
          >
            <X size={16} />
          </button>
        </div>

        <div className="mt-5 grid grid-cols-2 gap-3 rounded-xl border border-white/10 bg-midnight/50 p-4">
          <div>
            <p className="text-xs text-cool-grey">Selected files</p>
            <p className="mt-1 text-xl font-semibold text-off-white">{items.length.toLocaleString()}</p>
          </div>
          <div>
            <p className="text-xs text-cool-grey">Total selected size</p>
            <p className="mt-1 text-xl font-semibold text-cyan-electric">{formatBytes(totalBytes)}</p>
          </div>
        </div>

        <ul className="mt-4 space-y-2 text-xs text-off-white">
          <li className="flex items-start gap-2">
            <Recycle size={14} className="mt-0.5 shrink-0 text-cyan-electric" />
            Files are sent to the <strong>Windows Recycle Bin</strong> — permanent deletion is never used.
          </li>
          <li className="flex items-start gap-2">
            <ShieldCheck size={14} className="mt-0.5 shrink-0 text-emerald-brand" />
            Paths, protected locations, reparse points, size and modified time are revalidated immediately before each file.
          </li>
          <li className="flex items-start gap-2">
            <AlertTriangle size={14} className="mt-0.5 shrink-0 text-amber-brand" />
            Files that changed since scanning, are locked, missing, or fail Recycle Bin verification are skipped or reported as failures.
          </li>
        </ul>

        <div className="mt-4 max-h-36 overflow-auto rounded-xl border border-white/10 bg-midnight/40 p-3 font-mono text-[11px] text-cool-grey">
          {items.slice(0, 12).map((item) => (
            <p key={item.path} className="truncate py-0.5" title={item.path}>
              {item.path}
            </p>
          ))}
          {items.length > 12 && <p className="mt-1 text-cyan-electric">… and {items.length - 12} more</p>}
        </div>

        {requireAcknowledgement ? (
          <label className="mt-5 flex cursor-pointer items-start gap-2.5 rounded-xl border border-amber-brand/30 bg-amber-brand/10 p-3 text-xs text-off-white">
            <input
              type="checkbox"
              checked={acknowledged}
              onChange={(e) => setAcknowledged(e.target.checked)}
              className="mt-0.5 h-4 w-4 accent-cyan-electric"
            />
            I understand these files will be moved to the Recycle Bin and that Windows permissions still apply.
          </label>
        ) : (
          <div className="mt-5 rounded-xl border border-white/10 bg-white/[0.02] p-3 text-xs text-cool-grey">
            Explicit acknowledgement checkbox is disabled by your settings. Confirmation is still required before cleanup starts.
          </div>
        )}

        <div className="mt-5 flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button variant="ghost" onClick={onCancel} disabled={loading}>
            Cancel
          </Button>
          <Button
            variant="primary"
            loading={loading}
            disabled={!acknowledged || items.length === 0}
            onClick={onConfirm}
            icon={<CheckCircle2 size={15} />}
          >
            Move {items.length.toLocaleString()} File(s) to Recycle Bin
          </Button>
        </div>
      </div>
    </div>
  );
}
