import { Languages } from 'lucide-react';
import { useLanguage } from '../i18n/LanguageProvider';

export function LanguageToggle({ onDark = false, compact = false }: { onDark?: boolean; compact?: boolean }) {
  const { language, setLanguage } = useLanguage();
  const darkClasses = onDark ? 'border-white/30 bg-black/20 text-white' : 'border-border bg-surface-muted text-text';
  const activeClasses = onDark ? 'bg-white text-orange-700 shadow-sm' : 'bg-primary text-primary-foreground shadow-sm';

  return (
    <div
      className={`language-toggle relative inline-flex shrink-0 items-center rounded-full border p-1 ${darkClasses}`}
      role="group"
      aria-label="Language selection"
      title="Language selection"
    >
      {!compact ? <Languages size={15} className="mx-1 shrink-0 opacity-80" aria-hidden="true" /> : null}
      <span
        aria-hidden="true"
        className={`absolute bottom-1 top-1 rounded-full transition-transform duration-300 ease-out ${activeClasses} ${compact ? 'w-10' : 'w-14'} ${language === 'hi' ? (compact ? 'translate-x-10' : 'translate-x-14') : 'translate-x-0'}`}
        style={{ left: compact ? '4px' : '27px' }}
      />
      <button
        type="button"
        onClick={() => setLanguage('en')}
        className={`relative z-10 min-h-8 ${compact ? 'w-10' : 'w-14'} rounded-full px-1 text-xs font-bold leading-normal transition-colors ${language === 'en' ? (onDark ? 'text-orange-700' : 'text-primary-foreground') : ''}`}
        aria-pressed={language === 'en'}
        data-i18n-skip="true"
      >
        EN
      </button>
      <button
        type="button"
        onClick={() => setLanguage('hi')}
        className={`relative z-10 min-h-8 ${compact ? 'w-10' : 'w-14'} rounded-full px-1 text-xs font-bold leading-normal transition-colors ${language === 'hi' ? (onDark ? 'text-orange-700' : 'text-primary-foreground') : ''}`}
        aria-pressed={language === 'hi'}
        data-i18n-skip="true"
      >
        हिंदी
      </button>
    </div>
  );
}
