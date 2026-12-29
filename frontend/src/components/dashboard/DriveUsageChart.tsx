import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import type { DriveInfo } from "../../types/storage";
import { formatBytes } from "../../utils/format";
import { Card } from "../ui/Card";
import { EmptyState } from "../ui/StateBlocks";

type Props = {
  drives: DriveInfo[];
};

export function DriveUsageChart({ drives }: Props) {
  const data = drives
    .filter((d) => d.isReady)
    .map((d) => ({
      name: d.name,
      label: d.label,
      Used: d.usedBytes,
      Free: d.freeBytes,
      Total: d.totalBytes,
    }));

  return (
    <Card title="Drive Usage" subtitle="Used vs. free capacity across ready drives">
      {data.length === 0 ? (
        <EmptyState
          title="No ready drives to chart"
          description="Connect or unlock a drive to see its capacity breakdown."
        />
      ) : (
        <div className="h-64 w-full">
          <ResponsiveContainer width="100%" height="100%">
            <BarChart data={data} layout="vertical" margin={{ top: 4, right: 16, left: 4, bottom: 4 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="rgba(255,255,255,0.07)" horizontal={false} />
              <XAxis
                type="number"
                tick={{ fill: "#9CA3AF", fontSize: 11 }}
                axisLine={{ stroke: "rgba(255,255,255,0.1)" }}
                tickLine={false}
                tickFormatter={(value: number) => formatBytes(value)}
              />
              <YAxis
                type="category"
                dataKey="name"
                width={52}
                tick={{ fill: "#F9FAFB", fontSize: 12 }}
                axisLine={false}
                tickLine={false}
              />
              <Tooltip
                cursor={{ fill: "rgba(255,255,255,0.04)" }}
                contentStyle={{
                  backgroundColor: "#1F2937",
                  border: "1px solid rgba(255,255,255,0.12)",
                  borderRadius: "12px",
                  color: "#F9FAFB",
                  fontSize: "12px",
                }}
                labelFormatter={(label, payload) => {
                  const entry = payload?.[0]?.payload as (typeof data)[number] | undefined;
                  return entry ? `${label} — ${entry.label}` : String(label);
                }}
                formatter={(value, name) => [formatBytes(Number(value)), String(name)]}
              />
              <Legend wrapperStyle={{ fontSize: "12px", color: "#9CA3AF" }} />
              <Bar dataKey="Used" stackId="capacity" fill="#06B6D4" radius={[0, 0, 0, 0]} maxBarSize={32} />
              <Bar dataKey="Free" stackId="capacity" fill="#8B5CF6" radius={[0, 6, 6, 0]} maxBarSize={32} />
            </BarChart>
          </ResponsiveContainer>
        </div>
      )}
    </Card>
  );
}
