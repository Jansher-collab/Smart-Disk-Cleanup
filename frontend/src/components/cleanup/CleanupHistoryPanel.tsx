import { History, Recycle } from "lucide-react";
import type { CleanupProgress } from "../../types/cleanup";
import { formatBytes, formatTimestamp } from "../../utils/format";
import { Card } from "../ui/Card";
import { EmptyState } from "../ui/StateBlocks";
import { StatusBadge } from "../ui/StatusBadge";

export function CleanupHistoryPanel({ history }: { history: CleanupProgress[] }) {
  return (
    <Card
      title="Cleanup History"
      subtitle="Recent Recycle Bin operations recorded as metadata only."
    >
      {history.length === 0 ? (
        <EmptyState
          icon={<History size={20} />}
          title="No cleanup operations yet"
          description="Completed and cancelled cleanups will appear here."
        />
      ) : (
        <ul className="divide-y divide-white/5 rounded-xl border border-white/10 bg-midnight/40">
          {history.map((item) => (
            <li
              key={item.cleanupId}
              className="flex flex-col gap-2 px-4 py-3 text-xs sm:flex-row sm:items-center sm:justify-between"
            >
              <div className="flex flex-wrap items-center gap-2">
                <StatusBadge status={item.status} />
                <span className="font-medium text-off-white">
                  {item.filesSucceeded.toLocaleString()} recycled
                </span>
                <span className="text-cool-grey">
                  {item.filesSkipped.toLocaleString()} skipped · {item.filesFailed.toLocaleString()} failed
                </span>
              </div>
              <div className="flex flex-wrap items-center gap-3 text-cool-grey">
                <span className="inline-flex items-center gap-1 text-cyan-electric">
                  <Recycle size={12} /> {formatBytes(item.bytesReclaimed)}
                </span>
                <span>{formatTimestamp(item.startedAtUtc)}</span>
              </div>
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}
