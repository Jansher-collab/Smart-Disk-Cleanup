import { AlertCircle, CheckCircle2, Clock, Loader2, XCircle } from "lucide-react";


const styles: Record<string, { label: string; className: string; icon: typeof CheckCircle2 }> = {
  Ready: {
    label: "Ready",
    className: "bg-emerald-brand/15 text-emerald-brand border-emerald-brand/30",
    icon: CheckCircle2,
  },
  Completed: {
    label: "Completed",
    className: "bg-emerald-brand/15 text-emerald-brand border-emerald-brand/30",
    icon: CheckCircle2,
  },
  Running: {
    label: "Running",
    className: "bg-cyan-electric/15 text-cyan-electric border-cyan-electric/30",
    icon: Loader2,
  },
  Pending: {
    label: "Pending",
    className: "bg-violet-electric/15 text-violet-electric border-violet-electric/30",
    icon: Clock,
  },
  PartiallyCompleted: {
    label: "Partially Completed",
    className: "bg-amber-brand/15 text-amber-brand border-amber-brand/30",
    icon: AlertCircle,
  },
  Cancelled: {
    label: "Cancelled",
    className: "bg-amber-brand/15 text-amber-brand border-amber-brand/30",
    icon: AlertCircle,
  },
  Failed: {
    label: "Failed",
    className: "bg-rose-500/15 text-rose-300 border-rose-500/30",
    icon: XCircle,
  },
  Unavailable: {
    label: "Unavailable",
    className: "bg-white/5 text-cool-grey border-white/10",
    icon: AlertCircle,
  },
};

export function StatusBadge({ status }: { status: string }) {
  const config = styles[status] ?? {
    label: status,
    className: "bg-white/5 text-cool-grey border-white/10",
    icon: AlertCircle,
  };
  const Icon = config.icon;

  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-xs font-medium ${config.className}`}
    >
      <Icon size={12} className={status === "Running" ? "animate-spin" : ""} />
      {config.label}
    </span>
  );
}
