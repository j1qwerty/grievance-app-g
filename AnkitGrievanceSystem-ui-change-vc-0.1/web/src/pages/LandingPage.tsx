import { Landmark, UserCog } from 'lucide-react';
import { Link } from 'react-router-dom';
import { LanguageToggle } from '../components/LanguageToggle';
import { GlassCard, GlassPanel } from '../components/ui';

const portals = [
  {
    title: 'Public Login',
    description: 'Submit, track, timeline, reopen, FAQ.',
    to: '/public/login',
    icon: Landmark,
  },
  {
    title: 'Officer Login',
    description: 'Assigned cases, processing, transfer, escalation.',
    to: '/department/login',
    icon: UserCog,
  },
];

export function LandingPage() {
  return (
    <main className="flex min-h-screen items-center justify-center p-6">
      <div className="fixed right-4 top-4 z-50">
        <LanguageToggle />
      </div>
      <div className="max-w-6xl w-full">
        <GlassPanel className="p-8 lg:p-12">
          <div className="absolute -right-24 -top-24 h-72 w-72 rounded-full bg-blue-400/20" />
          <div className="absolute -left-24 -bottom-24 h-72 w-72 rounded-full bg-cyan-400/20" />
          <div className="relative">
            <div className="inline-flex rounded-full border border-blue-100 bg-blue-50 px-4 py-2 text-sm font-black text-blue-700">Select</div>
            <h1 className="mt-5 text-4xl font-black tracking-tight lg:text-6xl">Grievance Redressal System</h1>
            <div className="mt-8 grid gap-5 md:grid-cols-2">
              {portals.map((portal) => {
                const Icon = portal.icon;
                return (
                  <Link key={portal.to} to={portal.to} className="block">
                    <GlassCard hover className="p-6">
                      <Icon className="h-9 w-9 text-blue-600" />
                      <h2 className="mt-3 text-xl font-black">{portal.title}</h2>
                      <p className="mt-2 text-slate-500">{portal.description}</p>
                    </GlassCard>
                  </Link>
                );
              })}
            </div>
          </div>
        </GlassPanel>
      </div>
    </main>
  );
}
