import { useQuery } from '@tanstack/react-query';
import { CalendarDays, CheckCircle2, ClipboardList, FileText, Scale } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, LegalDashboard } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, LoadingScreen, PageHeader, StatusBadge } from '../../components/ui';
import { formatDate } from '../../utils/format';

export function LegalManagementPage() {
  const { can } = useAuth();
  const navigate = useNavigate();
  const dashboard = useQuery({ queryKey: ['legal-management-dashboard'], queryFn: () => api.get<ApiResponse<LegalDashboard>>(endpoints.legalManagement.dashboard).then(unwrap) });
  if (dashboard.isLoading) return <LoadingScreen />;
  if (dashboard.error) return <ErrorState error={dashboard.error} retry={() => dashboard.refetch()} />;
  const data = dashboard.data;
  if (!data) return <EmptyState title="Legal dashboard unavailable" description="No legal management data is available for your current scope." />;
  const metrics = [
    ['Cases', data.summary.totalCases, Scale],
    ['Active cases', data.summary.activeCases, CheckCircle2],
    ['Pending actions', data.summary.pendingActions, ClipboardList],
    ['Submitted opinions', data.summary.submittedOpinions, FileText],
    ['Compliance actions', data.summary.complianceActions, CalendarDays],
  ] as const;
  return (
    <>
      <PageHeader title="Legal management" description="Advocate and legal adviser work assigned to your permitted case scope." />
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-5">
        {metrics.map(([label, value, Icon]) => <Card key={label}><div className="flex items-center gap-3"><span className="rounded-[var(--radius)] bg-primary-soft p-2 text-primary"><Icon size={18} /></span><div><div className="text-2xl font-bold text-text">{value}</div><div className="text-xs text-text-muted">{label}</div></div></div></Card>)}
      </div>
      <div className="mt-6 grid gap-6 xl:grid-cols-[1.25fr_1fr]">
        <Card><h2 className="font-semibold text-text">Assigned legal cases</h2><p className="mt-1 text-sm text-text-muted">Cases visible through your legal access scope.</p>
          {data.cases.length === 0 ? <div className="mt-5"><EmptyState title="No assigned legal cases" description="Assignments will appear here when legal work is allocated." /></div> : <div className="mt-4 space-y-2">{data.cases.map((item) => <button key={item.id} type="button" onClick={() => navigate('/department/legal-management/cases/' + item.id)} className="flex w-full items-center justify-between gap-4 rounded-[var(--radius)] border border-border p-3 text-left hover:bg-surface-muted"><div className="min-w-0"><div className="font-semibold text-text">{item.caseNumber}</div><div className="mt-1 truncate text-sm text-text-muted">{item.title}</div><div className="mt-1 text-xs text-text-muted">{item.jurisdictionName}</div></div><div className="shrink-0 text-right"><StatusBadge status={item.status} />{item.nextHearingAt && <div className="mt-2 text-xs text-text-muted">{formatDate(item.nextHearingAt)}</div>}</div></button>)}</div>}
        </Card>
        <Card><h2 className="font-semibold text-text">Upcoming hearings</h2><p className="mt-1 text-sm text-text-muted">Hearings from your permitted legal cases.</p>
          {data.upcomingHearings.length === 0 ? <div className="mt-5"><EmptyState title="No upcoming hearings" description="Upcoming hearings will appear here." /></div> : <div className="mt-4 space-y-2">{data.upcomingHearings.map((item) => <button key={item.id} type="button" onClick={() => navigate('/department/legal-management/cases/' + item.legalCaseId)} className="w-full rounded-[var(--radius)] border border-border p-3 text-left hover:bg-surface-muted"><div className="flex justify-between gap-3"><strong className="text-sm text-text">{item.title}</strong><span className="text-xs text-text-muted">{item.mode}</span></div><div className="mt-1 text-xs text-text-muted">{item.caseNumber} · {formatDate(item.scheduledAt)}</div><div className="mt-1 text-xs text-text-muted">{item.venue || item.meetingProvider}</div></button>)}</div>}
        </Card>
      </div>
      <Card className="mt-6"><h2 className="font-semibold text-text">Pending legal actions</h2><p className="mt-1 text-sm text-text-muted">Open and in-progress legal work ordered by due date.</p>
        {data.pendingActionsList.length === 0 ? <div className="mt-5"><EmptyState title="No pending actions" description="Legal actions will appear here when created." /></div> : <div className="mt-4 overflow-x-auto"><table className="min-w-full text-left text-sm"><thead className="border-b border-border bg-surface-muted text-xs uppercase tracking-wide text-text-muted"><tr><th className="px-4 py-3">Case</th><th className="px-4 py-3">Action</th><th className="px-4 py-3">Adviser</th><th className="px-4 py-3">Due</th><th className="px-4 py-3">Progress</th><th className="px-4 py-3">Status</th></tr></thead><tbody className="divide-y divide-border">{data.pendingActionsList.map((item) => <tr key={item.id}><td className="px-4 py-3 text-text">{item.caseNumber}</td><td className="px-4 py-3"><button className="font-medium text-primary hover:underline" onClick={() => navigate('/department/legal-management/cases/' + item.legalCaseId)}>{item.title}</button><div className="text-xs text-text-muted">{item.actionType}</div></td><td className="px-4 py-3 text-text-muted">{item.adviserName}</td><td className="px-4 py-3 text-text-muted">{item.dueDate ? formatDate(item.dueDate) : '—'}</td><td className="px-4 py-3 text-text-muted">{item.progressPercentage}%</td><td className="px-4 py-3"><StatusBadge status={item.status} /></td></tr>)}</tbody></table></div>}
      </Card>
      <Card className="mt-6"><div className="flex flex-wrap items-center justify-between gap-3"><div><h2 className="font-semibold text-text">Compliance visibility</h2><p className="mt-1 text-sm text-text-muted">Phase 5 exposes compliance-related legal actions without making legal automation decisions.</p></div><StatusBadge status={data.complianceVisibility.pending > 0 ? 'PENDING' : 'CLEAR'} /></div><p className="mt-3 text-sm text-text">Pending compliance-related legal actions in your scope: <strong>{data.complianceVisibility.pending}</strong>.</p></Card>
      {can('LEGAL_MASTER_VIEW') && <div className="mt-5 flex justify-end"><Button variant="secondary" onClick={() => navigate('/admin/legal-advisers')}>Manage advocate & adviser master records</Button></div>}
    </>
  );
}