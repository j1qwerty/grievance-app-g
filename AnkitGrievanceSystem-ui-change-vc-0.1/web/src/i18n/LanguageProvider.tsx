import { createContext, useCallback, useContext, useLayoutEffect, useMemo, useState, type ReactNode } from 'react';
import type { Language } from './translations';
import { translateLiteral } from './translator';

const STORAGE_KEY = 'grievance-language';

type LanguageContextValue = {
  language: Language;
  locale: 'en-IN' | 'hi-IN';
  setLanguage: (language: Language) => void;
  toggleLanguage: () => void;
  translate: (value: string) => string;
};

const LanguageContext = createContext<LanguageContextValue | null>(null);

function readInitialLanguage(): Language {
  if (typeof window === 'undefined') return 'en';
  const stored = window.localStorage.getItem(STORAGE_KEY);
  return stored === 'hi' ? 'hi' : 'en';
}

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [language, setLanguageState] = useState<Language>(readInitialLanguage);

  const setLanguage = useCallback((next: Language) => {
    setLanguageState(next);
    window.localStorage.setItem(STORAGE_KEY, next);
  }, []);

  const toggleLanguage = useCallback(() => {
    setLanguageState((current) => {
      const next = current === 'en' ? 'hi' : 'en';
      window.localStorage.setItem(STORAGE_KEY, next);
      return next;
    });
  }, []);

  useLayoutEffect(() => {
    document.documentElement.lang = language === 'hi' ? 'hi' : 'en';
    document.documentElement.dataset.language = language;
    document.title = language === 'hi' ? 'उत्तर प्रदेश शिकायत निवारण पोर्टल' : 'UP Grievance Redressal Portal';
    const description = document.querySelector<HTMLMetaElement>('meta[name="description"]');
    if (description) {
      description.content =
        language === 'hi'
          ? 'उत्तर प्रदेश नागरिक शिकायत पंजीकरण और निवारण पोर्टल'
          : 'Uttar Pradesh citizen grievance registration and redressal portal';
    }
  }, [language]);

  const translate = useCallback((value: string) => translateLiteral(value, language), [language]);

  const value = useMemo<LanguageContextValue>(
    () => ({ language, locale: language === 'hi' ? 'hi-IN' : 'en-IN', setLanguage, toggleLanguage, translate }),
    [language, setLanguage, toggleLanguage, translate],
  );

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>;
}

export function useLanguage() {
  const context = useContext(LanguageContext);
  if (!context) throw new Error('useLanguage must be used inside LanguageProvider');
  return context;
}
