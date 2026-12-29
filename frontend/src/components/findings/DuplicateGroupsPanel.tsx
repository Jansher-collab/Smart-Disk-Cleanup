import { useMemo, useState } from "react";
import { ArrowDown, ArrowUp, ChevronDown, ChevronUp, Copy, Hash, Search } from "lucide-react";
import type { DuplicateGroup } from "../../types/findings";
import { formatBytes, formatTimestamp } from "../../utils/format";
import { Card } from "../ui/Card";
import { EmptyState } from "../ui/StateBlocks";

type SortKey = "redundant" | "size" | "count";

const controlClass =
  "rounded-lg border border-white/10 bg-midnight/60 px-3 py-2 text-xs text-off-white outline-none focus:border-cyan-electric/50 transition-colors";

export function DuplicateGroupsPanel({ groups }: { groups: DuplicateGroup[] }) {
  const [search, setSearch] = useState("");
  const [extension, setExtension] = useState("All");
  const [sortKey, setSortKey] = useState<SortKey>("redundant");
  const [sortDir, setSortDir] = useState<"asc" | "desc">("desc");
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const [visibleGroups, setVisibleGroups] = useState(25);

  const extensions = useMemo(
    () => [
      "All",
      ...Array.from(
        new Set(groups.flatMap((g) => g.files.map((f) => f.extension)))
      ).sort(),
    ],
    [groups]
  );

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    const list = groups.filter((group) => {
      if (extension !== "All" && !group.files.some((f) => f.extension === extension)) return false;
      if (
        term &&
        !group.hashSha256.toLowerCase().includes(term) &&
        !group.files.some((f) => `${f.name} ${f.path}`.toLowerCase().includes(term))
      )
        return false;
      return true;
    });

    const direction = sortDir === "asc" ? 1 : -1;
    return list.sort((a, b) => {
      if (sortKey === "size") return (a.sizeBytes - b.sizeBytes) * direction;
      if (sortKey === "count") return (a.files.length - b.files.length) * direction;
      return (a.redundantBytes - b.redundantBytes) * direction;
    });
  }, [groups, search, extension, sortKey, sortDir]);

  const toggleSort = (key: SortKey) => {
    if (sortKey === key) setSortDir((dir) => (dir === "desc" ? "asc" : "desc"));
    else {
      setSortKey(key);
      setSortDir("desc");
    }
  };

  const SortIcon = sortDir === "desc" ? ArrowDown : ArrowUp;

  return (
    <Card
      title="Verified Duplicate Groups"
      subtitle="Confirmed by exact file size and full SHA-256 hash — never by name alone. No files are deleted or modified."
    >
      {groups.length === 0 ? (
        <EmptyState
          icon={<Copy size={20} />}
          title="No duplicates found"
          description="No same-size files with matching SHA-256 hashes were detected in this scan."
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
                  setVisibleGroups(25);
                }}
                placeholder="Search path or SHA-256..."
                className={`${controlClass} w-full pl-9`}
              />
            </label>
            <div className="flex flex-wrap items-center gap-2">
              <select
                aria-label="Filter by extension"
                value={extension}
                onChange={(e) => {
                  setExtension(e.target.value);
                  setVisibleGroups(25);
                }}
                className={controlClass}
              >
                {extensions.map((ext) => (
                  <option key={ext} value={ext} className="bg-slate-dark">
                    {ext === "All" ? "All types" : ext}
                  </option>
                ))}
              </select>
              {(
                [
                  ["redundant", "Redundant space"],
                  ["size", "File size"],
                  ["count", "File count"],
                ] as const
              ).map(([key, label]) => (
                <button
                  key={key}
                  type="button"
                  onClick={() => toggleSort(key)}
                  className={`inline-flex items-center gap-1 rounded-lg border px-3 py-2 text-xs transition-colors cursor-pointer ${
                    sortKey === key
                      ? "border-cyan-electric/40 bg-cyan-electric/10 text-cyan-electric"
                      : "border-white/10 text-cool-grey hover:text-off-white"
                  }`}
                >
                  {label} {sortKey === key && <SortIcon size={12} />}
                </button>
              ))}
              <span className="text-xs text-cool-grey">
                {filtered.length.toLocaleString()} groups
              </span>
            </div>
          </div>

          {filtered.length === 0 ? (
            <EmptyState title="No groups match your filters" description="Try a different search or file type." />
          ) : (
            <ul className="space-y-3">
              {filtered.slice(0, visibleGroups).map((group, index) => {
                const key = `${group.hashSha256}-${group.sizeBytes}-${index}`;
                const isExpanded = Boolean(expanded[key]);
                const shownFiles = isExpanded ? group.files : group.files.slice(0, 3);

                return (
                  <li
                    key={key}
                    className="rounded-xl border border-white/10 bg-midnight/40 p-4 hover:border-white/20 transition-colors"
                  >
                    <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                      <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs">
                        <span className="inline-flex items-center gap-1.5 font-medium text-off-white">
                          <Copy size={14} className="text-cyan-electric" />
                          {group.files.length} files · {formatBytes(group.sizeBytes)} each
                        </span>
                        <span className="text-violet-electric">
                          {formatBytes(group.redundantBytes)} redundant
                        </span>
                        <span className="inline-flex items-center gap-1 font-mono text-[11px] text-cool-grey">
                          <Hash size={11} /> {group.hashSha256.slice(0, 12)}…
                        </span>
                      </div>
                      {group.files.length > 3 && (
                        <button
                          type="button"
                          onClick={() => setExpanded((prev) => ({ ...prev, [key]: !prev[key] }))}
                          className="inline-flex items-center gap-1 text-xs text-cyan-electric hover:text-cyan-300 transition-colors cursor-pointer"
                        >
                          {isExpanded ? "Show fewer" : `Show all ${group.files.length} paths`}
                          {isExpanded ? <ChevronUp size={13} /> : <ChevronDown size={13} />}
                        </button>
                      )}
                    </div>

                    <ul className="mt-3 divide-y divide-white/5 rounded-lg bg-slate-dark/40">
                      {shownFiles.map((file, fileIndex) => (
                        <li
                          key={`${file.path}-${fileIndex}`}
                          className="flex flex-col gap-1 px-3 py-2 text-xs sm:flex-row sm:items-center sm:justify-between"
                        >
                          <span className="min-w-0 truncate text-off-white" title={file.path}>
                            {file.path}
                          </span>
                          <span className="shrink-0 text-cool-grey">
                            {formatBytes(file.sizeBytes)} · {formatTimestamp(file.modifiedAtUtc)}
                          </span>
                        </li>
                      ))}
                    </ul>
                  </li>
                );
              })}
            </ul>
          )}

          {filtered.length > visibleGroups && (
            <button
              type="button"
              onClick={() => setVisibleGroups((n) => n + 25)}
              className="w-full rounded-lg border border-white/10 py-2 text-xs text-cyan-electric hover:bg-white/5 transition-colors cursor-pointer"
            >
              Show 25 more groups ({filtered.length - visibleGroups} remaining)
            </button>
          )}
        </div>
      )}
    </Card>
  );
}
