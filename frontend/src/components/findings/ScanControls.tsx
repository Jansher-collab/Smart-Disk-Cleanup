import { useStorageStore } from "../../store/storageStore";

const controlClass =
  "rounded-lg border border-white/10 bg-midnight/60 px-3 py-2.5 text-xs text-off-white outline-none focus:border-cyan-electric/50 transition-colors";

export const MB = 1024 * 1024;
export const GB = 1024 * MB;

export function DriveSelect({
  value,
  onChange,
  disabled = false,
}: {
  value: string;
  onChange: (driveName: string) => void;
  disabled?: boolean;
}) {
  const drives = useStorageStore((s) => s.drives);
  const readyDrives = drives.filter((d) => d.isReady);

  return (
    <label className="flex flex-col gap-1.5">
      <span className="text-xs text-cool-grey">Drive</span>
      <select
        aria-label="Select drive"
        value={value}
        disabled={disabled || readyDrives.length === 0}
        onChange={(e) => onChange(e.target.value)}
        className={`${controlClass} min-w-[180px] disabled:opacity-50`}
      >
        {readyDrives.length === 0 && <option value="" className="bg-slate-dark">No ready drives</option>}
        {readyDrives.map((drive) => (
          <option key={drive.name} value={drive.name} className="bg-slate-dark">
            {drive.name} — {drive.label}
          </option>
        ))}
      </select>
    </label>
  );
}

export function SizeSelect({
  label,
  value,
  options,
  onChange,
  disabled = false,
}: {
  label: string;
  value: number;
  options: { label: string; bytes: number }[];
  onChange: (bytes: number) => void;
  disabled?: boolean;
}) {
  return (
    <label className="flex flex-col gap-1.5">
      <span className="text-xs text-cool-grey">{label}</span>
      <select
        aria-label={label}
        value={value}
        disabled={disabled}
        onChange={(e) => onChange(Number(e.target.value))}
        className={`${controlClass} min-w-[150px] disabled:opacity-50`}
      >
        {options.map((opt) => (
          <option key={opt.bytes} value={opt.bytes} className="bg-slate-dark">
            {opt.label}
          </option>
        ))}
      </select>
    </label>
  );
}
