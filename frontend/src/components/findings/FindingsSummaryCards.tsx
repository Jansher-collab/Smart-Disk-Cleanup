import { motion } from "framer-motion";
import { AlertTriangle, Copy, FileSearch, HardDrive, Search } from "lucide-react";
import type { FindingsResult } from "../../types/findings";
import { formatBytes } from "../../utils/format";

type Props = {
  results: FindingsResult;
  scannedFiles: number;
  errorCount: number;
  mode: "files" | "duplicates";
};

export function FindingsSummaryCards({ results, scannedFiles, errorCount, mode }: Props) {
  const isDuplicates = mode === "duplicates";
  const cards = [
    {
      label: isDuplicates ? "Duplicate Groups" : "Matching Files",
      value: results.totalResultCount.toLocaleString(),
      icon: isDuplicates ? Copy : Search,
      color: "text-cyan-electric",
      bg: "bg-cyan-electric/15",
      sub: isDuplicates ? "SHA-256 verified" : results.truncated ? "Showing top 500" : "All matches shown",
    },
    {
      label: isDuplicates ? "Redundant Space" : "Potential Space",
      value: formatBytes(results.totalFlaggedBytes),
      icon: HardDrive,
      color: "text-violet-electric",
      bg: "bg-violet-electric/15",
      sub: "Metadata estimate only",
    },
    {
      label: "Files Scanned",
      value: scannedFiles.toLocaleString(),
      icon: FileSearch,
      color: "text-emerald-brand",
      bg: "bg-emerald-brand/15",
      sub: "Read-only metadata pass",
    },
    {
      label: "Skipped / Errors",
      value: errorCount.toLocaleString(),
      icon: AlertTriangle,
      color: "text-amber-brand",
      bg: "bg-amber-brand/15",
      sub: "Locked or inaccessible",
    },
  ];

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
      {cards.map((card, index) => {
        const Icon = card.icon;
        return (
          <motion.div
            key={card.label}
            initial={{ opacity: 0, y: 8 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.25, delay: index * 0.04 }}
            className="rounded-2xl border border-white/10 bg-slate-dark/60 p-5 hover:border-white/20 transition-colors"
          >
            <div className="flex items-center justify-between gap-3">
              <span className="text-xs font-medium uppercase tracking-wider text-cool-grey">
                {card.label}
              </span>
              <span className={`flex h-9 w-9 items-center justify-center rounded-xl ${card.bg} ${card.color}`}>
                <Icon size={18} />
              </span>
            </div>
            <p className="mt-3 text-2xl font-semibold tracking-tight text-off-white">{card.value}</p>
            <p className="mt-2 text-xs text-cool-grey">{card.sub}</p>
          </motion.div>
        );
      })}
    </div>
  );
}
