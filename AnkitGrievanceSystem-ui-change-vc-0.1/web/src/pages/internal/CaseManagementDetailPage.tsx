import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link, useParams, useNavigate } from 'react-router-dom';
import { CalendarDays, ExternalLink, FileText, MessageCircle, Plus, Video } from 'lucide-react';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, LegalCaseDetail } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { formatDate, formatDateOnly } from '../../utils/format';

export function CaseManagementDetailPage() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { can } = useAuth();
  const queryClient = useQueryClient();
  const [hearingOpen, setHearingOpen] = useState(false);
  const [proceedingOpen, setProceedingOpen] = useState<string | null>(null);
  const [orderOpen, setOrderOpen] = useState<string | null>(null);
  const [whatsappOpen, setWhatsappOpen] = useState<string | null>(null);
  const [editOpen, setEditOpen] = useState(false);
  const [proceedingNote, setProceedingNote] = useState('');
  const [orderForm, setOrderForm] = useState({ orderNumber: '', orderType: 'Hearing Order', orderDate: new Date().toISOString().slice(0, 10), title: '', summary: '' });
  const [caseForm, setCaseForm] = useState({ title: '', caseType: '', courtName: '', filingDate: '', petitioner: '', respondent: '', contactMobile: '', description: '', status: 'OPEN', jurisdictionId: '' });
  const [hearingForm, setHearingForm] = useState({ title: 'Case hearing', agenda: '', scheduledAt: '', durationMinutes: 60, mode: 'PHYSICAL', venue: '', provider: 'MANUAL', meetingLink: '' });

  const query = useQuery({
    queryKey: ['legal-case', id],
    enabled: Boolean(id),
    queryFn: () => api.get<ApiResponse<LegalCaseDetail>>(endpoints.caseManagement.detail(id || '')).then(unwrap),
  });

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ['legal-case', id] });
    queryClient.invalidateQueries({ queryKey: ['legal-cases'] });
  };

  const createHearing = useMutation({
    mutationFn: () =>
      api.post<ApiResponse<LegalCaseDetail>>(endpoints.caseManagement.createHearing(id || ''), {
        title: hearingForm.title,
        agenda: hearingForm.agenda || undefined,
        scheduledAt: new Date(hearingForm.scheduledAt).toISOString(),
        durationMinutes: Number(hearingForm.durationMinutes),
        mode: hearingForm.mode,
        venue: hearingForm.mode === 'PHYSICAL' ? hearingForm.venue : undefined,
        provider: hearingForm.mode === 'PHYSICAL' ? 'NONE' : hearingForm.provider,
        meetingLink: hearingForm.mode === 'ONLINE' && hearingForm.provider === 'MANUAL' ? hearingForm.meetingLink : undefined,
      }).then(unwrap),
    onSuccess: () => { setHearingOpen(false); invalidate(); },
  });

  const updateHearing = useMutation({
    mutationFn: (payload: { hearingId: string; body: Record<string, unknown> }) =>
      api.patch<ApiResponse<LegalCaseDetail>>(endpoints.caseManagement.updateHearing(id || '', payload.hearingId), payload.body).then(unwrap),
    onSuccess: invalidate,
  });

  const addProceeding = useMutation({
    mutationFn: () => api.post<ApiResponse<LegalCaseDetail>>(endpoints.caseManagement.proceeding(id || '', proceedingOpen || ''), { note: proceedingNote }).then(unwrap),
    onSuccess: () => { setProceedingOpen(null); setProceedingNote(''); invalidate(); },
  });

  const addOrder = useMutation({
    mutationFn: () => api.post<ApiResponse<LegalCaseDetail>>(endpoints.caseManagement.order(id || ''), { hearingId: orderOpen, orderNumber: orderForm.orderNumber || undefined, orderType: orderForm.orderType, orderDate: orderForm.orderDate, title: orderForm.title, summary: orderForm.summary }).then(unwrap),
    onSuccess: () => { setOrderOpen(null); setOrderForm({ orderNumber: '', orderType: 'Hearing Order', orderDate: new Date().toISOString().slice(0, 10), title: '', summary: '' }); invalidate(); },
  });

  const updateCase = useMutation({
    mutationFn: () => api.patch<ApiResponse<LegalCaseDetail>>(endpoints.caseManagement.update(id || ''), caseForm).then(unwrap),
    onSuccess: () => { setEditOpen(false); invalidate(); },
  });

  const whatsapp = useQuery({
    queryKey: ['hearing-whatsapp', id, whatsappOpen],
    enabled: Boolean(id && whatsappOpen),
    queryFn: () => api.get<ApiResponse<{ recipientMobile: string; message: string; whatsappUrl: string }>>(endpoints.caseManagement.whatsapp(id || '', whatsappOpen || '')).then(unwrap),
  });

  if (query.isLoading) return <LoadingScreen />;
  if (query.error || !query.data) return <ErrorState error={query.error || new Error('Case not found.')} retry={() => query.refetch()} />;

  const c = query.data;

  const openEdit = () => {
    setCaseForm({
      title: String(c.title || ''),
      caseType: String(c.case_type || ''),
      courtName: String(c.court_name || ''),
      filingDate: c.filing_date ? String(c.filing_date).slice(0, 10) : '',
      petitioner: String(c.petitioner || ''),
      respondent: String(c.respondent || ''),
      contactMobile: String(c.contact_mobile || ''),
      description: String(c.description || ''),
      status: String(c.status || 'OPEN'),
      jurisdictionId: String(c.jurisdiction_id || ''),
    });
    setEditOpen(true);
  };

  return (
    <>
      <PageHeader
        title={c.case_number}
        description={c.title}
        actions={<div className="flex gap-2"><Button variant="secondary" onClick={() => navigate('/department/case-management')}>Back</Button>{can('CASEMGMT_UPDATE') && <Button variant="secondary" onClick={openEdit}>Edit case</Button>}</div>}
      />

      <div className="grid gap-5 xl:grid-cols-[1.2fr_.8fr]">
        <Card>
          <div className="flex items-start justify-between gap-4"><div><p className="text-xs font-semibold uppercase tracking-wide text-text-muted">Case status</p><div className="mt-2"><StatusBadge status={c.status} /></div></div><div className="text-right text-xs text-text-muted"><div>Filed: {c.filing_date ? formatDateOnly(c.filing_date) : 'Not set'}</div><div className="mt-1">Created: {formatDate(c.created_at)}</div></div></div>
          <div className="mt-5 grid gap-4 sm:grid-cols-2">
            <div><p className="text-xs text-text-muted">Case type</p><p className="mt-1 font-semibold text-text">{c.case_type}</p></div>
            <div><p className="text-xs text-text-muted">Jurisdiction</p><p className="mt-1 font-semibold text-text">{c.jurisdiction_name}</p></div>
            <div><p className="text-xs text-text-muted">Court / forum</p><p className="mt-1 font-semibold text-text">{c.court_name || 'Not specified'}</p></div>
            <div><p className="text-xs text-text-muted">Assignee</p><p className="mt-1 font-semibold text-text">{c.assignee_name || 'Unassigned'}</p></div>
            <div><p className="text-xs text-text-muted">Petitioner</p><p className="mt-1 font-semibold text-text">{c.petitioner || 'Not specified'}</p></div>
            <div><p className="text-xs text-text-muted">Respondent</p><p className="mt-1 font-semibold text-text">{c.respondent || 'Not specified'}</p></div>
          </div>
          <div className="mt-5 rounded-[var(--radius)] bg-surface-muted p-4 text-sm text-text whitespace-pre-wrap">{c.description}</div>
          {c.grievance_id && <div className="mt-4 rounded-[var(--radius)] border border-border p-4 text-sm"><span className="text-text-muted">Linked grievance: </span><Link className="font-semibold text-primary hover:underline" to={'/department/cases/' + c.grievance_id}>{c.grievance_id}</Link></div>}
        </Card>

        <Card>
          <div className="flex items-center gap-2"><CalendarDays className="text-primary" size={19} /><div><h2 className="font-bold text-text">Hearing summary</h2><p className="text-xs text-text-muted">{c.hearings.length} hearing record(s)</p></div></div>
          <div className="mt-5 space-y-3">
            {c.hearings.filter((h) => h.status === 'SCHEDULED' || h.status === 'ADJOURNED').slice(0, 3).map((h) => <div key={h.id} className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="flex items-center justify-between gap-3"><strong className="text-sm text-text">{h.title}</strong><StatusBadge status={h.status} /></div><p className="mt-1 text-xs text-text-muted">{formatDate(h.scheduledAt)}</p></div>)}
            {c.hearings.length === 0 && <p className="text-sm text-text-muted">No hearing has been scheduled.</p>}
          </div>
        </Card>
      </div>

      <Card className="mt-5">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between"><div><h2 className="text-xl font-bold text-text">Hearings</h2><p className="text-sm text-text-muted">Physical or online hearings, including Webex and manual meeting links.</p></div>{can('HEARING_CREATE') && <Button onClick={() => { setHearingForm({ title: 'Case hearing', agenda: '', scheduledAt: '', durationMinutes: 60, mode: 'PHYSICAL', venue: '', provider: c.webexConfigured ? 'WEBEX' : 'MANUAL', meetingLink: '' }); setHearingOpen(true); }}><Plus size={17} /> Schedule hearing</Button>}</div>
        <div className="mt-5 space-y-4">
          {c.hearings.map((h) => <div key={h.id} className="rounded-[var(--radius)] border border-border bg-surface-muted p-4">
            <div className="flex flex-col gap-3 lg:flex-row lg:items-start lg:justify-between">
              <div><div className="flex flex-wrap items-center gap-2"><h3 className="font-semibold text-text">{h.title}</h3><StatusBadge status={h.status} /></div><p className="mt-1 text-sm text-text-muted">{formatDate(h.scheduledAt)} · {h.durationMinutes} minutes</p>
                {h.mode === 'ONLINE' ? <div className="mt-2 flex flex-wrap items-center gap-2 text-sm"><Video size={16} className="text-primary" /><span className="text-text">{h.meetingProvider === 'WEBEX' ? 'Webex' : 'Manual online meeting'}</span>{h.meetingLink && <a className="inline-flex items-center gap-1 font-semibold text-primary hover:underline" href={h.meetingLink} target="_blank" rel="noreferrer">Join link <ExternalLink size={14} /></a>}</div> : <p className="mt-2 text-sm text-text-muted">Venue: {h.venue || 'Not specified'}</p>}
                {h.agenda && <p className="mt-2 whitespace-pre-wrap text-sm text-text">{h.agenda}</p>}
              </div>
              <div className="flex flex-wrap gap-2">
                {can('HEARING_INVITE') && <Button variant="secondary" onClick={() => setWhatsappOpen(h.id)}><MessageCircle size={16} /> WhatsApp</Button>}
                {can('HEARING_UPDATE') && h.status !== 'COMPLETED' && h.status !== 'CANCELLED' && <><Button variant="secondary" disabled={updateHearing.isPending} onClick={() => updateHearing.mutate({ hearingId: h.id, body: { status: h.status === 'SCHEDULED' ? 'ADJOURNED' : 'SCHEDULED', adjournedTo: h.status === 'SCHEDULED' ? new Date(Date.now() + 86400000).toISOString() : undefined } })}>{h.status === 'SCHEDULED' ? 'Adjourn' : 'Reschedule'}</Button>{can('HEARING_COMPLETE') && <Button variant="secondary" disabled={updateHearing.isPending} onClick={() => updateHearing.mutate({ hearingId: h.id, body: { status: 'COMPLETED', proceedingsSummary: h.proceedingsSummary || 'Hearing completed.' } })}>Complete</Button>}</>}
                {can('PROCEEDING_ADD') && <Button variant="secondary" onClick={() => setProceedingOpen(h.id)}>Proceeding</Button>}
                {can('ORDER_MANAGE') && <Button variant="secondary" onClick={() => setOrderOpen(h.id)}>Order</Button>}
              </div>
            </div>
            {h.proceedingsSummary && <div className="mt-3 rounded-[var(--radius)] bg-surface p-3 text-sm text-text"><strong>Proceedings:</strong> {h.proceedingsSummary}</div>}
          </div>)}
        </div>
      </Card>

      <div className="mt-5 grid gap-5 lg:grid-cols-2">
        <Card><div className="flex items-center gap-2"><FileText className="text-primary" size={18} /><h2 className="font-bold text-text">Case diary</h2></div><div className="mt-4 space-y-3">{(c.activities || []).map((item) => <div key={item.id} className="border-l-2 border-border pl-3"><p className="text-sm font-medium text-text">{item.message}</p><p className="mt-1 text-xs text-text-muted">{item.actorName || 'System'} · {formatDate(item.createdAt)}</p></div>)}</div></Card>
        <Card><div className="flex items-center gap-2"><FileText className="text-primary" size={18} /><h2 className="font-bold text-text">Orders</h2></div><div className="mt-4 space-y-3">{(c.orders || []).map((item) => <div key={item.id} className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="flex justify-between gap-3"><strong className="text-sm text-text">{item.title}</strong><span className="text-xs text-text-muted">{formatDateOnly(item.orderDate)}</span></div><p className="mt-1 text-xs text-text-muted">{item.orderType}{item.orderNumber ? ' · ' + item.orderNumber : ''}</p><p className="mt-2 whitespace-pre-wrap text-sm text-text">{item.summary}</p></div>)}</div></Card>
      </div>

      <Modal open={hearingOpen} title="Schedule hearing" description="Webex is optional; manual links remain available." onClose={() => setHearingOpen(false)} size="lg">
        <div className="grid gap-4 md:grid-cols-2">
          <Input label="Hearing title" required value={hearingForm.title} onChange={(e) => setHearingForm({ ...hearingForm, title: e.target.value })} />
          <Input label="Scheduled date/time" required type="datetime-local" value={hearingForm.scheduledAt} onChange={(e) => setHearingForm({ ...hearingForm, scheduledAt: e.target.value })} />
          <Input label="Duration (minutes)" required type="number" min={15} max={480} value={hearingForm.durationMinutes} onChange={(e) => setHearingForm({ ...hearingForm, durationMinutes: Number(e.target.value) })} />
          <Select label="Mode" value={hearingForm.mode} onChange={(e) => setHearingForm({ ...hearingForm, mode: e.target.value, provider: e.target.value === 'PHYSICAL' ? 'NONE' : (c.webexConfigured ? 'WEBEX' : 'MANUAL') })}><option value="PHYSICAL">Physical</option><option value="ONLINE">Online</option></Select>
          {hearingForm.mode === 'PHYSICAL' ? <Input label="Venue" required value={hearingForm.venue} onChange={(e) => setHearingForm({ ...hearingForm, venue: e.target.value })} /> : <Select label="Meeting provider" value={hearingForm.provider} onChange={(e) => setHearingForm({ ...hearingForm, provider: e.target.value })}><option value="MANUAL">Manual link</option>{c.webexConfigured && <option value="WEBEX">Webex</option>}</Select>}
        </div>
        {hearingForm.mode === 'ONLINE' && hearingForm.provider === 'MANUAL' && <Input className="mt-4" label="Meeting URL" required value={hearingForm.meetingLink} onChange={(e) => setHearingForm({ ...hearingForm, meetingLink: e.target.value })} />}
        <Textarea className="mt-4" label="Agenda" value={hearingForm.agenda} onChange={(e) => setHearingForm({ ...hearingForm, agenda: e.target.value })} />
        {createHearing.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{createHearing.error instanceof Error ? createHearing.error.message : 'Hearing creation failed.'}</p>}
        <div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setHearingOpen(false)}>Cancel</Button><Button disabled={createHearing.isPending || !hearingForm.title || !hearingForm.scheduledAt || (hearingForm.mode === 'PHYSICAL' ? !hearingForm.venue : hearingForm.provider === 'MANUAL' && !hearingForm.meetingLink)} onClick={() => createHearing.mutate()}>{createHearing.isPending ? 'Scheduling...' : 'Schedule hearing'}</Button></div>
      </Modal>

      <Modal open={Boolean(proceedingOpen)} title="Add proceeding" description="Record a hearing proceeding." onClose={() => setProceedingOpen(null)}>
        <Textarea label="Proceeding note" required value={proceedingNote} onChange={(e) => setProceedingNote(e.target.value)} />
        <div className="mt-5 flex justify-end"><Button disabled={!proceedingNote.trim() || addProceeding.isPending} onClick={() => addProceeding.mutate()}>{addProceeding.isPending ? 'Saving...' : 'Save proceeding'}</Button></div>
      </Modal>

      <Modal open={Boolean(orderOpen)} title="Record case order" description="Order document storage is part of the legal document repository phase." onClose={() => setOrderOpen(null)} size="lg">
        <div className="grid gap-4 md:grid-cols-2">
          <Input label="Order number" value={orderForm.orderNumber} onChange={(e) => setOrderForm({ ...orderForm, orderNumber: e.target.value })} />
          <Input label="Order type" required value={orderForm.orderType} onChange={(e) => setOrderForm({ ...orderForm, orderType: e.target.value })} />
          <Input label="Order date" required type="date" value={orderForm.orderDate} onChange={(e) => setOrderForm({ ...orderForm, orderDate: e.target.value })} />
          <Input label="Order title" required value={orderForm.title} onChange={(e) => setOrderForm({ ...orderForm, title: e.target.value })} />
        </div>
        <Textarea className="mt-4" label="Summary" required value={orderForm.summary} onChange={(e) => setOrderForm({ ...orderForm, summary: e.target.value })} />
        <div className="mt-5 flex justify-end"><Button disabled={addOrder.isPending || !orderForm.title || !orderForm.summary} onClick={() => addOrder.mutate()}>{addOrder.isPending ? 'Saving...' : 'Record order'}</Button></div>
      </Modal>

      <Modal open={Boolean(whatsappOpen)} title="Hearing invitation via WhatsApp" description="V2 does not use the WhatsApp API. Use the prepared message with WhatsApp Web or the approved external script." onClose={() => setWhatsappOpen(null)} size="lg">
        {whatsapp.isLoading ? <LoadingScreen /> : whatsapp.error ? <ErrorState error={whatsapp.error} retry={() => whatsapp.refetch()} /> : whatsapp.data ? <div><div className="rounded-[var(--radius)] bg-surface-muted p-4 whitespace-pre-wrap text-sm text-text">{whatsapp.data.message}</div><p className="mt-3 text-xs text-text-muted">Recipient: {whatsapp.data.recipientMobile}</p><div className="mt-5 flex flex-wrap justify-end gap-2"><Button variant="secondary" onClick={() => navigator.clipboard?.writeText(whatsapp.data!.message)}>Copy message</Button><a className="inline-flex min-h-10 items-center justify-center gap-2 rounded-[var(--radius)] bg-primary px-4 py-2 text-sm font-semibold text-primary-foreground" href={whatsapp.data.whatsappUrl} target="_blank" rel="noreferrer"><MessageCircle size={16} /> Open WhatsApp</a></div></div> : null}
      </Modal>

      <Modal open={editOpen} title="Edit case" description="Update case details without bypassing the existing access rules." onClose={() => setEditOpen(false)} size="lg">
        <div className="grid gap-4 md:grid-cols-2"><Input label="Title" required value={caseForm.title} onChange={(e) => setCaseForm({ ...caseForm, title: e.target.value })} /><Input label="Case type" required value={caseForm.caseType} onChange={(e) => setCaseForm({ ...caseForm, caseType: e.target.value })} /><Input label="Court / forum" value={caseForm.courtName} onChange={(e) => setCaseForm({ ...caseForm, courtName: e.target.value })} /><Input label="Filing date" type="date" value={caseForm.filingDate} onChange={(e) => setCaseForm({ ...caseForm, filingDate: e.target.value })} /><Input label="Petitioner" value={caseForm.petitioner} onChange={(e) => setCaseForm({ ...caseForm, petitioner: e.target.value })} /><Input label="Respondent" value={caseForm.respondent} onChange={(e) => setCaseForm({ ...caseForm, respondent: e.target.value })} /><Input label="Contact mobile" value={caseForm.contactMobile} onChange={(e) => setCaseForm({ ...caseForm, contactMobile: e.target.value })} /><Select label="Status" value={caseForm.status} onChange={(e) => setCaseForm({ ...caseForm, status: e.target.value })}><option value="OPEN">Open</option><option value="ACTIVE">Active</option><option value="DISPOSED">Disposed</option><option value="CLOSED">Closed</option></Select></div>
        <Textarea className="mt-4" label="Description" required value={caseForm.description} onChange={(e) => setCaseForm({ ...caseForm, description: e.target.value })} />
        {updateCase.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{updateCase.error instanceof Error ? updateCase.error.message : 'Case update failed.'}</p>}
        <div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setEditOpen(false)}>Cancel</Button><Button disabled={updateCase.isPending || caseForm.description.length < 10} onClick={() => updateCase.mutate()}>{updateCase.isPending ? 'Saving...' : 'Save changes'}</Button></div>
      </Modal>
    </>
  );
}
