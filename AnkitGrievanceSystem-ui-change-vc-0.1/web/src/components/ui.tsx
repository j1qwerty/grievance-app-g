import { AlertCircle, CheckCircle2, ChevronDown, HelpCircle, Loader2, Search, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import type { ButtonHTMLAttributes, InputHTMLAttributes, ReactNode, SelectHTMLAttributes, TextareaHTMLAttributes } from 'react';
import { helpRegistry } from '../help/registry';
export function Button({
  variant = 'primary',
  className = '',
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: 'primary' | 'secondary' | 'danger' | 'ghost';
}) {
  const styles = {
    primary: 'bg-primary text-primary-foreground hover:bg-primary-hover',
    secondary: 'bg-secondary text-secondary-foreground hover:brightness-95',
    danger: 'bg-danger text-primary-foreground hover:brightness-90',
    ghost: 'bg-transparent text-text hover:bg-surface-muted',
  };
  return (
    <button
      {...props}
      className={`inline-flex min-h-10 items-center justify-center gap-2 rounded-[var(--radius)] px-4 py-2 text-sm font-semibold transition disabled:cursor-not-allowed disabled:opacity-50 ${styles[variant]} ${className}`}
    />
  );
}
export function Card({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <section className={`rounded-[var(--radius)] border border-border bg-surface p-5 surface-shadow ${className}`}>{children}</section>;
}
export function GlassPanel({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <div className={`relative overflow-hidden rounded-[2rem] border border-border-strong bg-surface-elevated p-8 backdrop-blur-2xl lg:p-12 ${className}`}>{children}</div>;
}
export function GlassCard({ children, className = '', hover = false }: { children: ReactNode; className?: string; hover?: boolean }) {
  return <div className={`rounded-[1.25rem] border border-border bg-surface-elevated ${hover ? 'transition duration-200 hover:-translate-y-[3px]' : ''} ${className}`}>{children}</div>;
}
export function PageHeader({ title, description, helpKey, actions }: { title: string; description?: string | undefined; helpKey?: string | undefined; actions?: ReactNode }) {
  const [expanded, setExpanded] = useState(false);
  const collapseAt = 200;
  const isLong = Boolean(description && description.length > collapseAt);
  const displayText = isLong && !expanded ? `${description!.substring(0, collapseAt)}\u2026` : description;
  return (
    <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
      <div>
        <div className="flex items-center gap-2">
          <h1 className="text-2xl font-bold tracking-tight text-text sm:text-3xl">{title}</h1>
          {helpKey && <HelpButton helpKey={helpKey} />}
        </div>
        {description && (
          <div>
            <p className="mt-2 max-w-3xl text-sm leading-6 text-text-muted whitespace-pre-line">{displayText}</p>
            {isLong && (
              <button onClick={() => setExpanded((v) => !v)} className="mt-1 text-xs font-semibold text-primary hover:underline">
                {expanded ? 'Read less' : 'Read more'}
              </button>
            )}
          </div>
        )}
      </div>
      {actions && <div className="flex flex-wrap gap-2">{actions}</div>}
    </div>
  );
}
export function HelpButton({ helpKey }: { helpKey: string }) {
  const ref = useRef<HTMLDivElement>(null);
  const [open, setOpen] = useState(false);
  const content = helpRegistry[helpKey];
  useEffect(() => {
    if (!open) return;
    const handler = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, [open]);
  if (!content) return null;
  return (
    <div ref={ref} className="relative">
      <button className="flex cursor-pointer rounded-full p-1 text-text-muted hover:bg-surface-muted hover:text-primary" onClick={() => setOpen((v) => !v)} aria-label={`Help: ${content.title}`}>
        <HelpCircle size={18} />
      </button>
      {open && (
        <div className="absolute left-0 top-8 z-50 w-72 rounded-[var(--radius)] border border-border bg-surface-elevated p-4 text-sm elevated-shadow">
          <strong className="block text-text">{content.title}</strong>
          <p className="mt-2 leading-5 text-text-muted">{content.body}</p>
        </div>
      )}
    </div>
  );
}
export function Label({ children, required, helpKey }: { children: ReactNode; required?: boolean | undefined; helpKey?: string | undefined }) {
  return (
    <span className="mb-1.5 flex items-center gap-1 text-sm font-medium text-text">
      {children}
      {required && (
        <span className="text-danger" aria-hidden="true">
          *
        </span>
      )}
      {helpKey && <HelpButton helpKey={helpKey} />}
    </span>
  );
}
const fieldClass =
  'w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2.5 text-sm text-text placeholder:text-text-muted focus:border-focus-ring focus:outline-none focus:ring-2 focus:ring-focus-ring/20 disabled:bg-surface-muted disabled:text-text-muted';
export function Input({
  label,
  error,
  required,
  helpKey,
  ...props
}: InputHTMLAttributes<HTMLInputElement> & {
  label?: string;
  error?: string | undefined;
  helpKey?: string | undefined;
}) {
  return (
    <label className="block">
      {label && (
        <Label required={required} helpKey={helpKey}>
          {label}
        </Label>
      )}
      <input {...props} aria-invalid={Boolean(error)} className={`${fieldClass} ${error ? 'border-danger' : ''}`} />
      {error && (
        <span className="mt-1 flex items-center gap-1 text-xs text-danger">
          <AlertCircle size={13} />
          {error}
        </span>
      )}
    </label>
  );
}
export function Select({
  label,
  error,
  required,
  helpKey,
  children,
  ...props
}: SelectHTMLAttributes<HTMLSelectElement> & {
  label?: string;
  error?: string | undefined;
  helpKey?: string | undefined;
  children: ReactNode;
}) {
  return (
    <label className="block">
      {label && (
        <Label required={required} helpKey={helpKey}>
          {label}
        </Label>
      )}
      <div className="relative">
        <select {...props} aria-invalid={Boolean(error)} className={`${fieldClass} appearance-none pr-9 ${error ? 'border-danger' : ''}`}>
          {children}
        </select>
        <ChevronDown className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-text-muted" size={16} />
      </div>
      {error && (
        <span className="mt-1 flex items-center gap-1 text-xs text-danger">
          <AlertCircle size={13} />
          {error}
        </span>
      )}
    </label>
  );
}
export function Textarea({
  label,
  error,
  required,
  helpKey,
  ...props
}: TextareaHTMLAttributes<HTMLTextAreaElement> & {
  label?: string;
  error?: string | undefined;
  helpKey?: string | undefined;
}) {
  return (
    <label className="block">
      {label && (
        <Label required={required} helpKey={helpKey}>
          {label}
        </Label>
      )}
      <textarea {...props} aria-invalid={Boolean(error)} className={`${fieldClass} min-h-28 resize-y ${error ? 'border-danger' : ''}`} />
      {error && (
        <span className="mt-1 flex items-center gap-1 text-xs text-danger">
          <AlertCircle size={13} />
          {error}
        </span>
      )}
    </label>
  );
}
export function Modal({
  open,
  title,
  description,
  onClose,
  children,
  size = 'md',
}: {
  open: boolean;
  title: string;
  description?: string | undefined;
  onClose: () => void;
  children: ReactNode;
  size?: 'sm' | 'md' | 'lg' | 'xl';
}) {
  if (!open) return null;
  const widths = {
    sm: 'max-w-md',
    md: 'max-w-xl',
    lg: 'max-w-3xl',
    xl: 'max-w-5xl',
  };
  return (
    <div
      className="fixed inset-0 z-[100] flex items-center justify-center bg-text/25 p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="modal-title"
      onMouseDown={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
    >
      <div className={`max-h-[90vh] w-full overflow-y-auto rounded-[var(--radius)] border border-border bg-surface-elevated elevated-shadow ${widths[size]}`}>
        <div className="sticky top-0 z-10 flex items-start justify-between gap-4 border-b border-border bg-surface-elevated p-5">
          <div>
            <h2 id="modal-title" className="text-xl font-bold text-text">
              {title}
            </h2>
            {description && <p className="mt-1 text-sm text-text-muted">{description}</p>}
          </div>
          <button onClick={onClose} className="rounded-full p-2 text-text-muted hover:bg-surface-muted" aria-label="Close dialog">
            <X size={18} />
          </button>
        </div>
        <div className="relative z-0 p-5">{children}</div>
      </div>
    </div>
  );
}
export function StatusBadge({ status }: { status: string }) {
  const normalized = status.toUpperCase();
  let style = 'bg-info-soft text-info';
  if (['RESOLVED', 'CLOSED', 'CLEAN', 'SENT', 'ACTIVE'].includes(normalized)) style = 'bg-success-soft text-success';
  else if (['ESCALATED', 'TRANSFERRED', 'MORE_INFO_REQUIRED', 'UNDER_REVIEW', 'PENDING', 'TRANSFER_REQUESTED'].includes(normalized)) style = 'bg-warning-soft text-warning';
  else if (['REJECTED', 'FAILED', 'INFECTED', 'BLOCKED', 'SLA_BREACHED'].includes(normalized)) style = 'bg-danger-soft text-danger';
  return <span className={`inline-flex items-center rounded-full px-2.5 py-1 text-xs font-semibold ${style}`}>{status.replaceAll('_', ' ')}</span>;
}
export function LoadingScreen({ label = 'Loading application...' }: { label?: string }) {
  return (
    <div className="flex min-h-[50vh] items-center justify-center">
      <div className="flex items-center gap-3 rounded-[var(--radius)] border border-border bg-surface px-5 py-4 text-text-muted surface-shadow">
        <Loader2 className="animate-spin" size={20} />
        {label}
      </div>
    </div>
  );
}
export function EmptyState({ title = 'No records found', description = 'Try adjusting the filters or create a new record.', action }: { title?: string; description?: string; action?: ReactNode }) {
  return (
    <div className="rounded-[var(--radius)] border border-dashed border-border-strong bg-surface-muted p-8 text-center">
      <CheckCircle2 className="mx-auto text-text-muted" />
      <h3 className="mt-3 font-semibold text-text">{title}</h3>
      <p className="mt-1 text-sm text-text-muted">{description}</p>
      {action && <div className="mt-4">{action}</div>}
    </div>
  );
}
export function ErrorState({ error, retry }: { error: unknown; retry?: () => void }) {
  return (
    <Card className="border-danger">
      <div className="flex gap-3">
        <AlertCircle className="shrink-0 text-danger" />
        <div>
          <h3 className="font-semibold text-danger">Unable to load this section</h3>
          <p className="mt-1 text-sm text-text-muted">{error instanceof Error ? error.message : 'An unexpected error occurred.'}</p>
          {retry && (
            <Button variant="secondary" className="mt-3" onClick={retry}>
              Retry
            </Button>
          )}
        </div>
      </div>
    </Card>
  );
}
export function SearchInput({ value, onChange, placeholder = 'Search...' }: { value: string; onChange: (value: string) => void; placeholder?: string }) {
  return (
    <div className="relative">
      <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" size={17} />
      <input className={`${fieldClass} pl-9`} value={value} onChange={(e) => onChange(e.target.value)} placeholder={placeholder} />
    </div>
  );
}
export function MetricCard({
  label,
  value,
  caption,
  icon,
  tone = 'primary',
}: {
  label: string;
  value: ReactNode;
  caption?: string;
  icon?: ReactNode;
  tone?: 'primary' | 'amber' | 'red' | 'violet' | 'green' | 'blue';
}) {
  const toneMap = {
    primary: {
      card: 'bg-primary/10',
      label: 'text-primary',
      icon: 'bg-primary text-primary-foreground',
    },
    amber: {
      card: 'bg-warning-soft',
      label: 'text-warning',
      icon: 'bg-warning text-primary-foreground',
    },
    red: {
      card: 'bg-danger-soft',
      label: 'text-danger',
      icon: 'bg-danger text-primary-foreground',
    },
    violet: {
      card: 'bg-[#6d28d9]/10',
      label: 'text-[#6d28d9]',
      icon: 'bg-[#6d28d9] text-primary-foreground',
    },
    green: {
      card: 'bg-success-soft',
      label: 'text-success',
      icon: 'bg-success text-primary-foreground',
    },
    blue: {
      card: 'bg-info-soft',
      label: 'text-info',
      icon: 'bg-info text-primary-foreground',
    },
  } as const;
  const t = toneMap[tone]!;
  return (
    <section className={`rounded-[var(--radius)] p-4 shadow-sm transition duration-200 hover:-translate-y-[3px] hover:shadow-md ${t.card}`}>
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className={`text-xs font-semibold uppercase tracking-wide ${t.label}`}>{label}</p>
          <p className="mt-2 text-2xl font-bold text-text">{value}</p>
          {caption && <p className="mt-1 text-xs text-text-muted">{caption}</p>}
        </div>
        {icon && <div className={`rounded-[var(--radius)] p-2 ${t.icon}`}>{icon}</div>}
      </div>
    </section>
  );
}
