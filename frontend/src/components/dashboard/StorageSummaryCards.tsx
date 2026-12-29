import { motion } from "framer-motion";
import { Gauge, HardDrive, HardDriveDownload, Layers } from "lucide-react";
import type { StorageSummary } from "../../types/storage";
import { formatBytes } from "../../utils/format";
import { UsageBar } from "../ui/UsageBar";

type Props = {
  summary: StorageSummary;
};

const items = [
  { key: "total", label: "Total Capacity", icon: Layers, color: "text-cyan-electric", bg: "bg-cyan-electric/15" },
  { key: "used", label: "Used Storage", icon: HardDrive, color: "text-violet-electric", bg: "bg-violet-electric/15" },
  { key: "free", label: "Free Storage", icon: HardDriveDownload, color: "text-emerald-brand", bg: "bg-emerald-brand/15" },
  { key: "usage", label: "Overall Usage", icon: Gauge, color: "text-amber-brand", bg: "bg-amber-brand/15" },
] as const;

export function StorageSummaryCards({ summary }: Props) {
  const values: Record<(typeof items)[number]["key"], string> = {
    total: formatBytes(summary.totalBytes),
    used: formatBytes(summary.usedBytes),
    free: formatBytes(summary.freeBytes),
    usage: `${summary.usagePercent.toFixed(1)}%`,
  };

  const subtexts: Record<(typeof items)[number]["key"], string> = {
    total: `${summary.driveCount} detected ${summary.driveCount === 1 ? "drive" : "drives"}`,
    used: "Across ready drives",
    free: "Available space",
    usage: `${summary.readyDriveCount} ready ${summary.readyDriveCount === 1 ? "drive" : "drives"}`,
  };

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
      {items.map((item, index) => {
        const Icon = item.icon;
        return (
          <motion.div
            key={item.key}
            initial={{ opacity: 0, y: 8 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.25, delay: index * 0.04 }}
            className="rounded-2xl border border-white/10 bg-slate-dark/60 p-5 hover:border-white/20 transition-colors"
          >
            <div className="flex items-center justify-between gap-3">
              <span className="text-xs font-medium uppercase tracking-wider text-cool-grey">
                {item.label}
              </span>
              <span className={`flex h-9 w-9 items-center justify-center rounded-xl ${item.bg} ${item.color}`}>
                <Icon size={18} />
              </span>
            </div>
            <p className="mt-3 text-2xl font-semibold tracking-tight text-off-white">
              {values[item.key]}
            </p>
            {item.key === "usage" ? (
              <UsageBar percent={summary.usagePercent} className="mt-3" />
            ) : null}
            <p className="mt-2 text-xs text-cool-grey">{subtexts[item.key]}</p>
          </motion.div>
        );
      })}
    </div>
  );
}
