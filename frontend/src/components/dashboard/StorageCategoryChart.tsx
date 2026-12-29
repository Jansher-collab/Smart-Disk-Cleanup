import { Cell, Legend, Pie, PieChart, ResponsiveContainer, Tooltip } from "recharts";
import { PieChart as PieChartIcon } from "lucide-react";
import type { CategoryStat } from "../../types/storage";
import { formatBytes } from "../../utils/format";
import { Card } from "../ui/Card";
import { EmptyState } from "../ui/StateBlocks";

type Props = {
  stats: CategoryStat[];
  title?: string;
  subtitle?: string;
};

const palette = [
  "#06B6D4",
  "#8B5CF6",
  "#10B981",
  "#F59E0B",
  "#F43F5E",
  "#3B82F6",
  "#A3E635",
  "#9CA3AF",
];

export function StorageCategoryChart({
  stats,
  title = "Storage Categories",
  subtitle = "Distribution from the latest completed drive analysis",
}: Props) {
  const data = stats.filter((s) => s.bytes > 0);

  return (
    <Card title={title} subtitle={subtitle}>
      {data.length === 0 ? (
        <EmptyState
          icon={<PieChartIcon size={20} />}
          title="No category data yet"
          description="Run a drive analysis in Drive Analyzer to see real file category breakdowns."
        />
      ) : (
        <div className="space-y-4">
          <div className="h-48 w-full">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie
                  data={data}
                  dataKey="bytes"
                  nameKey="category"
                  cx="50%"
                  cy="50%"
                  innerRadius={44}
                  outerRadius={76}
                  paddingAngle={2}
                  stroke="none"
                >
                  {data.map((entry, index) => (
                    <Cell key={entry.category} fill={palette[index % palette.length]} />
                  ))}
                </Pie>
                <Tooltip
                  contentStyle={{
                    backgroundColor: "#1F2937",
                    border: "1px solid rgba(255,255,255,0.12)",
                    borderRadius: "12px",
                    color: "#F9FAFB",
                    fontSize: "12px",
                  }}
                  formatter={(value, name) => [formatBytes(Number(value)), String(name)]}
                />
                <Legend wrapperStyle={{ fontSize: "11px", color: "#9CA3AF" }} />
              </PieChart>
            </ResponsiveContainer>
          </div>
          <ul className="space-y-2">
            {data.slice(0, 6).map((stat, index) => (
              <li key={stat.category} className="flex items-center justify-between text-xs">
                <span className="flex items-center gap-2 text-cool-grey">
                  <span
                    className="h-2 w-2 rounded-full"
                    style={{ backgroundColor: palette[index % palette.length] }}
                  />
                  {stat.category}
                </span>
                <span className="font-medium text-off-white">
                  {formatBytes(stat.bytes)} <span className="text-cool-grey">({stat.percent.toFixed(1)}%)</span>
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </Card>
  );
}
