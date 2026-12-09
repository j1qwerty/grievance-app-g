import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, ClipboardCheck, Plus, Search, Siren } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, ComplianceDashboard, ComplianceObligation, ComplianceObligationDetail, Paginated } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { formatDate } from '../../utils/format';

const EMPTY_FORM = {
  legalCaseId: 'CASE_DEMO_1',
  sourceType: 'COMMISSION_ORDER',
  sourceReference: '',
  title: '',
  description: '',
  dueDate: new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 16),
  priority: 'NORMAL',
  obligatedPartyName: '',
  obligatedPartyReference: '',
  responsibleAuthority: '',
};

export function ComplianceManagementPage() {
  const { can } = useAuth();
  const navigate = useNavigate();
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [priority, setPriority] = useState('');
  const [createOpen, setCreateOpen] = useState(false);
  const [form, setForm] = useState(EMPTY_FORM);
  const dashboard = useQuery({ queryKey: ['compliance-dashboard'], queryFn: () => api.get<ApiResponse<ComplianceDashboard>>(endpoints.compliance.dashboard).then(unwrap) });
  const list = useQuery({
    queryKey: ['compliance-obligations', search, status, priority],
    queryFn: () => api.get<ApiResponse<Paginated<ComplianceObligation>>>(endpoints.compliance.obligations + queryString({ search: search || undefined, status: status || undefined, priority: priority || undefined, page: 1, pageSize: 100 })).then(unwrap),
  });
  const create = useMutation({
    mutationFn: () => api.post<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.obligations, {
      ...form, dueDate: new Date(form.dueDate).toISOString(),
      sourceReference: form.sourceReference || undefined,
      obligatedPartyReference: form.obligatedPartyReference || undefined,
      responsibleAuthority: form.responsibleAuthority || undefined,
    }).then(unwrap),
    onSuccess: (data) => {
      setCreateOpen(false); setForm(EMPTY_FORM);
      client.invalidateQueries({ queryKey: ['compliance-dashboard'] });
      client.invalidateQueries({ queryKey: ['compliance-obligations'] });
      navigate('/department/compliance/' + data.obligation.id);
    },
  });
  const items = useMemo(() => list.data?.items ?? [], [list.data]);
  const metrics = [
    ['Active obligations', dashboard.data?.summary.active ?? 0, ClipboardCheck],
    ['Overdue', dashboard.data?.summary.overdue ?? 0, AlertTriangle],
    ['Escalated', dashboard.data?.summary.escalated ?? 0, Siren],
    ['Repeat defaulters', dashboard.data?.summary.repeatDefaulters ?? 0, AlertTriangle],
    ['Contempt review', dashboard.data?.summary.contemptCandidates ?? 0, Siren],
  ] as const;

  return (
    <>
      <PageHeader title="Compliance & contempt" description="Track legal obligations, action taken reports, due dates, escalations and review flags. Automated indicators support authorized officers; they do not determine contempt." actions={can('COMPLIANCE_CREATE') ? <Button onClick={() => setCreateOpen(true)}><Plus size={16} />New obligation</Button> : undefined} />
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-5">
        {metrics.map(([label, value, Icon]) => <Card key={label}><div className="flex items-center gap-3"><span className="rounded-[var(--radius)] bg-primary-soft p-2 text-primary"><Icon size={18} /></span><div><div className="text-2xl font-bold text-text">{value}</div><div className="text-xs text-text-muted">{label}</div></div></div></Card>)}
      </div>
      <Card className="mt-6">
        <div className="grid gap-4 md:grid-cols-[1fr_200px_200px]">
          <label className="block"><span className="mb-1.5 block text-sm font-medium text-text">Search</span><div className="relative"><Search size={17} className="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" /><input className="w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2.5 pl-9 text-sm text-text" placeholder="Number, party, title or case" value={search} onChange={(e) => setSearch(e.target.value)} /></div></label>
          <Select label="Status" value={status} onChange={(e) => setStatus(e.target.value)}><option value="">All statuses</option>{['OPEN','IN_PROGRESS','PARTIALLY_COMPLIED','COMPLIED','OVERDUE','ESCALATED','CLOSED','CANCELLED'].map((item) => <option key={item} value={item}>{item.replaceAll('_',' ')}</option>)}</Select>
          <Select label="Priority" value={priority} onChange={(e) => setPriority(e.target.value)}><option value="">All priorities</option><option value="NORMAL">Normal</option><option value="HIGH">High</option><option value="CRITICAL">Critical</option></Select>
        </div>
      </Card>
      {dashboard.isLoading || list.isLoading ? <LoadingScreen /> : dashboard.error ? <ErrorState error={dashboard.error} retry={() => dashboard.refetch()} /> : list.error ? <ErrorState error={list.error} retry={() => list.refetch()} /> : items.length === 0 ? <div className="mt-6"><EmptyState title="No compliance obligations" description="Create an obligation or adjust the filters for your permitted jurisdiction." /></div> : (
        <div className="mt-6 space-y-3">{items.map((item) => <button type="button" key={item.id} onClick={() => navigate('/department/compliance/' + item.id)} className="w-full rounded-[var(--radius)] border border-border bg-surface p-4 text-left transition hover:bg-surface-muted"><div className="flex flex-col justify-between gap-3 sm:flex-row sm:items-start"><div className="min-w-0"><div className="flex flex-wrap items-center gap-2"><strong className="text-text">{item.complianceNumber}</strong><StatusBadge status={item.status} /><StatusBadge status={item.priority} />{Boolean(item.contemptCandidate) && <StatusBadge status="CONTEMPT_CANDIDATE" />}</div><h2 className="mt-2 font-semibold text-text">{item.title}</h2><p className="mt-1 text-sm text-text-muted">{item.caseNumber} · {item.caseTitle}</p><p className="mt-1 text-sm text-text-muted">Responsible party: {item.obligatedPartyName}</p><p className="mt-1 text-xs text-text-muted">{item.jurisdictionName} · Due {formatDate(item.dueDate)}</p></div><div className="flex shrink-0 flex-wrap gap-2">{Boolean(item.isRepeatDefaulter) && <StatusBadge status="REPEAT_DEFAULTER" />}{Boolean(item.isCritical) && <StatusBadge status="CRITICAL" />}</div></div></button>)}</div>
      )}
      <Modal open={createOpen} title="Create compliance obligation" description="Link the obligation to a legal case so jurisdiction and case permissions can be enforced." onClose={() => setCreateOpen(false)} size="lg">
        <form onSubmit={(e) => { e.preventDefault(); create.mutate(); }} className="space-y-4">
          <div className="grid gap-4 sm:grid-cols-2">
            <Input label="Legal case ID" required value={form.legalCaseId} onChange={(e) => setForm({ ...form, legalCaseId: e.target.value })} />
            <Select label="Source type" value={form.sourceType} onChange={(e) => setForm({ ...form, sourceType: e.target.value })}><option value="COMMISSION_ORDER">Commission order</option><option value="COURT_ORDER">Court order</option><option value="NOTICE">Notice</option><option value="DIRECTION">Direction</option><option value="OTHER">Other</option></Select>
            <Input label="Source reference" value={form.sourceReference} onChange={(e) => setForm({ ...form, sourceReference: e.target.value })} />
            <Input label="Due date and time" type="datetime-local" required value={form.dueDate} onChange={(e) => setForm({ ...form, dueDate: e.target.value })} />
            <Input label="Title" required value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} />
            <Select label="Priority" value={form.priority} onChange={(e) => setForm({ ...form, priority: e.target.value })}><option value="NORMAL">Normal</option><option value="HIGH">High</option><option value="CRITICAL">Critical</option></Select>
            <Input label="Obligated party" required value={form.obligatedPartyName} onChange={(e) => setForm({ ...form, obligatedPartyName: e.target.value })} />
            <Input label="Party reference" value={form.obligatedPartyReference} onChange={(e) => setForm({ ...form, obligatedPartyReference: e.target.value })} />
            <Input label="Responsible authority" value={form.responsibleAuthority} onChange={(e) => setForm({ ...form, responsibleAuthority: e.target.value })} />
          </div>
          <Textarea label="Required action / obligation" required value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} rows={4} />
          {create.error && <p className="text-sm text-danger">{create.error instanceof Error ? create.error.message : 'Unable to create compliance obligation.'}</p>}
          <div className="flex justify-end gap-2"><Button type="button" variant="secondary" onClick={() => setCreateOpen(false)}>Cancel</Button><Button type="submit" disabled={create.isPending}>{create.isPending ? 'Creating...' : 'Create obligation'}</Button></div>
        </form>
      </Modal>
    </>
  );
}
