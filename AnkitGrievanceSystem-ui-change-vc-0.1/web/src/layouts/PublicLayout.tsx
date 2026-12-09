import { Accessibility, HelpCircle, Home, Landmark, LogIn, LogOut, Menu, Search, UserRound, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthProvider';
import { NotificationBell } from '../components/NotificationBell';
import { ThemeToggle } from '../components/ThemeToggle';
import { Button } from '../components/ui';
import { LanguageToggle } from '../components/LanguageToggle';
import { useLanguage } from '../i18n/LanguageProvider';

export function PublicLayout() {
  const { session, logout, loggedIn } = useAuth();
  const { locale } = useLanguage();
  const navigate = useNavigate();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [fontSize, setFontSize] = useState(16);
  const [now, setNow] = useState(() => new Date());

  useEffect(() => {
    const timer = window.setInterval(() => setNow(new Date()), 1000);
    return () => window.clearInterval(timer);
  }, []);

  useEffect(() => {
    document.documentElement.style.fontSize = `${fontSize}px`;
    return () => {
      document.documentElement.style.removeProperty('font-size');
    };
  }, [fontSize]);

  const navItems = [
    { to: '/public', label: 'Home', icon: Home, desktopOnly: false, iconOnlyMobile: false },
    { to: '/public/submit-grievance', label: 'Submit Grievance', icon: Landmark, desktopOnly: false, iconOnlyMobile: false },
    { to: '/public/dashboard', label: 'My Cases', icon: UserRound, desktopOnly: false, iconOnlyMobile: false },
    { to: '/public/track', label: 'Track', icon: Search, desktopOnly: false, iconOnlyMobile: false },
    { to: '/public/help', label: 'Help', icon: HelpCircle, desktopOnly: false, iconOnlyMobile: false },
  ] as const;

  const formattedDate = new Intl.DateTimeFormat(locale, {
    weekday: 'long',
    day: '2-digit',
    month: 'long',
    year: 'numeric',
  }).format(now);

  const formattedTime = new Intl.DateTimeFormat(locale, {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  }).format(now);

  const closeMenu = () => setMobileMenuOpen(false);

  return (
    <div className="flex min-h-screen flex-col bg-background text-text">
      <a
        href="#main-content"
        className="fixed left-3 top-3 z-[100] -translate-y-24 rounded-md bg-white px-4 py-2 text-sm font-semibold text-slate-900 shadow-lg transition-transform focus:translate-y-0"
      >
        Skip to main content
      </a>

      <header className="relative z-[60] shadow-md">
        <div>
          <div className="bg-[#15212c] text-white">
            <div className="mx-auto flex max-w-[1600px] flex-wrap items-center justify-between gap-2 px-4 py-1.5 text-[11px] sm:px-6 sm:text-xs">
              <p className="font-medium">
                {formattedDate} <span className="text-white/55">|</span> {formattedTime}
              </p>

              <div className="flex items-center gap-1 sm:gap-2">
                <Link to="/public/help" className="hidden rounded px-2 py-1 hover:bg-white/10 md:inline-flex">
                  <Accessibility className="text-white" size={16} />
                  Accessibility
                </Link>

                <div className="flex items-center rounded border border-white/20 bg-black/20" aria-label="Text size controls">
                  <button type="button" className="px-2 py-1 hover:bg-white/10" aria-label="Decrease text size" onClick={() => setFontSize((value) => Math.max(14, value - 1))}>
                    A-
                  </button>
                  <button type="button" className="border-x border-white/20 px-2 py-1 hover:bg-white/10" aria-label="Reset text size" onClick={() => setFontSize(16)}>
                    A
                  </button>
                  <button type="button" className="px-2 py-1 hover:bg-white/10" aria-label="Increase text size" onClick={() => setFontSize((value) => Math.min(19, value + 1))}>
                    A+
                  </button>
                </div>

                <ThemeToggle />

                <Link to="/department/login" className="hidden rounded bg-orange-600 px-3 py-1.5 font-semibold text-white hover:bg-orange-500 lg:inline-flex">
                  Officer Login
                </Link>
              </div>
            </div>
          </div>

          <div className="bg-gradient-to-r from-cyan-700 via-teal-600 to-emerald-700 text-white">
            <div className="mx-auto flex max-w-[1600px] items-center justify-between gap-4 px-4 py-4 sm:px-6 lg:py-5">
              <Link to="/public" className="flex min-w-0 items-center gap-3" onClick={closeMenu}>
                <div className="grid h-14 w-14 shrink-0 place-items-center rounded-full border-2 border-white/60 bg-white/15 shadow-inner sm:h-16 sm:w-16">
                  <Landmark size={30} />
                </div>
                <div className="min-w-0">
                  <p className="truncate pt-2 text-lg font-bold leading-tight sm:text-2xl lg:text-3xl">उत्तर प्रदेश अनुसूचित जाति और अनुसूचित जनजाति आयोग लखनऊ उत्तर प्रदेश</p>
                  <p className="mt-1 truncate text-xs font-medium text-white/85 sm:text-sm">Citizen Grievance Portal</p>
                </div>
              </Link>

              <div className="hidden items-center gap-3 text-right lg:flex">
                <Accessibility className="text-white/75" size={24} />
                <div>
                  <p className="text-sm font-semibold">Accessible and citizen-focused</p>
                  <p className="text-xs text-white/75">Transparent · Accountable · Time-bound</p>
                </div>
              </div>
            </div>
          </div>
        </div>
      </header>

      <div className="sticky top-0 z-50 border-t border-orange-400/50 bg-orange-600 text-white shadow-md">
        <div className="mx-auto max-w-[1600px] px-4 sm:px-6">
          <div className="flex min-h-11 items-center justify-between gap-3">
            <nav className="hidden items-stretch lg:flex" aria-label="Primary navigation">
              {navItems.map(({ to, label, icon: Icon }) => (
                <NavLink
                  key={to}
                  to={to}
                  end={to === '/public'}
                  className={({ isActive }) =>
                    `flex items-center gap-2 border-x border-white/10 px-4 py-3 text-sm font-semibold transition-colors ${isActive ? 'bg-orange-800 text-white' : 'hover:bg-orange-700'}`
                  }
                >
                  <Icon size={16} />
                  <span>{label}</span>
                </NavLink>
              ))}
            </nav>

            <div className="flex items-center gap-1 lg:ml-auto">
              <LanguageToggle onDark compact />
              {session?.actorType === 'public' && loggedIn ? (
                <>
                  <Link
                    to="/public/profile"
                    onClick={closeMenu}
                    className="inline-flex items-center gap-1.5 rounded-md px-2.5 py-2 text-sm font-semibold text-white hover:bg-orange-700"
                  >
                    <UserRound size={17} />
                    <span className="hidden sm:inline">Profile</span>
                  </Link>
                  <NotificationBell to="/public/notifications" />
                  <Button
                    variant="ghost"
                    className="px-2 py-2 text-white hover:text-black"
                    onClick={async () => {
                      await logout();
                      navigate('/public');
                      closeMenu();
                    }}
                  >
                    <LogOut size={18} />
                    <span className="hidden sm:inline">Logout</span>
                  </Button>
                </>
              ) : (
                <Button
                  variant="ghost"
                  className="px-2 py-2 text-white hover:bg-orange-700 hover:text-black"
                  onClick={() => {
                    navigate('/public/login');
                    closeMenu();
                  }}
                >
                  <LogIn size={18} />
                  <span>Citizen Login</span>
                </Button>
              )}

              <button
                type="button"
                className="grid h-10 w-10 place-items-center rounded-md hover:bg-orange-700 lg:hidden"
                aria-label={mobileMenuOpen ? 'Close navigation menu' : 'Open navigation menu'}
                aria-expanded={mobileMenuOpen}
                onClick={() => setMobileMenuOpen((value) => !value)}
              >
                {mobileMenuOpen ? <X size={21} /> : <Menu size={21} />}
              </button>
            </div>
          </div>

          {mobileMenuOpen ? (
            <nav className="grid gap-1 border-t border-white/20 py-3 lg:hidden" aria-label="Mobile navigation">
              {navItems.map(({ to, label, icon: Icon }) => (
                <NavLink
                  key={to}
                  to={to}
                  end={to === '/public'}
                  onClick={closeMenu}
                  className={({ isActive }) => `flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-semibold ${isActive ? 'bg-orange-800 text-white' : 'hover:bg-orange-700'}`}
                >
                  <Icon size={18} />
                  <span>{label}</span>
                </NavLink>
              ))}
              <Link to="/department/login" onClick={closeMenu} className="mt-1 flex items-center gap-3 rounded-md border border-white/30 px-3 py-2.5 text-sm font-semibold hover:bg-orange-700">
                <LogIn size={18} />
                Officer Login
              </Link>
            </nav>
          ) : null}
        </div>
      </div>

      <main id="main-content" className="w-full flex-1">
        <div className="mx-auto w-full max-w-[1600px] px-3 py-5 sm:px-6 sm:py-7">
          <Outlet />
        </div>
      </main>

     <footer className="mt-16 bg-footer text-footer-muted">
  <div className="mx-auto grid max-w-screen-2xl gap-8 px-6 py-12 text-sm md:grid-cols-3">
    <div>
      <p className="text-lg font-bold text-footer-foreground">उ0 प्र0 अनुसूचित जाति और अनुसूचित जनजाति आयोग</p>
      <div className="mt-3 space-y-2 leading-6">
        <p>10 वाँ तल इन्दिरा भवन, लखनऊ</p>
        <p>पिन नं0: 226001</p>
        <p>कार्यालय नं0: 0522-2287231</p>
      </div>
    </div>
    <div>
      <p className="font-bold text-footer-foreground">Quick Links</p>
      <div className="mt-3 grid gap-2">
        <Link to="/public/submit-grievance" className="hover:text-footer-foreground">
          Submit Grievance
        </Link>
        <Link to="/public/track" className="hover:text-footer-foreground">
          Track Grievance
        </Link>
        <Link to="/public/faq" className="hover:text-footer-foreground">
          Frequently Asked Questions
        </Link>
      </div>
    </div>
    <div>
      <p className="font-bold text-footer-foreground">Citizen Support</p>
      <p className="mt-3">Helpline: 0522-2287231</p>
      <p className="mt-1">Email: upscstcom@gmail.com</p>
    </div>
  </div>
  <div className="border-t border-footer-border px-6 py-4">
    <div className="mx-auto flex max-w-screen-2xl flex-col items-center gap-3 text-xs sm:flex-row">
      <p className="text-center sm:text-left">
        स्वत्व न्याग (Disclaimer): इस वेबसाइट में दी गयी सामग्री एवं तथ्य मात्र सूचनार्थ एवं मार्गदर्शन हेतु हैं। इसमें दी गयी सामग्री एवं तथ्यों का उपयोग विधिक उद्देश्य हेतु नहीं किया जा सकता।
      </p>
      <a
        href="https://spratechsolution.in"
        target="_blank"
        rel="noopener noreferrer"
        className="shrink-0 whitespace-nowrap text-center hover:text-white sm:ml-auto sm:text-right"
      >
        © {new Date().getFullYear()} SPRA Tech Solutions. All rights reserved.
      </a>
    </div>
  </div>
</footer>
    </div>
  );
}
