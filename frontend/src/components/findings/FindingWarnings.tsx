import { useState } from "react";
import { AlertTriangle, ChevronDown, ChevronUp } from "lucide-react";
import { Card } from "../ui/Card";

type Props = {
  errors: string[];
  errorCount: number;
};

export function FindingWarnings({ errors, errorCount }: Props) {
  const [open, setOpen] = useState(false);
  if (errorCount === 0 && errors.length === 0) return null;

  return (
    <Card title="Scan Warnings" subtitle="Unreadable, locked, or changed files were skipped safely">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        className="flex items-center gap-2 text-xs font-medium text-amber-brand hover:text-amber-300 transition-colors cursor-pointer"
      >
        <AlertTriangle size={14} />
        {errorCount.toLocaleString()} skipped / errors
        {open ? <ChevronUp size={14} /> : <ChevronDown size={14} />}
      </button>
      {open && errors.length > 0 && (
        <ul className="mt-3 max-h-56 space-y-1 overflow-auto rounded-xl bg-midnight/50 p-3 font-mono text-[11px] text-cool-grey">
          {errors.map((error, index) => (
            <li key={`${error}-${index}`} className="break-all">
              {error}
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}
