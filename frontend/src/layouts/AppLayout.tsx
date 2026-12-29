import { useEffect, type PropsWithChildren } from "react";
import { NavLink } from "react-router-dom";
import {
  LayoutDashboard,
  HardDrive,
  FileSearch,
  Trash2,
  Copy,
  Sparkles,
  BarChart3,
  LineChart,
  History,
  Settings,
  Menu,
  HardDrive as DiskIcon,
} from "lucide-react";
import { ROUTES } from "../constants/app";
import { useAppStore } from "../store/appStore";
import { useStorageStore } from "../store/storageStore";
import { useSettingsStore } from "../store/settingsStore";
import type { NavItem } from "../types/navigation";

const navItems: NavItem[] = [
  { label: "Dashboard", path: ROUTES.dashboard, icon: LayoutDashboard },
  { label: "Drive Analyzer", path: ROUTES.analyzer, icon: HardDrive },
  { label: "Large Files", path: ROUTES.largeFiles, icon: FileSearch },
  { label: "Temp Files", path: ROUTES.tempFiles, icon: Trash2 },
  { label: "Duplicates", path: ROUTES.duplicates, icon: Copy },
  { label: "Cleanup", path: ROUTES.cleanup, icon: Sparkles },
  { label: "Reports", path: ROUTES.reports, icon: BarChart3 },
  { label: "Analytics", path: ROUTES.analytics, icon: LineChart },
  { label: "History", path: ROUTES.history, icon: History },
  { label: "Settings", path: ROUTES.settings, icon: Settings },
];

export function AppLayout({ children }: PropsWithChildren) {
  const { sidebarCollapsed, toggleSidebar } = useAppStore();
  const readyDriveCount = useStorageStore((s) => s.summary?.readyDriveCount ?? null);
  const settings = useSettingsStore((s) => s.settings);
  const loadSettings = useSettingsStore((s) => s.loadSettings);
  const loaded = useSettingsStore((s) => s.loaded);

  useEffect(() => {
    if (!loaded) void loadSettings();
  }, [loadSettings, loaded]);

  useEffect(() => {
    const root = document.documentElement;
    const reduced = settings?.reducedMotion ?? false;
    const animations = settings?.enableAnimations ?? true;
    root.dataset.reducedMotion = reduced ? "true" : "false";
    root.dataset.animations = animations ? "true" : "false";
  }, [settings?.reducedMotion, settings?.enableAnimations]);

  return (
    <div className="min-h-screen bg-midnight text-off-white flex">
      <aside
        className={`border-r border-white/10 bg-slate-dark/60 backdrop-blur-sm transition-all duration-200 ${
          sidebarCollapsed ? "w-20" : "w-72"
        }`}
      >
        <div className="h-16 px-4 flex items-center justify-between border-b border-white/10">
          <div className="flex items-center gap-3 overflow-hidden">
            <div className="h-9 w-9 rounded-xl bg-cyan-electric/15 text-cyan-electric flex items-center justify-center shrink-0">
              <DiskIcon size={20} />
            </div>
            {!sidebarCollapsed && (
              <div className="min-w-0">
                <p className="text-sm font-semibold tracking-wide truncate">Smart Disk Cleanup</p>
                <p className="text-[11px] text-cool-grey truncate">Storage Analyzer</p>
              </div>
            )}
          </div>
          <button
            type="button"
            onClick={toggleSidebar}
            className="p-2 rounded-lg text-cool-grey hover:text-off-white hover:bg-white/5 transition-colors"
            aria-label="Toggle sidebar"
            title="Toggle sidebar"
          >
            <Menu size={18} />
          </button>
        </div>

        <nav className="p-3 space-y-1">
          {navItems.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.path}
                to={item.path}
                end={item.path === ROUTES.dashboard}
                className={({ isActive }) =>
                  `group flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm transition-all duration-150 ${
                    isActive
                      ? "bg-cyan-electric/15 text-cyan-electric shadow-[inset_0_0_0_1px_rgba(6,182,212,0.25)]"
                      : "text-cool-grey hover:text-off-white hover:bg-white/5"
                  }`
                }
                title={item.label}
              >
                <Icon size={18} className="shrink-0" />
                {!sidebarCollapsed && <span className="truncate">{item.label}</span>}
              </NavLink>
            );
          })}
        </nav>
      </aside>

      <div className="flex-1 min-w-0 flex flex-col">
        <header className="h-16 border-b border-white/10 bg-midnight/80 backdrop-blur-sm px-6 flex items-center justify-between sticky top-0 z-10">
          <div>
            <p className="text-sm text-cool-grey">Local-first disk management</p>
          </div>
          <div className="flex items-center gap-2 text-xs text-cool-grey">
            <span
              className={`inline-flex h-2 w-2 rounded-full ${
                readyDriveCount === null ? "bg-amber-brand" : "bg-emerald-brand"
              }`}
            />
            <span>
              {readyDriveCount === null
                ? "Connecting to local API"
                : `${readyDriveCount} ${readyDriveCount === 1 ? "drive" : "drives"} ready`}
            </span>
          </div>
        </header>

        <main className="flex-1 p-6 overflow-auto">{children}</main>
      </div>
    </div>
  );
}
