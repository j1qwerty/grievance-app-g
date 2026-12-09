import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { useMemo, useState } from 'react';
import { Gavel, Plus, Search } from 'lucide-react';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, LegalCaseListItem, LookupItem, Paginated } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { useLookups } from '../../hooks/useLookups';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { formatDate } from '../../utils/format';

export function CaseManagementPage() {
  const { can } = useAuth();
  const queryClient = useQueryClient();
  const lookups = useLookups();
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({
    title: '',
    caseType: 'Commission Complaint',
    jurisdictionId: '',
    courtName: '',
    filingDate: '',
    petitioner: '',
    respondent: '',
    contactMobile: '',
    grievanceId: '',
    description: '',
  });

  const query = useQuery({
    queryKey: ['legal-cases', search, status],
    queryFn: () =>
      api
        .get<ApiResponse<Paginated<LegalCaseListItem>>>(
          endpoints.caseManagement.cases +
            queryString({ search: search || undefined, status: status || undefined, page: 1, pageSize: 50 }),
        )
        .then(unwrap),
  });

  const create = useMutation({
    mutationFn: () =>
      api
        .post<ApiResponse<LegalCaseListItem>>(endpoints.caseManagement.create, {
          title: form.title,
          caseType: form.caseType,
          jurisdictionId: form.jurisdictionId,
          courtName: form.courtName || undefined,
          filingDate: form.filingDate || undefined,
          petitioner: form.petitioner || undefined,
          respondent: form.respondent || undefined,
          contactMobile: form.contactMobile || undefined,
          grievanceId: form.grievanceId || undefined,
          description: form.description,
        })
        .then(unwrap),
    onSuccess: () => {
      setOpen(false);
      setForm({
        title: '',
        caseType: 'Commission Complaint',
        jurisdictionId: '',
        courtName: '',
        filingDate: '',
        petitioner: '',
        respondent: '',
        contactMobile: '',
        grievanceId: '',
        description: '',
      });
      queryClient.invalidateQueries({ queryKey: ['legal-cases'] });
    },
  });

  const items = useMemo(() => query.data?.items ?? [], [query.data]);

  return (
    <>
      <PageHeader
        title="Case management"
        description="Manage Commission cases and their hearing lifecycle with the same permission and jurisdiction controls used by grievance operations."
        actions={
          can('CASEMGMT_CREATE') ? (
            <Button onClick={() => setOpen(true)}>
              <Plus size={17} />
              New case
            </Button>
          ) : undefined
        }
      />

      <Card className="mb-5">
        <div className="grid gap-4 md:grid-cols-[1fr_220px]">
          <label className="block">
            <span className="mb-1.5 block text-sm font-medium text-text">Search</span>
            <div className="relative">
              <Search size={17} className="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" />
              <input
                className="w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2.5 pl-9 text-sm text-text outline-none focus:border-focus-ring"
                placeholder="Case number, subject, court, petitioner..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />
            </div>
          </label>
          <Select label="Status" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">All statuses</option>
            <option value="OPEN">Open</option>
            <option value="ACTIVE">Active</option>
            <option value="DISPOSED">Disposed</option>
            <option value="CLOSED">Closed</option>
          </Select>
        </div>
      </Card>

      {query.isLoading ? (
        <LoadingScreen />
      ) : query.error ? (
        <ErrorState error={query.error} retry={() => query.refetch()} />
      ) : items.length === 0 ? (
        <EmptyState title="No legal cases found" description="Create a case or adjust the search/filter." />
      ) : (
        <div className="overflow-x-auto rounded-[var(--radius)] border border-border bg-surface surface-shadow">
          <table className="min-w-full text-left text-sm">
            <thead className="border-b border-border bg-surface-muted text-xs uppercase tracking-wide text-text-muted">
              <tr>
                <th className="px-4 py-3">Case</th>
                <th className="px-4 py-3">Subject</th>
                <th className="px-4 py-3">Jurisdiction</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3">Hearings</th>
                <th className="px-4 py-3">Next hearing</th>
                <th className="px-4 py-3">Assignee</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {items.map((item) => (
                <tr key={item.id} className="hover:bg-surface-muted/60">
                  <td className="px-4 py-4">
                    <Link to={'/department/case-management/' + item.id} className="font-semibold text-primary hover:underline">
                      {item.caseNumber}
                    </Link>
                    <div className="mt-1 text-xs text-text-muted">{item.caseType}</div>
                  </td>
                  <td className="px-4 py-4">
                    <div className="font-medium text-text">{item.title}</div>
                    <div className="mt-1 text-xs text-text-muted">{item.courtName || 'Commission/internal case'}</div>
                  </td>
                  <td className="px-4 py-4 text-text-muted">{item.jurisdictionName}</td>
                  <td className="px-4 py-4"><StatusBadge status={item.status} /></td>
                  <td className="px-4 py-4 text-text-muted">{item.hearingCount}</td>
                  <td className="px-4 py-4 text-text-muted">{item.nextHearingAt ? formatDate(item.nextHearingAt) : 'Not scheduled'}</td>
                  <td className="px-4 py-4 text-text-muted">{item.assigneeName || 'Unassigned'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <Modal
        open={open}
        title="Create legal case"
        description="A case number is generated by the server and the new case is assigned to you."
        onClose={() => setOpen(false)}
        size="xl"
      >
        <div className="grid gap-4 md:grid-cols-2">
          <Input label="Case title" required value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} />
          <Input label="Case type" required value={form.caseType} onChange={(e) => setForm({ ...form, caseType: e.target.value })} />
          <Select label="Jurisdiction" required value={form.jurisdictionId} onChange={(e) => setForm({ ...form, jurisdictionId: e.target.value })}>
            <option value="">Select jurisdiction</option>
            {lookups.data?.jurisdictions?.filter((x: LookupItem) => x.unitType !== 'STATE').map((x: LookupItem) => <option key={x.id} value={x.id}>{x.name}</option>)}
          </Select>
          <Input label="Filing date" type="date" value={form.filingDate} onChange={(e) => setForm({ ...form, filingDate: e.target.value })} />
          <Input label="Court / forum" value={form.courtName} onChange={(e) => setForm({ ...form, courtName: e.target.value })} />
          <Input label="Contact mobile" placeholder="10-digit mobile" value={form.contactMobile} onChange={(e) => setForm({ ...form, contactMobile: e.target.value })} />
          <Input label="Petitioner" value={form.petitioner} onChange={(e) => setForm({ ...form, petitioner: e.target.value })} />
          <Input label="Respondent" value={form.respondent} onChange={(e) => setForm({ ...form, respondent: e.target.value })} />
          <Input label="Linked grievance ID/reference (optional)" value={form.grievanceId} onChange={(e) => setForm({ ...form, grievanceId: e.target.value })} />
          <div className="flex items-center gap-2 rounded-[var(--radius)] bg-surface-muted p-3 text-sm text-text-muted">
            <Gavel size={18} className="shrink-0 text-primary" />
            Linked grievances continue to use their existing access rules.
          </div>
        </div>
        <Textarea className="mt-4" label="Case description" required value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
        {create.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{create.error instanceof Error ? create.error.message : 'Case creation failed.'}</p>}
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setOpen(false)}>Cancel</Button>
          <Button disabled={create.isPending || !form.title || !form.caseType || !form.jurisdictionId || form.description.length < 10} onClick={() => create.mutate()}>
            {create.isPending ? 'Creating...' : 'Create case'}
          </Button>
        </div>
      </Modal>
    </>
  );
}
