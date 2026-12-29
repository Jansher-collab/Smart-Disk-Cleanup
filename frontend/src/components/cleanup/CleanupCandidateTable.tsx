import { useMemo, useState } from "react";
import {
  CheckSquare,
  Lock,
  Search,
  ShieldAlert,
  Square,
  Unplug,
} from "lucide-react";
import type { CleanupCandidate, CleanupEligibility, CleanupRequestItem } from "../../types/cleanup";
import { formatBytes, formatTimestamp } from "../../utils/format";
import { Card } from "../ui/Card";
import { EmptyState, LoadingState } from "../ui/StateBlocks";

type Props = {
  candidates: CleanupCandidate[];
  selected: Record<string, CleanupRequestItem>;
  loading: boolean;
  onToggle: (candidate: CleanupCandidate) => void;
  onSelectAllEligible: () => void;
  onClearSelection: () => void;
};

const eligibilityStyles: Record<
  CleanupEligibility,
  { label: string; className: string; icon: typeof CheckSquare }
> = {
  Eligible: {
    label: "Eligible",
    className: "bg-emerald-brand/15 text-emerald-brand border-emerald-brand/30",
    icon: CheckSquare,
  },
  Protected: {
    label: "Protected",
    className: "bg-rose-500/15 text-rose-300 border-rose-500/30",
    icon: Lock,
  },
  Inaccessible: {
    label: "Inaccessible",
    className: "bg-amber-brand/15 text-amber-brand border-amber-brand/30",
    icon: Unplug,
  },
  Ineligible: {
    label: "Ineligible",
    className: "bg-white/5 text-cool-grey border-white/10",
    icon: ShieldAlert,
  },
};

const controlClass =
  "rounded-lg border border-white/10 bg-midnight/60 px-3 py-2 text-xs text-off-white outline-none focus:border-cyan-electric/50 transition-colors";

export function CleanupCandidateTable({
  candidates,
  selected,
  loading,
  onToggle,
  onSelectAllEligible,
  onClearSelection,
}: Props) {
  const [statusFilter, setStatusFilter] = useState<"All" | CleanupEligibility>("All");
  const [category, setCategory] = useState("All");
  const [search, setSearch] = useState("");
  const [visibleLimit, setVisibleLimit] = useState(50);

  const eligible = useMemo(
    () => candidates.filter((c) => c.eligibility === "Eligible"),
    [candidates]
  );
  const categories = useMemo(
    () => ["All", ...Array.from(new Set(candidates.map((c) => c.category))).sort()],
    [candidates]
  );
  const selectedItems = Object.values(selected);
  const selectedBytes = selectedItems.reduce((sum, item) => sum + item.expectedSizeBytes, 0);

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    return candidates.filter((candidate) => {
      if (statusFilter !== "All" && candidate.eligibility !== statusFilter) return false;
      if (category !== "All" && candidate.category !== category) return false;
      if (term && !`${candidate.name} ${candidate.path} ${candidate.location ?? ""}`.toLowerCase().includes(term))
        return false;
      return true;
    });
  }, [candidates, statusFilter, category, search]);

  return (
    <Card
      title="Cleanup Candidates"
      subtitle="Every candidate is revalidated live. Only Eligible files can be selected; risky files are never auto-selected."
    >
      <div className="mb-4 flex flex-col gap-3 rounded-xl border border-cyan-electric/25 bg-cyan-electric/[0.06] p-4 lg:flex-row lg:items-center lg:justify-between">
        <div className="flex flex-wrap items-center gap-x-6 gap-y-2 text-xs">
          <span className="text-cool-grey">
            Eligible: <strong className="text-emerald-brand">{eligible.length.toLocaleString()}</strong>
          </span>
          <span className="text-cool-grey">
            Selected: <strong className="text-cyan-electric">{selectedItems.length.toLocaleString()}</strong> files
          </span>
          <span className="text-cool-grey">
            Total selected: <strong className="text-off-white">{formatBytes(selectedBytes)}</strong>
          </span>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={onSelectAllEligible}
            disabled={eligible.length === 0}
            className="inline-flex items-center gap-1.5 rounded-lg border border-emerald-brand/30 bg-emerald-brand/10 px-3 py-1.5 text-xs font-medium text-emerald-brand hover:bg-emerald-brand/20 transition-colors disabled:opacity-40 cursor-pointer"
          >
            <CheckSquare size={13} /> Select All Eligible
          </button>
          <button
            type="button"
            onClick={onClearSelection}
            disabled={selectedItems.length === 0}
            className="inline-flex items-center gap-1.5 rounded-lg border border-white/10 px-3 py-1.5 text-xs text-cool-grey hover:text-off-white transition-colors disabled:opacity-40 cursor-pointer"
          >
            <Square size={13} /> Clear Selection
          </button>
        </div>
      </div>

      {loading ? (
        <LoadingState label="Revalidating cleanup candidates..." />
      ) : candidates.length === 0 ? (
        <EmptyState
          icon={<ShieldAlert size={20} />}
          title="No candidates to review"
          description="Run a Temporary Files scan first to discover eligible cleanup candidates."
        />
      ) : (
        <div className="space-y-4">
          <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
            <label className="relative flex-1 max-w-sm">
              <Search size={14} className="absolute left-3 top-1/2 -translate-y-1/2 text-cool-grey" />
              <input
                type="text"
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value);
                  setVisibleLimit(50);
                }}
                placeholder="Search name or path..."
                className={`${controlClass} w-full pl-9`}
              />
            </label>
            <div className="flex flex-wrap items-center gap-2">
              {(
                ["All", "Eligible", "Protected", "Inaccessible", "Ineligible"] as const
              ).map((status) => (
                <button
                  key={status}
                  type="button"
                  onClick={() => {
                    setStatusFilter(status);
                    setVisibleLimit(50);
                  }}
                  className={`rounded-lg border px-2.5 py-1.5 text-xs transition-colors cursor-pointer ${
                    statusFilter === status
                      ? "border-cyan-electric/40 bg-cyan-electric/10 text-cyan-electric"
                      : "border-white/10 text-cool-grey hover:text-off-white"
                  }`}
                >
                  {status}
                </button>
              ))}
              <select
                aria-label="Filter by category"
                value={category}
                onChange={(e) => {
                  setCategory(e.target.value);
                  setVisibleLimit(50);
                }}
                className={controlClass}
              >
                {categories.map((cat) => (
                  <option key={cat} value={cat} className="bg-slate-dark">
                    {cat === "All" ? "All categories" : cat}
                  </option>
                ))}
              </select>
              <span className="text-xs text-cool-grey">
                {filtered.length.toLocaleString()} shown
              </span>
            </div>
          </div>

          {filtered.length === 0 ? (
            <EmptyState
              title="No files match your filters"
              description="Try clearing the search or switching the status filter."
            />
          ) : (
            <div className="overflow-x-auto rounded-xl border border-white/10">
              <table className="w-full min-w-[780px] text-left text-xs">
                <thead className="bg-midnight/60 uppercase tracking-wider text-cool-grey">
                  <tr>
                    <th className="w-10 px-4 py-3 font-medium">Select</th>
                    <th className="px-4 py-3 font-medium">File</th>
                    <th className="px-4 py-3 font-medium">Status</th>
                    <th className="px-4 py-3 font-medium">Category</th>
                    <th className="px-4 py-3 font-medium text-right">Size</th>
                    <th className="px-4 py-3 font-medium text-right">Modified</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-white/5">
                  {filtered.slice(0, visibleLimit).map((candidate) => {
                    const isSelected = Boolean(selected[candidate.path]);
                    const status = eligibilityStyles[candidate.eligibility];
                    const StatusIcon = status.icon;
                    return (
                      <tr
                        key={candidate.path}
                        className={`transition-colors ${
                          isSelected ? "bg-cyan-electric/[0.08]" : "hover:bg-white/[0.04]"
                        }`}
                      >
                        <td className="px-4 py-3">
                          <input
                            type="checkbox"
                            aria-label={`Select ${candidate.name}`}
                            checked={isSelected}
                            disabled={candidate.eligibility !== "Eligible"}
                            onChange={() => onToggle(candidate)}
                            className="h-4 w-4 accent-cyan-electric disabled:opacity-30 cursor-pointer disabled:cursor-not-allowed"
                          />
                        </td>
                        <td className="px-4 py-3 max-w-md">
                          <p className="truncate font-medium text-off-white" title={candidate.name}>
                            {candidate.name}
                          </p>
                          <p className="mt-0.5 truncate text-cool-grey" title={candidate.path}>
                            {candidate.path}
                          </p>
                          {candidate.reason && (
                            <p className="mt-0.5 truncate text-[11px] text-amber-brand/80" title={candidate.reason}>
                              {candidate.reason}
                            </p>
                          )}
                        </td>
                        <td className="px-4 py-3">
                          <span
                            className={`inline-flex items-center gap-1 rounded-full border px-2 py-0.5 text-[11px] font-medium ${status.className}`}
                          >
                            <StatusIcon size={11} /> {status.label}
                          </span>
                          {candidate.location && (
                            <p className="mt-1 text-[11px] text-cool-grey">{candidate.location}</p>
                          )}
                        </td>
                        <td className="px-4 py-3 text-cool-grey">{candidate.category}</td>
                        <td className="px-4 py-3 text-right font-medium text-off-white whitespace-nowrap">
                          {formatBytes(candidate.sizeBytes)}
                        </td>
                        <td className="px-4 py-3 text-right text-cool-grey whitespace-nowrap">
                          {formatTimestamp(candidate.modifiedAtUtc)}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}

          {filtered.length > visibleLimit && (
            <button
              type="button"
              onClick={() => setVisibleLimit((n) => n + 50)}
              className="w-full rounded-lg border border-white/10 py-2 text-xs text-cyan-electric hover:bg-white/5 transition-colors cursor-pointer"
            >
              Show 50 more ({filtered.length - visibleLimit} remaining)
            </button>
          )}
        </div>
      )}
    </Card>
  );
}
