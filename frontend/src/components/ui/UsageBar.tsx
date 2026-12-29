type UsageBarProps = {
  percent: number;
  showLabel?: boolean;
  className?: string;
};

function barColor(percent: number): string {
  if (percent >= 85) return "bg-rose-500";
  if (percent >= 70) return "bg-amber-brand";
  return "bg-cyan-electric";
}

export function UsageBar({ percent, showLabel = false, className = "" }: UsageBarProps) {
  const clamped = Number.isFinite(percent) ? Math.min(100, Math.max(0, percent)) : 0;

  return (
    <div className={className}>
      {showLabel && (
        <div className="mb-1.5 flex items-center justify-between text-xs">
          <span className="text-cool-grey">Usage</span>
          <span className="font-medium text-off-white">{clamped.toFixed(1)}%</span>
        </div>
      )}
      <div className="h-2 w-full overflow-hidden rounded-full bg-white/10">
        <div
          className={`h-full rounded-full transition-all duration-500 ${barColor(clamped)}`}
          style={{ width: `${clamped}%` }}
        />
      </div>
    </div>
  );
}
