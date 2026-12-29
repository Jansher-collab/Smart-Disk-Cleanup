import type { PropsWithChildren } from "react";

type CardProps = PropsWithChildren<{
  title?: string;
  subtitle?: string;
  className?: string;
}>;

export function Card({ title, subtitle, className = "", children }: CardProps) {
  return (
    <section className={`rounded-2xl border border-white/10 bg-slate-dark/60 p-5 ${className}`}>
      {(title || subtitle) && (
        <div className="mb-4">
          {title && <h2 className="text-base font-semibold text-off-white">{title}</h2>}
          {subtitle && <p className="text-sm text-cool-grey mt-1">{subtitle}</p>}
        </div>
      )}
      {children}
    </section>
  );
}
