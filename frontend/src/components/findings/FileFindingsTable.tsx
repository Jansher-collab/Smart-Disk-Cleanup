import { useMemo, useState } from "react";
import { ArrowDown, ArrowUp, Search, SlidersHorizontal } from "lucide-react";
import type { FileFinding } from "../../types/findings";
import { formatBytes, formatTimestamp } from "../../utils/format";
import { Card } from "../ui/Card";
import { EmptyState } from "../ui/StateBlocks";

type SortKey = "size" | "date" | "name";
type Props = {
  entries: FileFinding[];
  title?: string;
  subtitle?: string;
  showCategory?: boolean;
  showLocation?: boolean;
  emptyTitle?: string;
  emptyDescription?: string;
};

const controlClass =
  "rounded-lg border border-white/10 bg-midnight/60 px-3 py-2 text-xs text-off-white outline-none focus:border-cyan-electric/50 transition-colors";

export function FileFindingsTable({
  entries,
  title = "File Results",
  subtitle = "Sort by size, date, or name; filter by file type or category.",
  showCategory = true,
  showLocation = false,
  emptyTitle = "No matching files",
  emptyDescription = "Adjust your filters or run a new scan.",
}: Props) {
  const [search, setSearch] = useState("");
  const [extension, setExtension] = useState("All");
  const [category, setCategory] = useState("All");
  const [sortKey, setSortKey] = useState<SortKey>("size");
  const [sortDir, setSortDir] = useState<"asc" | "desc">("desc");
  const [visibleLimit, setVisibleLimit] = useState(100);

  const extensions = useMemo(
    () => ["All", ...Array.from(new Set(entries.map((e) => e.extension))).sort()],
    [entries]
  );
  const categories = useMemo(
    () => ["All", ...Array.from(new Set(entries.map((e) => e.category))).sort()],
    [entries]
  );

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    const list = entries.filter((entry) => {
      if (extension !== "All" && entry.extension !== extension) return false;
      if (category !== "All" && entry.category !== category) return false;
      if (term && !`${entry.name} ${entry.path} ${entry.location ?? ""}`.toLowerCase().includes(term))
        return false;
      return true;
    });

    const direction = sortDir === "asc" ? 1 : -1;
    return list.sort((a, b) => {
      if (sortKey === "size") return (a.sizeBytes - b.sizeBytes) * direction;
      if (sortKey === "date")
        return (new Date(a.modifiedAtUtc).getTime() - new Date(b.modifiedAtUtc).getTime()) * direction;
      return a.name.localeCompare(b.name) * direction;
    });
  }, [entries, search, extension, category, sortKey, sortDir]);

  const toggleSort = (key: SortKey) => {
    if (sortKey === key) {
      setSortDir((dir) => (dir === "desc" ? "asc" : "desc"));
    } else {
      setSortKey(key);
      setSortDir(key === "name" ? "asc" : "desc");
    }
  };

  const SortIcon = sortDir === "desc" ? ArrowDown : ArrowUp;

  return (
    <Card title={title} subtitle={subtitle}>
      {entries.length === 0 ? (
        <EmptyState title={emptyTitle} description={emptyDescription} />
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
                  setVisibleLimit(100);
                }}
                placeholder="Search file name or path..."
                className={`${controlClass} w-full pl-9`}
              />
            </label>

            <div className="flex flex-wrap items-center gap-2">
              <SlidersHorizontal size={14} className="text-cool-grey" />
              <select
                aria-label="Filter by file type"
                value={extension}
                onChange={(e) => {
                  setExtension(e.target.value);
                  setVisibleLimit(100);
                }}
                className={controlClass}
              >
                {extensions.map((ext) => (
                  <option key={ext} value={ext} className="bg-slate-dark">
                    {ext === "All" ? "All types" : ext}
                  </option>
                ))}
              </select>
              {showCategory && (
                <select
                  aria-label="Filter by category"
                  value={category}
                  onChange={(e) => {
                    setCategory(e.target.value);
                    setVisibleLimit(100);
                  }}
                  className={controlClass}
                >
                  {categories.map((cat) => (
                    <option key={cat} value={cat} className="bg-slate-dark">
                      {cat === "All" ? "All categories" : cat}
                    </option>
                  ))}
                </select>
              )}
              <span className="text-xs text-cool-grey">
                {filtered.length.toLocaleString()} of {entries.length.toLocaleString()}
              </span>
            </div>
          </div>

          {filtered.length === 0 ? (
            <EmptyState title="No files match your filters" description="Try clearing the search or changing the type filter." />
          ) : (
            <div className="overflow-x-auto rounded-xl border border-white/10">
              <table className="w-full min-w-[640px] text-left text-xs">
                <thead className="bg-midnight/60 text-cool-grey uppercase tracking-wider">
                  <tr>
                    <th className="px-4 py-3 font-medium">
                      <button
                        type="button"
                        onClick={() => toggleSort("name")}
                        className="inline-flex items-center gap-1 hover:text-off-white transition-colors cursor-pointer"
                      >
                        File {sortKey === "name" && <SortIcon size={12} />}
                      </button>
                    </th>
                    <th className="px-4 py-3 font-medium">Type</th>
                    {showCategory && <th className="px-4 py-3 font-medium">Category</th>}
                    {showLocation && <th className="px-4 py-3 font-medium">Location</th>}
                    <th className="px-4 py-3 font-medium text-right">
                      <button
                        type="button"
                        onClick={() => toggleSort("size")}
                        className="inline-flex items-center gap-1 hover:text-off-white transition-colors cursor-pointer"
                      >
                        Size {sortKey === "size" && <SortIcon size={12} />}
                      </button>
                    </th>
                    <th className="px-4 py-3 font-medium text-right">
                      <button
                        type="button"
                        onClick={() => toggleSort("date")}
                        className="inline-flex items-center gap-1 hover:text-off-white transition-colors cursor-pointer"
                      >
                        Modified {sortKey === "date" && <SortIcon size={12} />}
                      </button>
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-white/5">
                  {filtered.slice(0, visibleLimit).map((entry, index) => (
                    <tr
                      key={`${entry.path}-${index}`}
                      className="hover:bg-white/[0.04] transition-colors"
                    >
                      <td className="px-4 py-3 max-w-md">
                        <p className="truncate font-medium text-off-white" title={entry.name}>
                          {entry.name}
                        </p>
                        <p className="mt-0.5 truncate text-cool-grey" title={entry.path}>
                          {entry.path}
                        </p>
                      </td>
                      <td className="px-4 py-3">
                        <span className="rounded-md bg-white/5 px-2 py-1 font-mono text-[11px] text-cyan-electric">
                          {entry.extension}
                        </span>
                      </td>
                      {showCategory && <td className="px-4 py-3 text-cool-grey">{entry.category}</td>}
                      {showLocation && <td className="px-4 py-3 text-cool-grey">{entry.location ?? "—"}</td>}
                      <td className="px-4 py-3 text-right font-medium text-off-white whitespace-nowrap">
                        {formatBytes(entry.sizeBytes)}
                      </td>
                      <td className="px-4 py-3 text-right text-cool-grey whitespace-nowrap">
                        {formatTimestamp(entry.modifiedAtUtc)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {filtered.length > visibleLimit && (
            <button
              type="button"
              onClick={() => setVisibleLimit((n) => n + 100)}
              className="w-full rounded-lg border border-white/10 py-2 text-xs text-cyan-electric hover:bg-white/5 transition-colors cursor-pointer"
            >
              Show 100 more ({filtered.length - visibleLimit} remaining)
            </button>
          )}
        </div>
      )}
    </Card>
  );
}
