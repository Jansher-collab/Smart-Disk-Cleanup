import type { ReactNode } from "react";
import type { LucideIcon } from "lucide-react";

type PageHeaderProps = {
  title: string;
  description: string;
  icon: LucideIcon;
  actions?: ReactNode;
};

export function PageHeader({ title, description, icon: Icon, actions }: PageHeaderProps) {
  return (
    <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
      <div className="flex items-start gap-4">
        <div className="h-11 w-11 rounded-xl bg-cyan-electric/15 text-cyan-electric flex items-center justify-center shrink-0">
          <Icon size={22} />
        </div>
        <div>
          <h1 className="text-2xl font-semibold text-off-white tracking-tight">{title}</h1>
          <p className="text-sm text-cool-grey mt-1 max-w-2xl">{description}</p>
        </div>
      </div>
      {actions && <div className="flex flex-wrap items-center gap-2 shrink-0">{actions}</div>}
    </div>
  );
}
