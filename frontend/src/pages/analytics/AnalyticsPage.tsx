import { useEffect, useState } from "react";
import { motion } from "framer-motion";
import { LineChart as LineChartIcon, RefreshCw } from "lucide-react";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { PageHeader } from "../../components/common/PageHeader";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { EmptyState, ErrorState, LoadingState } from "../../components/ui/StateBlocks";
import { reportService } from "../../services/reportService";
import { useSettingsStore } from "../../store/settingsStore";
import type { AnalyticsData } from "../../types/phase5";
import { formatBytes } from "../../utils/format";

const palette = ["#06B6D4", "#8B5CF6", "#10B981", "#F59E0B", "#F43F5E", "#3B82F6", "#A3E635", "#9CA3AF"];

function formatDateLabel(value: string): string {
  const d = new Date(`${value}T00:00:00Z`);
  if (Number.isNaN(d.getTime())) return value;
  return d.toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

export function AnalyticsPage() {
  const [data, setData] = useState<AnalyticsData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const settings = useSettingsStore((s) => s.settings);
  const motionEnabled = (settings?.enableAnimations ?? true) && !(settings?.reducedMotion ?? false);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      setData(await reportService.getAnalytics());
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unable to load analytics.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const next = await reportService.getAnalytics();
        if (!cancelled) setData(next);
      } catch (e) {
        if (!cancelled) setError(e instanceof Error ? e.message : "Unable to load analytics.");
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const kpis = data
    ? [
        { label: "Total scans", value: String(data.historicalSummary.scanCount) },
        { label: "Total cleanups", value: String(data.historicalSummary.cleanupCount) },
        {
          label: "Recycled (verified)",
          value: formatBytes(data.cleanupActivity.reduce((s, d) => s + d.bytesReclaimed, 0)),
        },
        {
          label: "Ready drives",
          value: String(data.driveComparison.filter((d) => d.isReady).length),
        },
      ]
    : [];

  const scanTypeKeys = Array.from(
    new Set(data?.scanActivity.flatMap((d) => Object.keys(d.byType)) ?? [])
  );

  return (
    <div className="space-y-6">
      <PageHeader
        title="Analytics"
        description="Historical storage, scan, and cleanup trends from persisted metadata. No values are estimated."
        icon={LineChartIcon}
        actions={
          <Button variant="secondary" icon={<RefreshCw size={16} />} onClick={() => void load()} loading={loading}>
            Refresh
          </Button>
        }
      />

      {error && <ErrorState message={error} onRetry={() => void load()} />}

      {loading && !data ? (
        <Card title="Loading analytics">
          <LoadingState label="Building analytics from persisted history..." />
        </Card>
      ) : !data ? (
        <Card title="Analytics unavailable">
          <EmptyState title="No analytics data" description="Analytics could not be loaded." />
        </Card>
      ) : !data.hasData ? (
        <Card title="No historical data yet" subtitle="Analytics appear after scans or cleanups are recorded.">
          <EmptyState
            title="Nothing to analyze yet"
            description="Run a drive analysis or cleanup to generate real persisted metadata. This page will never show invented values."
          />
        </Card>
      ) : (
        <motion.div
          initial={motionEnabled ? { opacity: 0, y: 8 } : false}
          animate={motionEnabled ? { opacity: 1, y: 0 } : undefined}
          className="space-y-6"
        >
          <div className="grid grid-cols-2 gap-4 xl:grid-cols-4">
            {kpis.map((kpi) => (
              <Card key={kpi.label}>
                <p className="text-xs text-cool-grey">{kpi.label}</p>
                <p className="mt-2 text-2xl font-semibold text-off-white">{kpi.value}</p>
              </Card>
            ))}
          </div>

          <div className="grid grid-cols-1 gap-6 xl:grid-cols-2">
            <Card title="Storage usage trend" subtitle="From completed drive analysis records with recorded capacity (latest per drive/day).">
              {data.storageUsageTrend.length === 0 ? (
                <EmptyState title="No storage trend data" description="Complete a drive analysis to record capacity snapshots." />
              ) : (
                <div className="h-72">
                  <ResponsiveContainer width="100%" height="100%">
                    <LineChart data={data.storageUsageTrend.map((p) => ({ ...p, label: `${formatDateLabel(p.date)} ${p.drive}` }))}>
                      <CartesianGrid stroke="rgba(255,255,255,0.06)" vertical={false} />
                      <XAxis dataKey="label" tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} interval="preserveStartEnd" />
                      <YAxis tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} tickFormatter={(v: number) => formatBytes(v)} width={72} />
                      <Tooltip
                        contentStyle={{ background: "#1F2937", border: "1px solid rgba(255,255,255,0.1)", borderRadius: 12, color: "#F9FAFB" }}
                        formatter={(value) => formatBytes(Number(value ?? 0))}
                      />
                      <Legend />
                      <Line type="monotone" dataKey="usedBytes" name="Used" stroke="#06B6D4" strokeWidth={2} dot={false} />
                      <Line type="monotone" dataKey="freeBytes" name="Free" stroke="#10B981" strokeWidth={2} dot={false} />
                    </LineChart>
                  </ResponsiveContainer>
                </div>
              )}
            </Card>

            <Card title="Scan activity" subtitle="Scan records by day (persisted history).">
              {data.scanActivity.length === 0 ? (
                <EmptyState title="No scan activity" description="Run a scan to see activity over time." />
              ) : (
                <div className="h-72">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.scanActivity.map((d) => ({ ...d, label: formatDateLabel(d.date) }))}>
                      <CartesianGrid stroke="rgba(255,255,255,0.06)" vertical={false} />
                      <XAxis dataKey="label" tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} />
                      <YAxis tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} allowDecimals={false} />
                      <Tooltip contentStyle={{ background: "#1F2937", border: "1px solid rgba(255,255,255,0.1)", borderRadius: 12, color: "#F9FAFB" }} />
                      <Legend />
                      {scanTypeKeys.length > 0 ? (
                        scanTypeKeys.map((key, i) => (
                          <Bar key={key} dataKey={(row: { byType: Record<string, number> }) => row.byType[key] ?? 0} name={key} stackId="scans" fill={palette[i % palette.length]} />
                        ))
                      ) : (
                        <Bar dataKey="total" name="Scans" fill="#06B6D4" radius={[6, 6, 0, 0]} />
                      )}
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}
            </Card>

            <Card title="Cleanup activity" subtitle="Cleanup outcomes by day. Sizes are recycled file bytes (verified), not freed disk space.">
              {data.cleanupActivity.length === 0 ? (
                <EmptyState title="No cleanup activity" description="Run a safe cleanup to see activity over time." />
              ) : (
                <div className="h-72">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.cleanupActivity.map((d) => ({ ...d, label: formatDateLabel(d.date) }))}>
                      <CartesianGrid stroke="rgba(255,255,255,0.06)" vertical={false} />
                      <XAxis dataKey="label" tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} />
                      <YAxis tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} allowDecimals={false} />
                      <Tooltip contentStyle={{ background: "#1F2937", border: "1px solid rgba(255,255,255,0.1)", borderRadius: 12, color: "#F9FAFB" }} />
                      <Legend />
                      <Bar dataKey="filesSucceeded" name="Recycled" stackId="files" fill="#10B981" />
                      <Bar dataKey="filesSkipped" name="Skipped" stackId="files" fill="#F59E0B" />
                      <Bar dataKey="filesFailed" name="Failed" stackId="files" fill="#F43F5E" />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}
            </Card>

            <Card title="Recycled size trend" subtitle="Verified file bytes moved to Recycle Bin per day.">
              {data.recycledSizeTrend.length === 0 ? (
                <EmptyState title="No recycled-size trend" description="Cleanup history will appear here after recycle-bin cleanups." />
              ) : (
                <div className="h-72">
                  <ResponsiveContainer width="100%" height="100%">
                    <LineChart data={data.recycledSizeTrend.map((d) => ({ ...d, label: formatDateLabel(d.date) }))}>
                      <CartesianGrid stroke="rgba(255,255,255,0.06)" vertical={false} />
                      <XAxis dataKey="label" tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} />
                      <YAxis tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} tickFormatter={(v: number) => formatBytes(v)} width={72} />
                      <Tooltip
                        contentStyle={{ background: "#1F2937", border: "1px solid rgba(255,255,255,0.1)", borderRadius: 12, color: "#F9FAFB" }}
                        formatter={(value) => formatBytes(Number(value ?? 0))}
                      />
                      <Legend />
                      <Line type="monotone" dataKey="bytesReclaimed" name="Recycled bytes" stroke="#8B5CF6" strokeWidth={2} dot={false} />
                    </LineChart>
                  </ResponsiveContainer>
                </div>
              )}
            </Card>

            <Card title="Category distribution" subtitle="From the latest completed drive analysis (persisted).">
              {data.categoryDistribution.length === 0 ? (
                <EmptyState title="No category distribution" description="Run a drive analysis to store category metadata." />
              ) : (
                <div className="h-72">
                  <ResponsiveContainer width="100%" height="100%">
                    <PieChart>
                      <Pie data={data.categoryDistribution} dataKey="bytes" nameKey="category" innerRadius={58} outerRadius={92} paddingAngle={2}>
                        {data.categoryDistribution.map((entry, i) => (
                          <Cell key={entry.category} fill={palette[i % palette.length]} />
                        ))}
                      </Pie>
                      <Tooltip
                        contentStyle={{ background: "#1F2937", border: "1px solid rgba(255,255,255,0.1)", borderRadius: 12, color: "#F9FAFB" }}
                        formatter={(value) => formatBytes(Number(value ?? 0))}
                      />
                      <Legend />
                    </PieChart>
                  </ResponsiveContainer>
                </div>
              )}
            </Card>

            <Card title="Drive comparison" subtitle="Current live drive capacities (local system snapshot).">
              {data.driveComparison.length === 0 ? (
                <EmptyState title="No drive data" description="No drive information was available." />
              ) : (
                <div className="h-72">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.driveComparison.filter((d) => d.isReady).map((d) => ({ ...d, name: d.name }))}>
                      <CartesianGrid stroke="rgba(255,255,255,0.06)" vertical={false} />
                      <XAxis dataKey="name" tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} />
                      <YAxis tick={{ fill: "#9CA3AF", fontSize: 11 }} tickLine={false} axisLine={false} tickFormatter={(v: number) => formatBytes(v)} width={72} />
                      <Tooltip
                        contentStyle={{ background: "#1F2937", border: "1px solid rgba(255,255,255,0.1)", borderRadius: 12, color: "#F9FAFB" }}
                        formatter={(value) => formatBytes(Number(value ?? 0))}
                      />
                      <Legend />
                      <Bar dataKey="usedBytes" name="Used" fill="#06B6D4" radius={[6, 6, 0, 0]} />
                      <Bar dataKey="freeBytes" name="Free" fill="#10B981" radius={[6, 6, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}
            </Card>
          </div>

          <Card title="Notes" subtitle="Data-handling notes from the report engine.">
            <ul className="list-disc space-y-2 pl-5 text-sm text-cool-grey">
              {data.notes.map((note) => (
                <li key={note}>{note}</li>
              ))}
            </ul>
          </Card>
        </motion.div>
      )}
    </div>
  );
}
