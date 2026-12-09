import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, BriefcaseBusiness, CalendarDays, FileText, Plus, UserPlus } from 'lucide-react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, LegalAdviserListItem, LegalManagementCaseDetail, LegalDocumentListItem, Paginated } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { formatDate } from '../../utils/format';

export function LegalManagementCasePage() {
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const { can } = useAuth();
  const queryClient = useQueryClient();
  const [assignOpen, setAssignOpen] = useState(false);
  const [opinionOpen, setOpinionOpen] = useState(false);
  const [actionOpen, setActionOpen] = useState(false);
  const [progressOpen, setProgressOpen] = useState(false);
  const [selectedAssignment, setSelectedAssignment] = useState('');
  const [selectedAdviser, setSelectedAdviser] = useState('');
  const [form, setForm] = useState({
    assignmentNotes: '', subject: '', opinionText: '', recommendation: '', opinionStatus: 'SUBMITTED',
    actionType: 'LEGAL_REPRESENTATION', actionTitle: '', actionDescription: '', dueDate: '', actionProgress: '0',
    progress: '0', progressNote: '',
  });

  const detail = useQuery({
    queryKey: ['legal-case-detail', id],
    queryFn: () => api.get<ApiResponse<LegalManagementCaseDetail>>(endpoints.legalManagement.caseDetail(id)).then(unwrap),
    enabled: Boolean(id),
  });
  const advisers = useQuery({
    queryKey: ['legal-assignment-advisers'],
    queryFn: () => api.get<ApiResponse<Paginated<LegalAdviserListItem>>>(endpoints.legalManagement.advisers + queryString({ page: 1, pageSize: 100, active: true })).then(unwrap),
    enabled: can('LEGAL_ASSIGN'),
  });
  const documents = useQuery({
    queryKey: ['legal-case-documents', id],
    queryFn: () => api.get<ApiResponse<Paginated<LegalDocumentListItem>>>(endpoints.documentRepository.documents + queryString({ legalCaseId: id, page: 1, pageSize: 100 })).then(unwrap),
    enabled: can('LEGAL_DOCUMENT_VIEW'),
  });

  const assign = useMutation({
    mutationFn: () => api.post<ApiResponse<LegalManagementCaseDetail>>(endpoints.legalManagement.assign(id), { legalAdviserId: selectedAdviser, notes: form.assignmentNotes || undefined }).then(unwrap),
    onSuccess: () => { setAssignOpen(false); setSelectedAdviser(''); queryClient.invalidateQueries({ queryKey: ['legal-case-detail', id] }); },
  });
  const opinion = useMutation({
    mutationFn: () => api.post<ApiResponse<LegalManagementCaseDetail>>(endpoints.legalManagement.opinions(id), { legalAdviserId: selectedAdviser || undefined, subject: form.subject, opinionText: form.opinionText, recommendation: form.recommendation || undefined, status: form.opinionStatus }).then(unwrap),
    onSuccess: () => { setOpinionOpen(false); queryClient.invalidateQueries({ queryKey: ['legal-case-detail', id] }); setForm((f) => ({ ...f, subject: '', opinionText: '', recommendation: '' })); },
  });
  const action = useMutation({
    mutationFn: () => api.post<ApiResponse<LegalManagementCaseDetail>>(endpoints.legalManagement.actions(id), { legalAdviserId: selectedAdviser || undefined, actionType: form.actionType, title: form.actionTitle, description: form.actionDescription, dueDate: form.dueDate || undefined, status: 'OPEN', progressPercentage: Number(form.actionProgress) || 0 }).then(unwrap),
    onSuccess: () => { setActionOpen(false); queryClient.invalidateQueries({ queryKey: ['legal-case-detail', id] }); setForm((f) => ({ ...f, actionTitle: '', actionDescription: '', dueDate: '' })); },
  });
  const progress = useMutation({
    mutationFn: () => api.post<ApiResponse<LegalManagementCaseDetail>>(endpoints.legalManagement.progress(selectedAssignment), { progressPercentage: Number(form.progress) || 0, note: form.progressNote }).then(unwrap),
    onSuccess: () => { setProgressOpen(false); queryClient.invalidateQueries({ queryKey: ['legal-case-detail', id] }); setForm((f) => ({ ...f, progress: '0', progressNote: '' })); },
  });
  const updateAction = useMutation({
    mutationFn: ({ actionId, status }: { actionId: string; status: string }) => api.patch<ApiResponse<LegalManagementCaseDetail>>(endpoints.legalManagement.action(actionId), { status }).then(unwrap),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['legal-case-detail', id] }),
  });
  const updateAssignment = useMutation({
    mutationFn: ({ assignmentId, status }: { assignmentId: string; status: string }) => api.patch<ApiResponse<LegalManagementCaseDetail>>(endpoints.legalManagement.assignment(assignmentId), { status, closureNote: status === 'COMPLETED' ? 'Legal adviser marked the assignment complete.' : undefined }).then(unwrap),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['legal-case-detail', id] }),
  });

  const nextHearing = useMemo(() => detail.data?.hearings.find((h) => (h.status === 'SCHEDULED' || h.status === 'ADJOURNED')), [detail.data]);
  if (detail.isLoading) return <LoadingScreen />;
  if (detail.error) return <ErrorState error={detail.error} retry={() => detail.refetch()} />;
  if (!detail.data) return <EmptyState title="Legal case not found" description="The legal case is outside your scope or no longer exists." />;

  return (
    <>
      <div className="mb-5 flex flex-wrap items-center justify-between gap-3"><Button variant="secondary" onClick={() => navigate('/department/legal-management')}><ArrowLeft size={15} />Back</Button><div className="flex flex-wrap gap-2">{can('LEGAL_ASSIGN') && <Button variant="secondary" onClick={() => setAssignOpen(true)}><UserPlus size={16} />Assign adviser</Button>}{can('LEGAL_OPINION_SUBMIT') && <Button onClick={() => setOpinionOpen(true)}><FileText size={16} />Legal opinion</Button>}{can('LEGAL_ACTION_MANAGE') && <Button variant="secondary" onClick={() => setActionOpen(true)}><Plus size={16} />Legal action</Button>}</div></div>
      <PageHeader title={String(detail.data.case_number || detail.data.caseNumber)} description={String(detail.data.title)} />
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4"><Card><div className="text-xs text-text-muted">Status</div><div className="mt-2"><StatusBadge status={String(detail.data.status)} /></div></Card><Card><div className="text-xs text-text-muted">Jurisdiction</div><div className="mt-2 font-semibold text-text">{String(detail.data.jurisdiction_name)}</div></Card><Card><div className="text-xs text-text-muted">Next hearing</div><div className="mt-2 font-semibold text-text">{nextHearing ? formatDate(nextHearing.scheduledAt) : '—'}</div></Card><Card><div className="text-xs text-text-muted">Pending compliance actions</div><div className="mt-2 font-semibold text-text">{detail.data.complianceVisibility.pending}</div></Card></div>
      <div className="mt-6 grid gap-6 xl:grid-cols-[1.2fr_1fr]">
        <Card><div className="flex items-center justify-between"><div><h2 className="font-semibold text-text">Legal team</h2><p className="mt-1 text-sm text-text-muted">Active and historical assignments.</p></div><BriefcaseBusiness size={18} className="text-text-muted" /></div>
          {detail.data.legalAdvisers.length === 0 ? <div className="mt-5"><EmptyState title="No legal adviser assigned" description="Assign an advocate or legal adviser to this case." /></div> : <div className="mt-4 space-y-3">{detail.data.legalAdvisers.map((a) => <div key={a.id} className="rounded-[var(--radius)] border border-border p-4"><div className="flex flex-wrap justify-between gap-3"><div><div className="font-semibold text-text">{a.name}</div><div className="mt-1 text-xs text-text-muted">{a.adviserType} · {a.enrollmentNumber || 'Enrollment not recorded'}{a.specialization ? ' · ' + a.specialization : ''}</div></div><StatusBadge status={a.status} /></div><div className="mt-3"><div className="flex justify-between text-xs text-text-muted"><span>Progress</span><span>{a.currentProgressPercentage}%</span></div><div className="mt-1 h-2 overflow-hidden rounded-full bg-surface-muted"><div className="h-full bg-primary" style={{ width: a.currentProgressPercentage + '%' }} /></div></div><div className="mt-3 flex flex-wrap gap-2">{can('LEGAL_PROGRESS_UPDATE') && a.status === 'ACTIVE' && <Button variant="secondary" onClick={() => { setSelectedAssignment(a.id); setProgressOpen(true); }}>Update progress</Button>}{can('LEGAL_CLOSURE_MANAGE') && a.status === 'ACTIVE' && <Button variant="secondary" onClick={() => updateAssignment.mutate({ assignmentId: a.id, status: 'COMPLETED' })}>Mark completed</Button>}</div></div>)}</div>}
        </Card>
        <Card><div className="flex items-center gap-2"><CalendarDays size={18} className="text-primary" /><h2 className="font-semibold text-text">Hearings</h2></div>{detail.data.hearings.length === 0 ? <p className="mt-4 text-sm text-text-muted">No hearings recorded.</p> : <div className="mt-4 space-y-2">{detail.data.hearings.map((h) => <div key={h.id} className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="flex justify-between gap-2"><strong className="text-sm text-text">{h.title}</strong><StatusBadge status={h.status} /></div><div className="mt-1 text-xs text-text-muted">{formatDate(h.scheduledAt)} · {h.mode} · {h.venue || h.meetingProvider}</div></div>)}</div>}</Card>
      </div>
      <Card className="mt-6"><div className="flex items-center justify-between"><div><h2 className="font-semibold text-text">Legal documents</h2><p className="mt-1 text-sm text-text-muted">Case-linked documents from the central repository.</p></div></div>{!can('LEGAL_DOCUMENT_VIEW') ? <p className="mt-4 text-sm text-text-muted">Document access is not included in your current permissions.</p> : documents.isLoading ? <div className="mt-4"><LoadingScreen /></div> : documents.error ? <div className="mt-4"><ErrorState error={documents.error} retry={() => documents.refetch()} /></div> : (documents.data?.items ?? []).length === 0 ? <div className="mt-4"><EmptyState title="No case documents" description="Linked documents will appear here." /></div> : <div className="mt-4 space-y-2">{(documents.data?.items ?? []).map((doc) => <div key={doc.id} className="flex flex-wrap items-center justify-between gap-3 rounded-[var(--radius)] border border-border p-3"><div><div className="font-medium text-text">{doc.documentNumber}</div><div className="text-xs text-text-muted">{doc.title} · v{doc.currentVersion} · {doc.scanStatus}</div></div><Button variant="secondary" onClick={() => api.download(endpoints.documentRepository.download(doc.id), doc.originalName)}>Download</Button></div>)}</div>}</Card>
      <div className="mt-6 grid gap-6 xl:grid-cols-2">
        <Card><h2 className="font-semibold text-text">Legal opinions</h2>{detail.data.legalOpinions.length === 0 ? <div className="mt-4"><EmptyState title="No legal opinions" description="Record a legal opinion when the legal view is ready." /></div> : <div className="mt-4 space-y-3">{detail.data.legalOpinions.map((o) => <div key={o.id} className="rounded-[var(--radius)] border border-border p-4"><div className="flex justify-between gap-3"><strong className="text-sm text-text">{o.subject}</strong><StatusBadge status={o.status} /></div><p className="mt-2 whitespace-pre-wrap text-sm text-text-muted">{o.opinionText}</p>{o.recommendation && <p className="mt-2 text-sm text-text"><strong>Recommendation:</strong> {o.recommendation}</p>}<div className="mt-2 text-xs text-text-muted">{o.adviserName} · {formatDate(o.updatedAt)}</div></div>)}</div>}</Card>
        <Card><h2 className="font-semibold text-text">Legal actions</h2>{detail.data.legalActions.length === 0 ? <div className="mt-4"><EmptyState title="No legal actions" description="Create an action for the assigned legal professional." /></div> : <div className="mt-4 space-y-3">{detail.data.legalActions.map((a) => <div key={a.id} className="rounded-[var(--radius)] border border-border p-4"><div className="flex flex-wrap items-start justify-between gap-3"><div><div className="font-semibold text-text">{a.title}</div><div className="mt-1 text-xs text-text-muted">{a.actionType} · {a.adviserName}</div></div><StatusBadge status={a.status} /></div><p className="mt-2 text-sm text-text-muted">{a.description}</p><div className="mt-3 flex justify-between text-xs text-text-muted"><span>{a.progressPercentage}%</span><span>{a.dueDate ? formatDate(a.dueDate) : 'No due date'}</span></div>{can('LEGAL_ACTION_MANAGE') && a.status !== 'COMPLETED' && a.status !== 'CANCELLED' && <div className="mt-3 flex justify-end"><Button variant="secondary" onClick={() => updateAction.mutate({ actionId: a.id, status: a.progressPercentage >= 100 ? 'COMPLETED' : 'IN_PROGRESS' })}>{a.progressPercentage >= 100 ? 'Complete' : 'Mark in progress'}</Button></div>}</div>)}</div>}</Card>
      </div>
      {detail.data.legalProgress.length > 0 && <Card className="mt-6"><h2 className="font-semibold text-text">Progress updates</h2><div className="mt-4 space-y-2">{detail.data.legalProgress.slice(0, 20).map((p) => <div key={p.id} className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="flex justify-between text-xs text-text-muted"><span>{p.progressPercentage}%</span><span>{formatDate(p.createdAt)}</span></div><p className="mt-1 text-sm text-text">{p.note}</p></div>)}</div></Card>}
      <Modal open={assignOpen} title="Assign legal adviser" description="Assignment is constrained to the case and adviser jurisdiction scope." onClose={() => setAssignOpen(false)}><Select label="Advocate / legal adviser" value={selectedAdviser} onChange={(e) => setSelectedAdviser(e.target.value)}><option value="">Select a professional</option>{(advisers.data?.items ?? []).map((a) => <option key={a.id} value={a.id}>{a.name} · {a.adviserType}</option>)}</Select><Textarea className="mt-4" label="Assignment notes" value={form.assignmentNotes} onChange={(e) => setForm({ ...form, assignmentNotes: e.target.value })} />{assign.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{assign.error instanceof Error ? assign.error.message : 'Assignment failed.'}</p>}<div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setAssignOpen(false)}>Cancel</Button><Button disabled={assign.isPending || !selectedAdviser} onClick={() => assign.mutate()}>Assign</Button></div></Modal>
      <Modal open={opinionOpen} title="Record legal opinion" description="Record or submit the legal view for this case." onClose={() => setOpinionOpen(false)} size="xl">{can('LEGAL_ASSIGN') && <Select label="Legal professional" value={selectedAdviser} onChange={(e) => setSelectedAdviser(e.target.value)}><option value="">Use my active assignment</option>{detail.data.legalAdvisers.filter((a) => a.status === 'ACTIVE').map((a) => <option key={a.legalAdviserId} value={a.legalAdviserId}>{a.name}</option>)}</Select>}<Input className="mt-4" label="Subject" required value={form.subject} onChange={(e) => setForm({ ...form, subject: e.target.value })} /><Textarea className="mt-4" label="Opinion" required value={form.opinionText} onChange={(e) => setForm({ ...form, opinionText: e.target.value })} rows={10} /><Textarea className="mt-4" label="Recommendation" value={form.recommendation} onChange={(e) => setForm({ ...form, recommendation: e.target.value })} rows={5} /><Select className="mt-4" label="Status" value={form.opinionStatus} onChange={(e) => setForm({ ...form, opinionStatus: e.target.value })}><option value="DRAFT">Draft</option><option value="SUBMITTED">Submitted</option></Select>{opinion.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{opinion.error instanceof Error ? opinion.error.message : 'Opinion save failed.'}</p>}<div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setOpinionOpen(false)}>Cancel</Button><Button disabled={opinion.isPending || !form.subject.trim() || form.opinionText.trim().length < 10} onClick={() => opinion.mutate()}>{opinion.isPending ? 'Saving...' : 'Save opinion'}</Button></div></Modal>
      <Modal open={actionOpen} title="Create legal action" description="Track a concrete action for the assigned legal professional." onClose={() => setActionOpen(false)} size="xl">{can('LEGAL_ASSIGN') && <Select label="Legal professional" value={selectedAdviser} onChange={(e) => setSelectedAdviser(e.target.value)}><option value="">Use my active assignment</option>{detail.data.legalAdvisers.filter((a) => a.status === 'ACTIVE').map((a) => <option key={a.legalAdviserId} value={a.legalAdviserId}>{a.name}</option>)}</Select>}<div className="mt-4 grid gap-4 md:grid-cols-2"><Input label="Action type" value={form.actionType} onChange={(e) => setForm({ ...form, actionType: e.target.value })} /><Input label="Title" required value={form.actionTitle} onChange={(e) => setForm({ ...form, actionTitle: e.target.value })} /><Input label="Due date" type="datetime-local" value={form.dueDate} onChange={(e) => setForm({ ...form, dueDate: e.target.value })} /><Input label="Initial progress %" type="number" min="0" max="100" value={form.actionProgress} onChange={(e) => setForm({ ...form, actionProgress: e.target.value })} /></div><Textarea className="mt-4" label="Description" required value={form.actionDescription} onChange={(e) => setForm({ ...form, actionDescription: e.target.value })} rows={7} />{action.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{action.error instanceof Error ? action.error.message : 'Action creation failed.'}</p>}<div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setActionOpen(false)}>Cancel</Button><Button disabled={action.isPending || !form.actionTitle.trim() || form.actionDescription.trim().length < 2} onClick={() => action.mutate()}>{action.isPending ? 'Saving...' : 'Create action'}</Button></div></Modal>
      <Modal open={progressOpen} title="Update legal progress" description="Record the current percentage and a dated progress note." onClose={() => setProgressOpen(false)}><Input label="Progress %" type="number" min="0" max="100" value={form.progress} onChange={(e) => setForm({ ...form, progress: e.target.value })} /><Textarea className="mt-4" label="Progress note" required value={form.progressNote} onChange={(e) => setForm({ ...form, progressNote: e.target.value })} rows={7} />{progress.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{progress.error instanceof Error ? progress.error.message : 'Progress update failed.'}</p>}<div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setProgressOpen(false)}>Cancel</Button><Button disabled={progress.isPending || !form.progressNote.trim()} onClick={() => progress.mutate()}>{progress.isPending ? 'Saving...' : 'Record update'}</Button></div></Modal>
    </>
  );
}