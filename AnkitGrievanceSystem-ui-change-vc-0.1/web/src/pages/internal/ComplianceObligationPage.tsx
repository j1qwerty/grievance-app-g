import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, FileText, Siren } from 'lucide-react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, ComplianceObligationDetail } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { formatDate } from '../../utils/format';

export function ComplianceObligationPage() {
  const { id = '' } = useParams();
  const { can } = useAuth();
  const nav = useNavigate();
  const client = useQueryClient();
  const [atrOpen, setAtrOpen] = useState(false);
  const [atrResult, setAtrResult] = useState('PARTIAL');
  const [atrText, setAtrText] = useState('');
  const [reason, setReason] = useState('');
  const [reviewStatus, setReviewStatus] = useState('UNDER_REVIEW');
  const [reviewNote, setReviewNote] = useState('');
  const [closeOpen, setCloseOpen] = useState(false);
  const [closeNote, setCloseNote] = useState('');
  const [editDue, setEditDue] = useState('');
  const [editPriority, setEditPriority] = useState('NORMAL');
  const [editOpen, setEditOpen] = useState(false);
  const detail = useQuery({ queryKey: ['compliance-obligation', id], queryFn: () => api.get<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.detail(id)).then(unwrap), enabled: Boolean(id) });
  const refresh = () => {
    client.invalidateQueries({ queryKey: ['compliance-obligation', id] });
    client.invalidateQueries({ queryKey: ['compliance-obligations'] });
    client.invalidateQueries({ queryKey: ['compliance-dashboard'] });
  };
  const submitAtr = useMutation({
    mutationFn: () => api.post<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.atrs(id), { complianceResult: atrResult, reportText: atrText }).then(unwrap),
    onSuccess: () => { setAtrOpen(false); setAtrText(''); refresh(); },
  });
  const reviewAtr = useMutation({
    mutationFn: ({ atrId, status }: { atrId: string; status: string }) => api.patch<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.reviewAtr(atrId), { status, reviewerNote: reviewNote || undefined }).then(unwrap),
    onSuccess: () => { setReviewNote(''); refresh(); },
  });
  const escalate = useMutation({
    mutationFn: (escalationReason: string) => api.post<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.escalate(id), { reason: escalationReason }).then(unwrap),
    onSuccess: () => refresh(),
  });
  const contempt = useMutation({
    mutationFn: () => api.post<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.contemptReview(id), { status: reviewStatus, reason }).then(unwrap),
    onSuccess: () => { setReason(''); refresh(); },
  });
  const close = useMutation({
    mutationFn: () => api.post<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.close(id), { note: closeNote }).then(unwrap),
    onSuccess: () => { setCloseOpen(false); setCloseNote(''); refresh(); },
  });
  const update = useMutation({
    mutationFn: () => api.patch<ApiResponse<ComplianceObligationDetail>>(endpoints.compliance.detail(id), { dueDate: editDue ? new Date(editDue).toISOString() : undefined, priority: editPriority }).then(unwrap),
    onSuccess: () => { setEditOpen(false); refresh(); },
  });
  if (detail.isLoading) return <LoadingScreen />;
  if (detail.error) return <ErrorState error={detail.error} retry={() => detail.refetch()} />;
  const data = detail.data;
  if (!data) return <EmptyState title="Compliance obligation unavailable" description="The obligation may have been removed or is outside your permitted scope." />;
  const o = data.obligation;
  const canReviewAtr = can('COMPLIANCE_ATR_REVIEW');
  const canContemptReview = can('COMPLIANCE_CONTEMPT_REVIEW');
  const terminal = ['COMPLIED','CLOSED','CANCELLED'].includes(o.status);

  return (
    <>
      <PageHeader title={o.complianceNumber} description={o.title} actions={<Button variant="secondary" onClick={() => nav('/department/compliance')}><ArrowLeft size={16} />Back to compliance</Button>} />
      <div className="grid gap-5 xl:grid-cols-[1.4fr_1fr]">
        <Card>
          <div className="flex flex-wrap items-center gap-2"><StatusBadge status={o.status} /><StatusBadge status={o.priority} /><StatusBadge status={o.sourceType} />{Boolean(o.contemptCandidate) && <StatusBadge status={o.contemptReviewStatus} />}</div>
          <p className="mt-4 text-sm text-text-muted">{o.caseNumber} · {o.caseTitle} · {o.jurisdictionName}</p>
          <h2 className="mt-4 font-semibold text-text">Required action</h2><p className="mt-1 whitespace-pre-line text-sm leading-6 text-text-muted">{o.description}</p>
          <div className="mt-5 grid gap-3 sm:grid-cols-2"><div><div className="text-xs text-text-muted">Obligated party</div><div className="mt-1 font-medium text-text">{o.obligatedPartyName}</div></div><div><div className="text-xs text-text-muted">Due date</div><div className="mt-1 font-medium text-text">{formatDate(o.dueDate)}</div></div><div><div className="text-xs text-text-muted">Responsible authority</div><div className="mt-1 font-medium text-text">{o.responsibleAuthority || 'Not specified'}</div></div><div><div className="text-xs text-text-muted">Escalation level</div><div className="mt-1 font-medium text-text">{o.escalationLevel}</div></div></div>
          {Boolean(o.isRepeatDefaulter) && <p className="mt-4 rounded-[var(--radius)] bg-warning-soft p-3 text-sm text-warning">Repeat-defaulter indicator: {o.repeatDefaulterCount} prior defaulted obligation(s) recorded for this party.</p>}
          {Boolean(o.isCritical) && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">Critical flag. Review the underlying record and due date before deciding next steps.</p>}
          {Boolean(o.contemptCandidate) && <p className="mt-3 rounded-[var(--radius)] bg-warning-soft p-3 text-sm text-warning">Contempt candidate only. This automated indicator is not a legal finding or confirmation of contempt.</p>}
          <div className="mt-5 flex flex-wrap gap-2">
            {can('COMPLIANCE_MANAGE') && !terminal && <Button variant="secondary" onClick={() => { setEditDue(o.dueDate.slice(0,16)); setEditPriority(o.priority); setEditOpen(true); }}>Edit due date / priority</Button>}
            {can('COMPLIANCE_ATR_SUBMIT') && !terminal && <Button onClick={() => setAtrOpen(true)}><FileText size={16} />Submit ATR</Button>}
            {can('COMPLIANCE_ESCALATE') && !terminal && <Button variant="secondary" onClick={() => escalate.mutate('Manual escalation requested by an authorized officer.')}><Siren size={16} />Escalate</Button>}
            {can('COMPLIANCE_MANAGE') && !terminal && <Button variant="danger" onClick={() => setCloseOpen(true)}>Close obligation</Button>}
          </div>
          {escalate.error && <p className="mt-3 text-sm text-danger">{escalate.error instanceof Error ? escalate.error.message : 'Unable to escalate obligation.'}</p>}
          {canContemptReview && Boolean(o.contemptCandidate) && !['CONFIRMED','DISMISSED'].includes(o.contemptReviewStatus) && <div className="mt-4 rounded-[var(--radius)] border border-border p-4"><h3 className="font-semibold text-text">Authorized contempt review</h3><p className="mt-1 text-xs text-text-muted">The system only identifies candidates. This decision belongs to an authorized reviewer.</p><div className="mt-3 grid gap-3 sm:grid-cols-[220px_1fr]"><Select label="Decision" value={reviewStatus} onChange={(e) => setReviewStatus(e.target.value)}><option value="UNDER_REVIEW">Under review</option><option value="CONFIRMED">Confirm after legal review</option><option value="DISMISSED">Dismiss candidate</option></Select><Input label="Reason" value={reason} onChange={(e) => setReason(e.target.value)} /></div><div className="mt-3 flex justify-end"><Button disabled={contempt.isPending || reason.trim().length<3} onClick={() => contempt.mutate()}>Record review</Button></div>{contempt.error && <p className="mt-2 text-sm text-danger">{contempt.error instanceof Error ? contempt.error.message : 'Unable to record review.'}</p>}</div>}
          {canReviewAtr && data.actionTakenReports.filter((a) => a.status === 'SUBMITTED').map((a) => <div key={a.id} className="mt-4 rounded-[var(--radius)] border border-border p-3"><div className="font-medium text-text">{a.reportNumber} · {a.complianceResult}</div><p className="mt-1 text-sm text-text-muted">{a.reportText}</p><Input label="Reviewer note" value={reviewNote} onChange={(e) => setReviewNote(e.target.value)} /><div className="mt-3 flex flex-wrap gap-2"><Button onClick={() => reviewAtr.mutate({ atrId: a.id, status: 'ACCEPTED' })}>Accept</Button><Button variant="danger" onClick={() => reviewAtr.mutate({ atrId: a.id, status: 'REJECTED' })}>Reject</Button><Button variant="secondary" onClick={() => reviewAtr.mutate({ atrId: a.id, status: 'NEEDS_MORE_INFO' })}>Request more info</Button></div></div>)}
        </Card>
        <Card><h2 className="font-semibold text-text">Action Taken Reports</h2>{data.actionTakenReports.length===0 ? <div className="mt-4"><EmptyState title="No ATR submitted" description="Submissions and review history will appear here." /></div> : <div className="mt-3 space-y-3">{data.actionTakenReports.map((a) => <div key={a.id} className="rounded-[var(--radius)] border border-border p-3"><div className="flex flex-wrap items-center justify-between gap-2"><strong className="text-sm text-text">{a.reportNumber}</strong><StatusBadge status={a.status} /></div><p className="mt-2 text-xs text-text-muted">{a.complianceResult} · {a.submittedByName || a.submittedBy} · {formatDate(a.submittedAt)}</p><p className="mt-2 whitespace-pre-line text-sm text-text-muted">{a.reportText}</p>{a.reviewerNote && <p className="mt-2 text-sm text-text">Reviewer: {a.reviewerNote}</p>}</div>)}</div>}</Card>
      </div>
      <div className="mt-5 grid gap-5 xl:grid-cols-2">
        <Card><h2 className="font-semibold text-text">Audit timeline</h2>{data.events.length===0 ? <p className="mt-3 text-sm text-text-muted">No events recorded.</p> : <div className="mt-3 space-y-3">{data.events.map((e) => <div key={e.id} className="border-l-2 border-border pl-3"><div className="font-medium text-text">{e.eventType.replaceAll('_',' ')}</div><p className="mt-1 text-sm text-text-muted">{e.message}</p><p className="mt-1 text-xs text-text-muted">{e.actorName || 'System'} · {formatDate(e.createdAt)}</p></div>)}</div>}</Card>
        <Card><h2 className="font-semibold text-text">Reminder history</h2>{data.reminders.length===0 ? <p className="mt-3 text-sm text-text-muted">No reminders queued.</p> : <div className="mt-3 space-y-2">{data.reminders.map((r) => <div key={r.id} className="flex justify-between gap-2 rounded-[var(--radius)] border border-border p-3"><span className="text-sm text-text">{r.reminderType} · {r.reminderDay}</span><span className="text-xs text-text-muted">{r.recipientCount} recipients</span></div>)}</div>}</Card>
      </div>
      <Modal open={atrOpen} title="Submit Action Taken Report" onClose={() => setAtrOpen(false)} size="lg"><form onSubmit={(e) => { e.preventDefault(); submitAtr.mutate(); }} className="space-y-4"><Select label="Reported result" value={atrResult} onChange={(e) => setAtrResult(e.target.value)}><option value="COMPLIED">Complied</option><option value="PARTIAL">Partial compliance</option><option value="NOT_COMPLIED">Not complied</option></Select><Textarea label="Action taken and supporting facts" required rows={5} value={atrText} onChange={(e) => setAtrText(e.target.value)} />{submitAtr.error && <p className="text-sm text-danger">{submitAtr.error instanceof Error ? submitAtr.error.message : 'Unable to submit ATR.'}</p>}<div className="flex justify-end gap-2"><Button variant="secondary" type="button" onClick={() => setAtrOpen(false)}>Cancel</Button><Button type="submit" disabled={submitAtr.isPending}>{submitAtr.isPending ? 'Submitting...' : 'Submit ATR'}</Button></div></form></Modal>
      <Modal open={editOpen} title="Update obligation" onClose={() => setEditOpen(false)}><form onSubmit={(e) => { e.preventDefault(); update.mutate(); }} className="space-y-4"><Input label="Due date and time" type="datetime-local" value={editDue} onChange={(e) => setEditDue(e.target.value)} required /><Select label="Priority" value={editPriority} onChange={(e) => setEditPriority(e.target.value)}><option value="NORMAL">Normal</option><option value="HIGH">High</option><option value="CRITICAL">Critical</option></Select>{update.error && <p className="text-sm text-danger">{update.error instanceof Error ? update.error.message : 'Unable to update.'}</p>}<div className="flex justify-end gap-2"><Button type="button" variant="secondary" onClick={() => setEditOpen(false)}>Cancel</Button><Button type="submit" disabled={update.isPending}>Save</Button></div></form></Modal>
      <Modal open={closeOpen} title="Close obligation" description="Enter an audit note explaining why this obligation is being closed." onClose={() => setCloseOpen(false)}><form onSubmit={(e) => { e.preventDefault(); close.mutate(); }} className="space-y-4"><Textarea label="Closure note" required value={closeNote} onChange={(e) => setCloseNote(e.target.value)} rows={4} />{close.error && <p className="text-sm text-danger">{close.error instanceof Error ? close.error.message : 'Unable to close obligation.'}</p>}<div className="flex justify-end gap-2"><Button type="button" variant="secondary" onClick={() => setCloseOpen(false)}>Cancel</Button><Button type="submit" variant="danger" disabled={close.isPending}>Close obligation</Button></div></form></Modal>
    </>
  );
}
