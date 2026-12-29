import type { ReactNode } from "react";
import { AlertTriangle, Inbox, Loader2 } from "lucide-react";
import { Button } from "./Button";

export function EmptyState({
  icon,
  title,
  description,
}: {
  icon?: ReactNode;
  title: string;
  description: string;
}) {
  return (
    <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-white/10 px-6 py-10 text-center">
      <div className="mb-3 flex h-11 w-11 items-center justify-center rounded-xl bg-white/5 text-cool-grey">
        {icon ?? <Inbox size={20} />}
      </div>
      <p className="text-sm font-medium text-off-white">{title}</p>
      <p className="mt-1 max-w-sm text-xs text-cool-grey">{description}</p>
    </div>
  );
}

export function ErrorState({
  message,
  onRetry,
}: {
  message: string;
  onRetry?: () => void;
}) {
  return (
    <div className="flex flex-col gap-3 rounded-xl border border-rose-500/30 bg-rose-500/10 p-4 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex items-start gap-3">
        <AlertTriangle size={18} className="mt-0.5 shrink-0 text-rose-300" />
        <div>
          <p className="text-sm font-medium text-off-white">Unable to load live data</p>
          <p className="mt-0.5 text-xs text-rose-200/80">{message}</p>
        </div>
      </div>
      {onRetry && (
        <Button size="sm" variant="danger" onClick={onRetry} className="shrink-0">
          Retry
        </Button>
      )}
    </div>
  );
}

export function LoadingState({ label = "Loading storage data..." }: { label?: string }) {
  return (
    <div className="flex items-center justify-center gap-3 rounded-xl border border-white/10 bg-slate-dark/40 py-12 text-sm text-cool-grey">
      <Loader2 size={18} className="animate-spin text-cyan-electric" />
      {label}
    </div>
  );
}
