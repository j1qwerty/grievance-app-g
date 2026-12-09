import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil, Plus, Scale } from 'lucide-react';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, LegalAdviserDetail, LegalAdviserListItem, Paginated } from '../../api/types';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { useAuth } from '../../auth/AuthProvider';

const EMPTY = { adviserType: 'LEGAL_ADVISER', name: '', enrollmentNumber: '', barCouncil: '', specialization: '', mobile: '', email: '', address: '', jurisdictionId: 'JUR_LUCKNOW', userId: '', notes: '' };

export function LegalAdvisersPage() {
  const { can } = useAuth();
  const queryClient = useQueryClient();
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<LegalAdviserListItem | null>(null);
  const [form, setForm] = useState(EMPTY);
  const query = useQuery({ queryKey: ['legal-adviser-master'], queryFn: () => api.get<ApiResponse<Paginated<LegalAdviserListItem>>>(endpoints.legalManagement.advisers + queryString({ page: 1, pageSize: 100 })).then(unwrap) });
  const save = useMutation({
    mutationFn: () => editing
      ? api.patch<ApiResponse<LegalAdviserDetail>>(endpoints.legalManagement.adviserDetail(editing.id), { ...form, isActive: Boolean(editing.isActive) }).then(unwrap)
      : api.post<ApiResponse<LegalAdviserDetail>>(endpoints.legalManagement.advisers, form).then(unwrap),
    onSuccess: () => { setOpen(false); setEditing(null); setForm(EMPTY); queryClient.invalidateQueries({ queryKey: ['legal-adviser-master'] }); },
  });
  function beginCreate() { setEditing(null); setForm(EMPTY); setOpen(true); }
  function beginEdit(item: LegalAdviserListItem) { setEditing(item); setForm({ adviserType: item.adviserType, name: item.name, enrollmentNumber: item.enrollmentNumber || '', barCouncil: item.barCouncil || '', specialization: item.specialization || '', mobile: item.mobile || '', email: item.email || '', address: item.address || '', jurisdictionId: item.jurisdictionId, userId: item.userId || '', notes: item.notes || '' }); setOpen(true); }
  const items = query.data?.items ?? [];
  return (
    <>
      <PageHeader title="Advocates & legal advisers" description="Maintain legal professional master records, jurisdiction scope, linked accounts and assignment load." actions={can('LEGAL_MASTER_MANAGE') ? <Button onClick={beginCreate}><Plus size={17} />New record</Button> : undefined} />
      {query.isLoading ? <LoadingScreen /> : query.error ? <ErrorState error={query.error} retry={() => query.refetch()} /> : items.length === 0 ? <EmptyState title="No legal professionals" description="Create an advocate or legal adviser record." /> : <div className="grid gap-4 lg:grid-cols-2">{items.map((item) => <Card key={item.id}><div className="flex items-start justify-between gap-3"><div className="flex min-w-0 items-start gap-3"><span className="rounded-[var(--radius)] bg-primary-soft p-2 text-primary"><Scale size={18} /></span><div className="min-w-0"><h3 className="truncate font-semibold text-text">{item.name}</h3><p className="mt-1 text-xs text-text-muted">{item.adviserType} · {item.enrollmentNumber || 'Enrollment not recorded'}</p><p className="mt-1 text-xs text-text-muted">{item.jurisdictionName}{item.specialization ? ' · ' + item.specialization : ''}</p></div></div>{can('LEGAL_MASTER_MANAGE') && <Button variant="secondary" onClick={() => beginEdit(item)}><Pencil size={15} />Edit</Button>}</div><div className="mt-4 grid grid-cols-2 gap-3"><div className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="text-xs text-text-muted">Active assignments</div><div className="mt-1 text-lg font-semibold text-text">{item.activeAssignmentCount}</div></div><div className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="text-xs text-text-muted">Total assignments</div><div className="mt-1 text-lg font-semibold text-text">{item.assignmentCount}</div></div></div><div className="mt-3 flex items-center justify-between gap-3"><div className="text-xs text-text-muted">{item.userName ? 'Linked account: ' + item.userName : 'No linked account'}</div><StatusBadge status={item.isActive ? 'ACTIVE' : 'INACTIVE'} /></div></Card>)}</div>}
      <Modal open={open} title={editing ? 'Edit legal professional' : 'Create legal professional'} description="Maintain only the legal engagement and access data required by the V2 workflow." onClose={() => setOpen(false)} size="xl">
        <div className="grid gap-4 md:grid-cols-2"><Select label="Type" value={form.adviserType} disabled={Boolean(editing)} onChange={(e) => setForm({ ...form, adviserType: e.target.value })}><option value="LEGAL_ADVISER">Legal Adviser</option><option value="ADVOCATE">Advocate</option></Select><Input label="Name" required value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} /><Input label="Enrollment number" value={form.enrollmentNumber} onChange={(e) => setForm({ ...form, enrollmentNumber: e.target.value })} /><Input label="Bar council" value={form.barCouncil} onChange={(e) => setForm({ ...form, barCouncil: e.target.value })} /><Input label="Specialization" value={form.specialization} onChange={(e) => setForm({ ...form, specialization: e.target.value })} /><Input label="Mobile" value={form.mobile} onChange={(e) => setForm({ ...form, mobile: e.target.value })} /><Input label="Email" type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} /><Input label="Jurisdiction" required value={form.jurisdictionId} onChange={(e) => setForm({ ...form, jurisdictionId: e.target.value })} /><Input label="Linked internal user ID (optional)" value={form.userId} onChange={(e) => setForm({ ...form, userId: e.target.value })} /><Input label="Address" value={form.address} onChange={(e) => setForm({ ...form, address: e.target.value })} /></div>
        <Textarea className="mt-4" label="Notes" value={form.notes} onChange={(e) => setForm({ ...form, notes: e.target.value })} rows={5} />
        {save.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{save.error instanceof Error ? save.error.message : 'Save failed.'}</p>}
        <div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setOpen(false)}>Cancel</Button><Button disabled={save.isPending || !form.name.trim() || !form.jurisdictionId.trim()} onClick={() => save.mutate()}>{save.isPending ? 'Saving...' : editing ? 'Save changes' : 'Create record'}</Button></div>
      </Modal>
    </>
  );
}