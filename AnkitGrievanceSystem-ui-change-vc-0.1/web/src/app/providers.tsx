import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useState, type ReactNode } from 'react';
import { AuthProvider } from '../auth/AuthProvider';
import { ThemeProvider, useTheme } from '../theme/ThemeProvider';
import { CosmicBackground } from '../components/CosmicBackground';
import { DocumentTranslator } from '../i18n/DocumentTranslator';
import { LanguageProvider } from '../i18n/LanguageProvider';
function ThemeEffects() {
  const { theme } = useTheme();
  return theme === 'cosmic' ? <CosmicBackground /> : null;
}
export function Providers({ children }: { children: ReactNode }) {
  const [client] = useState(
    () =>
      new QueryClient({ defaultOptions: { queries: { staleTime: 30000, retry: (count, error: any) => error?.status >= 500 && count < 2, refetchOnWindowFocus: false }, mutations: { retry: false } } }),
  );
  return (
    <QueryClientProvider client={client}>
      <ThemeProvider>
        <LanguageProvider>
          <ThemeEffects />
          <DocumentTranslator />
          <div className="relative z-10">
            <AuthProvider>{children}</AuthProvider>
          </div>
        </LanguageProvider>
      </ThemeProvider>
    </QueryClientProvider>
  );
}
