import { Check, Palette } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { THEMES } from '../theme/themes';
import { useTheme } from '../theme/ThemeProvider';

export function ThemeToggle() {
  const { theme, setTheme } = useTheme();
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) return;
    function onClick(e: MouseEvent) {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false);
    }
    function onKey(e: KeyboardEvent) {
      if (e.key === 'Escape') setOpen(false);
    }
    document.addEventListener('mousedown', onClick);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('mousedown', onClick);
      document.removeEventListener('keydown', onKey);
    };
  }, [open]);

  return (
    <div className="relative" ref={ref}>
      <button
        type="button"
        aria-label="Change theme"
        aria-haspopup="menu"
        aria-expanded={open}
        title="Theme"
        onClick={() => setOpen((v) => !v)}
        className="rounded-full p-2 text-text-muted hover:bg-surface-muted hover:text-text"
      >
        <Palette size={20} />
      </button>
      {open && (
        <div role="menu" className="surface-shadow absolute right-0 z-50 mt-2 w-44 overflow-hidden rounded-[var(--radius)] border border-border bg-surface p-1.5">
          <p className="px-2.5 py-1.5 text-xs font-semibold uppercase tracking-wide text-text-muted">Theme</p>
          {THEMES.map((t) => (
            <button
              key={t.id}
              type="button"
              role="menuitemradio"
              aria-checked={theme === t.id}
              onClick={() => {
                setTheme(t.id);
                setOpen(false);
              }}
              className={`flex w-full items-center gap-2.5 rounded-[var(--radius)] px-2.5 py-2 text-sm ${
                theme === t.id ? 'bg-secondary text-secondary-foreground' : 'text-text hover:bg-surface-muted'
              }`}
            >
              <span className="h-4 w-4 shrink-0 rounded-full border border-border-strong" style={{ backgroundColor: t.swatch }} />
              <span className="flex-1 text-left">{t.label}</span>
              {theme === t.id && <Check size={16} className="shrink-0" />}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
