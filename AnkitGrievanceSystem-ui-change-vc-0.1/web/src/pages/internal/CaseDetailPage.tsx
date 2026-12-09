import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, ClipboardCheck, FileText, History, Info, MessageSquarePlus, MoveRight, Paperclip, RefreshCcw, ShieldAlert, Siren, Trash2, Upload, UserPlus } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseDetail } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Timeline } from '../../components/Timeline';
import { CaseFileMovementsPanel } from '../../components/CaseFileMovementsPanel';
import { Button, Card, ErrorState, HelpButton, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
import { formatDate, formatDateOnly, slaState, text } from '../../utils/format';
type Action = 'assign' | 'status' | 'remark' | 'transfer' | 'requestTransfer' | 'decideTransfer' | 'escalate' | 'resolve' | 'review' | 'close' | 'document' | null;
export function CaseDetailPage() {
  const { caseReferenceId: id = '' } = useParams();
  const { can, session } = useAuth();
  const qc = useQueryClient();
  const lookups = useLookups();
  const [action, setAction] = useState<Action>(null);
  const [tab, setTab] = useState<'overview' | 'timeline' | 'documents' | 'transfers' | 'escalations' | 'fileMovement'>('overview');
  const [data, setData] = useState<Record<string, any>>({
    status: 'IN_PROGRESS',
    remarkType: 'INTERNAL',
    visibility: 'INTERNAL',
    decision: 'APPROVE',
    sendForReview: true,
  });
  const [files, setFiles] = useState<File[]>([]);
  const [dragging, setDragging] = useState(false);
  const [fileError, setFileError] = useState<string | null>(null);
  const MAX_TOTAL_SIZE = (Number(import.meta.env.VITE_MAX_UPLOAD_SIZE) || 50) * 1024 * 1024;
  const MAX_TOTAL_SIZE_MB = Math.round(MAX_TOTAL_SIZE / 1024 / 1024);
  const addFiles = (newFiles: FileList | null) => {
    if (!newFiles) return;
    const incoming = Array.from(newFiles);
    const combined = [...files, ...incoming];
    const total = combined.reduce((s, f) => s + f.size, 0);
    if (total > MAX_TOTAL_SIZE) {
      setFileError(`Total file size exceeds the ${MAX_TOTAL_SIZE_MB} MB limit (current: ${(total / 1024 / 1024).toFixed(1)} MB).`);
      return;
    }
    setFileError(null);
    setFiles(combined);
  };
  const removeFile = (index: number) => {
    setFileError(null);
    setFiles((f) => f.filter((_, i) => i !== index));
  };
  const query = useQuery({
    queryKey: ['case', id],
    queryFn: () => api.get<ApiResponse<CaseDetail>>(endpoints.cases.detail(id)).then(unwrap),
  });
  const c = query.data;
  const pendingTransferRequest = c?.pendingTransferRequest;
  const jurisdictionId = c?.jurisdiction_id;
  const assigneeJurisdictionId = action === 'transfer' ? data.jurisdictionId || jurisdictionId : jurisdictionId;
  const needsEligibleAssignees = action === 'assign' || action === 'transfer' || action === 'escalate';
  const eligible = useQuery({
    queryKey: ['eligible-assignees', assigneeJurisdictionId],
    enabled: needsEligibleAssignees && Boolean(assigneeJurisdictionId),
    queryFn: () => api.get<ApiResponse<any[]>>(`${endpoints.admin.eligibleAssignees}${queryString({ jurisdictionId: assigneeJurisdictionId })}`).then(unwrap),
  });
  const transferAssignees = useQuery({
    queryKey: ['transfer-request-assignees', c?.id, pendingTransferRequest?.id],
    enabled: action === 'decideTransfer' && data.decision === 'APPROVE' && Boolean(c?.id && pendingTransferRequest?.id),
    queryFn: () => api.get<ApiResponse<any[]>>(endpoints.cases.transferAssignees(c!.id, pendingTransferRequest.id)).then(unwrap),
  });
  const transferRequestDesignations = useQuery({
    queryKey: ['transfer-request-designations', c?.id],
    enabled: action === 'requestTransfer' && Boolean(c?.id),
    queryFn: () => api.get<ApiResponse<any[]>>(endpoints.cases.transferRequestDesignations(c!.id)).then(unwrap),
  });
  const mutation = useMutation({
    mutationFn: async () => {
      if (!c || !action) return;
      switch (action) {
        case 'assign':
          return api.post(endpoints.cases.assign(c.id), {
            assigneeId: data.assigneeId,
            remarks: data.remarks,
          });
        case 'status':
          return api.patch(endpoints.cases.status(c.id), {
            status: data.status,
            internalMessage: data.internalMessage,
            publicMessage: data.publicMessage,
          });
        case 'remark':
          return api.post(endpoints.cases.remarks(c.id), {
            type: data.remarkType,
            message: data.message,
          });
        case 'transfer':
          return api.post(endpoints.cases.transfer(c.id), {
            jurisdictionId: data.jurisdictionId,
            categoryId: data.categoryId,
            assigneeId: data.assigneeId || null,
            targetDesignationId: data.targetDesignationId || null,
            reason: data.reason,
            publicMessage: data.publicMessage,
          });
        case 'requestTransfer':
          return api.post(endpoints.cases.requestTransfer(c.id), {
            jurisdictionId: data.jurisdictionId,
            categoryId: data.categoryId,
            targetDesignationId: data.targetDesignationId || null,
            reason: data.reason,
          });
        case 'decideTransfer':
          if (!pendingTransferRequest) return;
          return api.post(endpoints.cases.decideTransfer(c.id, pendingTransferRequest.id), {
            decision: data.decision,
            assigneeId: data.decision === 'APPROVE' ? data.assigneeId || null : null,
            decisionReason: data.decisionReason || null,
            publicMessage: data.decision === 'APPROVE' ? data.publicMessage || null : null,
          });
        case 'escalate':
          return api.post(endpoints.cases.escalate(c.id), {
            targetUserId: data.targetUserId || null,
            reason: data.reason,
            publicMessage: data.publicMessage,
          });
        case 'resolve':
          return api.post(endpoints.cases.resolve(c.id), {
            resolutionSummary: data.resolutionSummary,
            publicMessage: data.publicMessage,
            sendForReview: Boolean(data.sendForReview),
          });
        case 'review':
          return api.post(endpoints.cases.review(c.id), {
            decision: data.decision,
            remarks: data.remarks,
            publicMessage: data.publicMessage,
          });
        case 'close':
          return api.post(endpoints.cases.close(c.id), {
            closureSummary: data.closureSummary,
            publicMessage: data.publicMessage,
          });
        case 'document': {
          if (!files.length) throw new Error('Select at least one file.');
          for (const f of files) {
            const fd = new FormData();
            fd.append('visibility', data.visibility ?? 'INTERNAL');
            fd.append('documentType', data.documentType ?? 'SUPPORTING');
            fd.append('file', f);
            await api.post(endpoints.cases.documents(c.id), fd);
          }
          return;
        }
      }
    },
    onSuccess: () => {
      setAction(null);
      setData({
        status: 'IN_PROGRESS',
        remarkType: 'INTERNAL',
        visibility: 'INTERNAL',
        decision: 'APPROVE',
        sendForReview: true,
      });
      setFiles([]);
      void qc.invalidateQueries({ queryKey: ['case', id] });
      void qc.invalidateQueries({ queryKey: ['cases'] });
      void qc.invalidateQueries({ queryKey: ['notifications'] });
      void qc.invalidateQueries({ queryKey: ['notification-unread'] });
    },
  });
  const acknowledgeMutation = useMutation({
    mutationFn: () => api.post(endpoints.cases.acknowledgeCitizenUpdate(id)),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['case', id] });
    },
  });
  const citizenFields = useMemo(
    () =>
      c
        ? [
            ['Reference', c.reference_no],
            ['Requester', c.requester_name],
            ['Mobile', c.requester_mobile],
            ['Email', c.requester_email],
            ['Address', c.requester_address],
            ['Submitted', formatDate(c.created_at)],
          ]
        : [],
    [c],
  );
  const internalFields = useMemo(
    () =>
      c
        ? [
            ['Status', c.status],
            ['Jurisdiction', c.jurisdiction_name],
            ['Service category', c.category_name],
            ['Priority', c.priority_name],
            ['Current assignee', c.assignee_name],
            ['Responsible designation', c.designation_name],
            ['Incident date', (c.incident_date ?? c.incidentDate) ? formatDateOnly(c.incident_date ?? c.incidentDate) : undefined],
            ['Incident location', c.location],
            ['Expected resolution', formatDate(c.sla_due_at)],
            ['SLA breached', formatDate(c.sla_breached_at)],
            ['Escalation level', c.escalation_level],
            ['Resolved', formatDate(c.resolved_at)],
            ['Reviewed', formatDate(c.reviewed_at)],
            ['Closed', formatDate(c.closed_at)],
          ]
        : [],
    [c],
  );
  if (query.isLoading) return <LoadingScreen />;
  if (query.error || !c) return <ErrorState error={query.error} />;
  const sla = slaState(c.sla_due_at, c.status);
  const active = !['CLOSED', 'REJECTED'].includes(c.status);
  const canRequestTransfer = !['RESOLVED', 'UNDER_REVIEW', 'CLOSED', 'REJECTED'].includes(c.status);
  const open = (next: Action, defaults: Record<string, any> = {}) => {
    setData({
      status: 'IN_PROGRESS',
      remarkType: 'INTERNAL',
      visibility: 'INTERNAL',
      decision: 'APPROVE',
      sendForReview: true,
      ...defaults,
    });
    setAction(next);
  };
  return (
    <>
      <Link to="/department/cases" className="mb-4 inline-flex items-center gap-2 text-sm font-semibold text-primary">
        <ArrowLeft size={16} />
        Back to cases
      </Link>
      <PageHeader
        title={c.title}
        description={`Reference ${c.reference_no} | ${c.jurisdiction_name} | ${c.category_name}`}
        helpKey="case.sla"
        actions={
          <div className="flex flex-wrap gap-2">
            <StatusBadge status={c.status} />
            <span
              className={`rounded-full px-3 py-1 text-xs font-bold ${sla.kind === 'danger' ? 'bg-danger-soft text-danger' : sla.kind === 'warning' ? 'bg-warning-soft text-warning' : sla.kind === 'success' ? 'bg-success-soft text-success' : 'bg-info-soft text-info'}`}
            >
              {sla.label}
            </span>
          </div>
        }
      />
      {c.hasUnreadCitizenUpdate && (
        <Card className="mb-6 flex flex-wrap items-center justify-between gap-3 border-info bg-info-soft">
          <div className="flex items-start gap-3">
            <Info className="mt-0.5 shrink-0 text-info" size={18} />
            <div>
              <p className="flex items-center gap-1 font-semibold text-info">
                The citizen updated this grievance
                <HelpButton helpKey="case.acknowledge" />
              </p>
              <p className="mt-1 text-sm text-text-muted">Acknowledge the update to clear this notice. The action is recorded in the timeline.</p>
            </div>
          </div>
          <Button variant="secondary" onClick={() => acknowledgeMutation.mutate()} disabled={acknowledgeMutation.isPending}>
            <CheckCircle2 size={16} />
            {acknowledgeMutation.isPending ? 'Acknowledging...' : 'Mark as acknowledged'}
          </Button>
        </Card>
      )}
      {pendingTransferRequest && (
        <Card className="mb-6 flex flex-wrap items-center justify-between gap-3 border-warning bg-warning-soft">
          <div className="flex min-w-0 flex-1 items-start gap-3">
            <MoveRight className="mt-0.5 shrink-0 text-warning" size={18} />
            <div className="min-w-0 flex-1">
              <p className="font-semibold text-text">Transfer request awaiting approval</p>
              <p className="mt-1 text-sm text-text-muted">
                Requested by {pendingTransferRequest.requested_by_name} for {pendingTransferRequest.requested_to_jurisdiction_name} / {pendingTransferRequest.requested_to_category_name}
                {pendingTransferRequest.requested_target_designation_name ? ` / ${pendingTransferRequest.requested_target_designation_name}` : ''}.
              </p>
              <p className="mt-1 text-sm text-text-muted">
                Sent to {pendingTransferRequest.approver_name}
                {pendingTransferRequest.approver_designation_name ? ` (${pendingTransferRequest.approver_designation_name})` : ''}.
              </p>
              <div className="mt-3 rounded-[var(--radius)] border border-warning/40 bg-surface/70 p-3">
                <p className="text-xs font-semibold uppercase tracking-wide text-warning">Transfer request reason</p>
                <p className="mt-1 whitespace-pre-wrap break-words text-sm leading-6 text-text">{pendingTransferRequest.request_reason}</p>
              </div>
            </div>
          </div>
          {can('CASE_TRANSFER_DECIDE') && pendingTransferRequest.approver_id === session?.user.id && (
            <Button onClick={() => open('decideTransfer')}>
              <ClipboardCheck size={16} />
              Decide transfer
            </Button>
          )}
        </Card>
      )}
      <Card className="mb-6">
        <div className="flex flex-wrap gap-2">
          {((!c.current_assignee_id && can('CASE_ASSIGN')) || (c.current_assignee_id && can('CASE_REASSIGN'))) && active && (
            <Button variant="secondary" onClick={() => open('assign')}>
              <UserPlus size={16} />
              {c.current_assignee_id ? 'Reassign' : 'Assign'}
            </Button>
          )}
          {can('CASE_UPDATE_STATUS') && active && (
            <Button variant="secondary" onClick={() => open('status')}>
              <RefreshCcw size={16} />
              Update status
            </Button>
          )}
          {can('CASE_ADD_INTERNAL_REMARK') && (
            <Button variant="secondary" onClick={() => open('remark')}>
              <MessageSquarePlus size={16} />
              Add remark
            </Button>
          )}
          {can('CASE_TRANSFER_REQUEST') && c.current_assignee_id === session?.user.id && canRequestTransfer && !pendingTransferRequest && (
            <Button
              variant="secondary"
              onClick={() =>
                open('requestTransfer', {
                  jurisdictionId: c.jurisdiction_id,
                  categoryId: c.category_id,
                })
              }
            >
              <MoveRight size={16} />
              Request transfer
            </Button>
          )}
          {can('CASE_TRANSFER') && active && (
            <Button
              variant="secondary"
              onClick={() =>
                open('transfer', {
                  jurisdictionId: c.jurisdiction_id,
                  categoryId: c.category_id,
                  publicMessage: 'Complaint transferred to the concerned jurisdiction or service category for necessary action.',
                })
              }
            >
              <MoveRight size={16} />
              Transfer
            </Button>
          )}
          {can('CASE_ESCALATE_MANUAL') && !['RESOLVED', 'CLOSED', 'REJECTED'].includes(c.status) && (
            <Button
              variant="secondary"
              onClick={() =>
                open('escalate', {
                  publicMessage: 'Your grievance has been escalated to a higher authority for further action.',
                })
              }
            >
              <Siren size={16} />
              Escalate
            </Button>
          )}
          {can('CASE_RESOLVE') && !['RESOLVED', 'UNDER_REVIEW', 'CLOSED', 'REJECTED'].includes(c.status) && (
            <Button
              onClick={() =>
                open('resolve', {
                  publicMessage: 'The grievance has been resolved. Please review the resolution details.',
                })
              }
            >
              <CheckCircle2 size={16} />
              Resolve
            </Button>
          )}
          {can('CASE_REVIEW') && c.status === 'UNDER_REVIEW' && (
            <Button onClick={() => open('review')}>
              <ShieldAlert size={16} />
              Review
            </Button>
          )}
          {can('CASE_CLOSE') && c.status === 'RESOLVED' && (
            <Button
              onClick={() =>
                open('close', {
                  publicMessage: 'The grievance has been closed after resolution review.',
                })
              }
            >
              <CheckCircle2 size={16} />
              Close
            </Button>
          )}
          {can('CASE_UPLOAD_DOCUMENT') && (
            <Button variant="secondary" onClick={() => open('document')}>
              <Paperclip size={16} />
              Upload document
            </Button>
          )}
        </div>
      </Card>
      <div className="mb-5 flex gap-1 overflow-x-auto rounded-[var(--radius)] border border-border bg-surface p-1">
        {(
          [
            ['overview', 'Overview'],
            ['timeline', 'Full timeline'],
            ['documents', 'Documents'],
            ['transfers', 'Transfers'],
            ['escalations', 'Escalations'],
            ...(can('FILE_MOVEMENT_VIEW') ? ([['fileMovement', 'File movement']] as const) : []),
          ] as const
        ).map(([key, label]) => (
          <button
            key={key}
            onClick={() => setTab(key)}
            className={`whitespace-nowrap rounded-[var(--radius)] px-4 py-2 text-sm font-semibold ${tab === key ? 'bg-secondary text-secondary-foreground' : 'text-text-muted hover:bg-surface-muted'}`}
          >
            {label}
          </button>
        ))}
      </div>
      {tab === 'overview' && (
        <div className="grid gap-6 lg:grid-cols-[1fr_480px]">
          <div className="space-y-6">
            <Card>
              <h2 className="text-lg font-bold text-text">Grievance description</h2>
              <p className="mt-3 whitespace-pre-wrap text-sm leading-7 text-text-muted">{c.description}</p>
            </Card>
            {c.resolution_summary && (
              <Card className="border-success">
                <h2 className="font-bold text-success">Resolution summary</h2>
                <p className="mt-2 text-sm leading-6 text-text">{c.resolution_summary}</p>
              </Card>
            )}
            {c.closure_summary && (
              <Card>
                <h2 className="font-bold text-text">Closure summary</h2>
                <p className="mt-2 text-sm leading-6 text-text">{c.closure_summary}</p>
              </Card>
            )}

            <Card>
              <h2 className="font-bold text-text">Case details</h2>
              <dl className="mt-4 grid gap-x-6 gap-y-4 sm:grid-cols-2">
                {internalFields.map(([k, v]) => (
                  <div key={String(k)}>
                    <dt className="text-xs font-semibold uppercase tracking-wide text-text-muted">{k}</dt>
                    <dd className="mt-1 text-sm font-medium text-text">{text(v)}</dd>
                  </div>
                ))}
              </dl>
            </Card>

            <Card>
              <h2 className="font-bold text-text">Citizen details</h2>
              <dl className="mt-4 space-y-4">
                {citizenFields.map(([k, v]) => (
                  <div key={String(k)}>
                    <dt className="text-xs font-semibold uppercase tracking-wide text-text-muted">{k}</dt>
                    <dd className="mt-1 text-sm font-medium text-text">{text(v)}</dd>
                  </div>
                ))}
              </dl>
            </Card>
          </div>
          <div className="space-y-6">
            <Card>
              <h2 className="font-bold text-text">Remarks</h2>
              <div className="mt-4 space-y-3">
                {c.remarks?.length ? (
                  c.remarks.map((r: any) => {
                    const isInternal = String(r.remark_type).toUpperCase() === 'INTERNAL';
                    return (
                      <div key={r.id} className={`rounded-[var(--radius)] p-4 ${isInternal ? ' bg-info-soft' : 'bg-surface-muted'}`}>
                        <div className="flex items-center justify-between gap-3">
                          <StatusBadge status={r.remark_type} />
                          <span className="text-xs text-text-muted">{formatDate(r.created_at)}</span>
                        </div>
                        <p className="mt-2 whitespace-pre-wrap text-sm leading-6 text-text">{r.message}</p>
                        <p className="mt-2 text-xs text-text-muted">By {r.internal_actor_name ?? r.public_actor_name ?? 'System'}</p>
                      </div>
                    );
                  })
                ) : (
                  <p className="text-sm text-text-muted">No remarks added yet.</p>
                )}
              </div>
            </Card>
          </div>
        </div>
      )}
      {tab === 'timeline' && (
        <Card>
          <div className="flex items-center gap-2">
            <History className="text-primary" />
            <h2 className="text-lg font-bold text-text">Internal timeline</h2>
          </div>
          <p className="mt-1 text-sm text-text-muted">Includes assignment, status, transfer, escalation, remarks, and document events.</p>
          <div className="mt-6">
            <Timeline items={c.history} internal />
          </div>
        </Card>
      )}
      {tab === 'documents' && (
        <Card>
          <div className="flex items-center gap-2">
            <FileText className="text-primary" />
            <h2 className="text-lg font-bold text-text">Documents</h2>
          </div>
          <div className="mt-4 space-y-3">
            {c.documents?.length ? (
              c.documents.map((d: any) => (
                <div key={d.id} className="flex flex-col gap-3 rounded-[var(--radius)] bg-surface-muted p-4 sm:flex-row sm:items-center sm:justify-between">
                  <div>
                    <strong className="text-sm text-text">{d.originalName}</strong>
                    <p className="mt-1 text-xs text-text-muted">
                      {d.documentType} | {d.visibility} | {Math.ceil((d.sizeBytes ?? 0) / 1024)} KB | {d.scanStatus}
                    </p>
                  </div>
                  {can('CASE_DOWNLOAD_DOCUMENT') && (
                    <Button variant="secondary" onClick={() => api.download(endpoints.cases.download(c.id, d.id), d.originalName)}>
                      Download
                    </Button>
                  )}
                </div>
              ))
            ) : (
              <p className="text-sm text-text-muted">No approved documents available.</p>
            )}
          </div>
        </Card>
      )}
      {tab === 'transfers' && (
        <Card>
          <h2 className="text-lg font-bold text-text">Transfer requests</h2>
          <div className="mt-4 space-y-4">
            {c.transferRequests?.length ? (
              c.transferRequests.map((request: any) => (
                <div key={request.id} className="rounded-[var(--radius)] border border-border bg-surface-muted p-4">
                  <div className="flex justify-between gap-3">
                    <StatusBadge status={request.status} />
                    <span className="text-xs text-text-muted">{formatDate(request.requested_at)}</span>
                  </div>
                  <p className="mt-3 text-sm text-text">{request.request_reason}</p>
                  <p className="mt-2 text-xs text-text-muted">
                    Requested by {request.requested_by_name} for {request.requested_to_jurisdiction_name} / {request.requested_to_category_name}
                    {request.requested_target_designation_name ? ` / ${request.requested_target_designation_name}` : ''}
                  </p>
                  <p className="mt-2 text-xs text-text-muted">
                    Approval sent to {request.approver_name}
                    {request.approver_designation_name ? ` (${request.approver_designation_name})` : ''}
                  </p>
                  {request.selected_assignee_name && <p className="mt-2 text-sm text-text">Receiving officer: {request.selected_assignee_name}</p>}
                  {request.decision_reason && <p className="mt-2 text-sm text-warning">Manager reason/remarks: {request.decision_reason}</p>}
                  {request.public_message && <p className="mt-2 text-sm text-info">Public remark: {request.public_message}</p>}
                </div>
              ))
            ) : (
              <p className="text-sm text-text-muted">No transfer request has been recorded.</p>
            )}
          </div>
          <h2 className="mt-8 text-lg font-bold text-text">Completed transfers</h2>
          <div className="mt-4 space-y-4">
            {c.transfers?.length ? (
              c.transfers.map((t: any) => (
                <div key={t.id} className="rounded-[var(--radius)] border border-border bg-surface-muted p-4">
                  <div className="flex justify-between gap-3">
                    <StatusBadge status="TRANSFERRED" />
                    <span className="text-xs text-text-muted">{formatDate(t.transferred_at)}</span>
                  </div>
                  <p className="mt-3 text-sm text-text">{t.reason}</p>
                  <p className="mt-2 text-xs text-text-muted">
                    {t.from_jurisdiction_id} → {t.to_jurisdiction_id} | {t.from_category_id} → {t.to_category_id}
                  </p>
                  <p className="mt-2 text-sm text-info">Public: {t.public_message}</p>
                </div>
              ))
            ) : (
              <p className="text-sm text-text-muted">No transfer has been recorded.</p>
            )}
          </div>
        </Card>
      )}
      {tab === 'escalations' && (
        <Card>
          <h2 className="text-lg font-bold text-text">Escalation history</h2>
          <div className="mt-4 space-y-4">
            {c.escalations?.length ? (
              c.escalations.map((e: any) => (
                <div key={e.id} className="rounded-[var(--radius)] border border-border bg-warning-soft p-4">
                  <div className="flex justify-between gap-3">
                    <StatusBadge status={e.escalation_type} />
                    <span className="text-xs text-warning">{formatDate(e.escalated_at)}</span>
                  </div>
                  <p className="mt-3 text-sm text-text">
                    Level {e.previous_level} → {e.new_level}: {e.reason}
                  </p>
                  <p className="mt-2 text-sm text-warning">Public: {e.public_message}</p>
                </div>
              ))
            ) : (
              <p className="text-sm text-text-muted">No escalation has been recorded.</p>
            )}
          </div>
        </Card>
      )}
      {tab === 'fileMovement' && can('FILE_MOVEMENT_VIEW') && (
        <CaseFileMovementsPanel grievanceId={c.id} referenceNo={c.reference_no} />
      )}
      <Modal
        open={action === 'assign'}
        title={c.current_assignee_id ? 'Reassign grievance' : 'Assign grievance'}
        description="Only active users in the selected jurisdiction are listed, together with current workload."
        onClose={() => setAction(null)}
      >
        <Select label="Assignee" required value={data.assigneeId ?? ''} onChange={(e) => setData({ ...data, assigneeId: e.target.value })}>
          <option value="">Select assignee</option>
          {eligible.data?.map((u: any) => (
            <option key={u.id} value={u.id}>
              {u.fullName} - {u.designationName} ({u.openWorkload} open)
            </option>
          ))}
        </Select>
        <Textarea className="mt-4" label="Assignment remarks" value={data.remarks ?? ''} onChange={(e) => setData({ ...data, remarks: e.target.value })} />
        <ModalActions mutation={mutation} disabled={!data.assigneeId} />
      </Modal>
      <Modal open={action === 'status'} title="Update grievance status" description="Only valid workflow transitions are accepted by the backend." onClose={() => setAction(null)}>
        <Select label="New status" required value={data.status ?? ''} onChange={(e) => setData({ ...data, status: e.target.value })}>
          <option value="IN_PROGRESS">In progress</option>
          <option value="MORE_INFO_REQUIRED">More information required</option>
          <option value="REJECTED">Rejected</option>
        </Select>
        <Textarea className="mt-4" label="Internal explanation" required value={data.internalMessage ?? ''} onChange={(e) => setData({ ...data, internalMessage: e.target.value })} />
        <Textarea className="mt-4" label="Public update" required value={data.publicMessage ?? ''} onChange={(e) => setData({ ...data, publicMessage: e.target.value })} />
        <ModalActions mutation={mutation} disabled={!data.internalMessage || !data.publicMessage} />
      </Modal>
      <Modal
        open={action === 'remark'}
        title="Add remark"
        description="Internal remarks are restricted. Public and information-request remarks appear on the citizen timeline."
        onClose={() => setAction(null)}
      >
        <Select label="Remark type" value={data.remarkType} onChange={(e) => setData({ ...data, remarkType: e.target.value })}>
          <option value="INTERNAL">Internal only</option>
          {can('CASE_ADD_PUBLIC_REMARK') && (
            <>
              <option value="PUBLIC">Public update</option>
              <option value="INFORMATION_REQUEST">Request more information</option>
            </>
          )}
        </Select>
        <Textarea className="mt-4" label="Message" required value={data.message ?? ''} onChange={(e) => setData({ ...data, message: e.target.value })} />
        <ModalActions mutation={mutation} disabled={!data.message} />
      </Modal>
      <Modal
        open={action === 'requestTransfer'}
        title="Request grievance transfer"
        description="The nearest eligible higher authority will review this request and select the receiving officer. The request reason remains internal."
        onClose={() => setAction(null)}
        size="lg"
      >
        <div className="grid gap-4 md:grid-cols-2">
          <Select label="Requested jurisdiction" required helpKey="case.transfer" value={data.jurisdictionId ?? ''} onChange={(e) => setData({ ...data, jurisdictionId: e.target.value })}>
            <option value="">Select jurisdiction</option>
            {lookups.data?.jurisdictions
              ?.filter((x: any) => x.unitType !== 'STATE')
              .map((x: any) => (
                <option key={x.id} value={x.id}>
                  {x.name}
                </option>
              ))}
          </Select>
          <Select label="Requested service category" required value={data.categoryId ?? ''} onChange={(e) => setData({ ...data, categoryId: e.target.value })}>
            <option value="">Select category</option>
            {lookups.data?.categories?.map((x: any) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
          </Select>
          <Select label="Requested officer designation (optional)" value={data.targetDesignationId ?? ''} onChange={(e) => setData({ ...data, targetDesignationId: e.target.value })}>
            <option value="">{transferRequestDesignations.isLoading ? 'Loading higher designations...' : 'Approving authority may choose the designation'}</option>
            {transferRequestDesignations.data?.map((designation: any) => (
              <option key={designation.id} value={designation.id}>
                {designation.name}
              </option>
            ))}
          </Select>
        </div>
        {transferRequestDesignations.error && (
          <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
            {transferRequestDesignations.error instanceof Error ? transferRequestDesignations.error.message : 'Higher designations could not be loaded.'}
          </p>
        )}
        <Textarea className="mt-4" label="Reason for transfer request" required value={data.reason ?? ''} onChange={(e) => setData({ ...data, reason: e.target.value })} />
        <p className="mt-2 text-xs text-text-muted">This reason and the approving authority's decision are visible only to authorised internal users.</p>
        <ModalActions mutation={mutation} disabled={!data.jurisdictionId || !data.categoryId || (data.reason ?? '').trim().length < 10} />
      </Modal>
      <Modal
        open={action === 'decideTransfer'}
        title="Decide transfer request"
        description="Approve and choose the receiving officer, or reject the request with a reason. Citizens are notified only after a successful transfer."
        onClose={() => setAction(null)}
        size="lg"
      >
        {pendingTransferRequest && (
          <div className="mb-4 rounded-[var(--radius)] bg-surface-muted p-4 text-sm text-text">
            <p className="font-semibold">
              Requested destination: {pendingTransferRequest.requested_to_jurisdiction_name} / {pendingTransferRequest.requested_to_category_name}
              {pendingTransferRequest.requested_target_designation_name ? ` / ${pendingTransferRequest.requested_target_designation_name}` : ''}
            </p>
            <p className="mt-2 whitespace-pre-wrap text-text-muted">{pendingTransferRequest.request_reason}</p>
          </div>
        )}
        <Select
          label="Decision"
          value={data.decision ?? 'APPROVE'}
          onChange={(e) =>
            setData({
              ...data,
              decision: e.target.value,
              assigneeId: '',
              publicMessage: '',
            })
          }
        >
          <option value="APPROVE">Approve transfer</option>
          <option value="REJECT">Reject transfer</option>
        </Select>
        {data.decision === 'APPROVE' && (
          <>
            <Select className="mt-4" label="Receiving officer" required value={data.assigneeId ?? ''} onChange={(e) => setData({ ...data, assigneeId: e.target.value })}>
              <option value="">{transferAssignees.isLoading ? 'Loading eligible officers...' : 'Select receiving officer'}</option>
              {transferAssignees.data?.map((officer: any) => (
                <option key={officer.id} value={officer.id}>
                  {officer.fullName} - {officer.designationName} ({officer.openWorkload} open)
                </option>
              ))}
            </Select>
            {transferAssignees.error && (
              <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
                {transferAssignees.error instanceof Error ? transferAssignees.error.message : 'Eligible officers could not be loaded.'}
              </p>
            )}
            <Textarea className="mt-4" label="Manager approval remarks (optional, internal)" value={data.decisionReason ?? ''} onChange={(e) => setData({ ...data, decisionReason: e.target.value })} />
            <Textarea className="mt-4" label="Public transfer remark (optional)" value={data.publicMessage ?? ''} onChange={(e) => setData({ ...data, publicMessage: e.target.value })} />
          </>
        )}
        {data.decision === 'REJECT' && (
          <Textarea className="mt-4" label="Reason for rejection" required value={data.decisionReason ?? ''} onChange={(e) => setData({ ...data, decisionReason: e.target.value })} />
        )}
        <ModalActions mutation={mutation} disabled={data.decision === 'APPROVE' ? !data.assigneeId || Boolean(transferAssignees.error) : (data.decisionReason ?? '').trim().length < 10} />
      </Modal>
      <Modal
        open={action === 'transfer'}
        title="Transfer grievance"
        description="Transfer changes category or geographic jurisdiction. It does not reset the public SLA deadline."
        onClose={() => setAction(null)}
        size="lg"
      >
        <div className="grid gap-4 md:grid-cols-2">
          <Select
            label="Target jurisdiction"
            required
            helpKey="case.transfer"
            value={data.jurisdictionId ?? ''}
            onChange={(e) =>
              setData({
                ...data,
                jurisdictionId: e.target.value,
                assigneeId: '',
              })
            }
          >
            <option value="">Select jurisdiction</option>
            {lookups.data?.jurisdictions
              ?.filter((x: any) => x.unitType !== 'STATE')
              .map((x: any) => (
                <option key={x.id} value={x.id}>
                  {x.name}
                </option>
              ))}
          </Select>
          <Select label="Target category" required value={data.categoryId ?? ''} onChange={(e) => setData({ ...data, categoryId: e.target.value })}>
            <option value="">Select category</option>
            {lookups.data?.categories?.map((x: any) => (
              <option key={x.id} value={x.id}>
                {'— '.repeat(Math.max(0, (x.level ?? 1) - 1))}
                {x.name}
              </option>
            ))}
          </Select>
          <Select label="Specific assignee (optional)" value={data.assigneeId ?? ''} onChange={(e) => setData({ ...data, assigneeId: e.target.value })}>
            <option value="">Use routing rule</option>
            {eligible.data?.map((u: any) => (
              <option key={u.id} value={u.id}>
                {u.fullName} - {u.designationName}
              </option>
            ))}
          </Select>
        </div>
        <Textarea className="mt-4" label="Internal transfer reason" required value={data.reason ?? ''} onChange={(e) => setData({ ...data, reason: e.target.value })} />
        <Textarea className="mt-4" label="Public transfer message" required value={data.publicMessage ?? ''} onChange={(e) => setData({ ...data, publicMessage: e.target.value })} />
        <ModalActions mutation={mutation} disabled={!data.jurisdictionId || !data.categoryId || (data.reason ?? '').length < 10 || !data.publicMessage} />
      </Modal>
      <Modal
        open={action === 'escalate'}
        title="Manually escalate grievance"
        description="Without an explicit target, the system uses the current assignee’s reporting manager and then configured fallbacks."
        onClose={() => setAction(null)}
      >
        <Select label="Higher authority (optional)" helpKey="case.escalation" value={data.targetUserId ?? ''} onChange={(e) => setData({ ...data, targetUserId: e.target.value })}>
          <option value="">Use reporting hierarchy</option>
          {eligible.data?.map((u: any) => (
            <option key={u.id} value={u.id}>
              {u.fullName} - {u.designationName}
            </option>
          ))}
        </Select>
        <Textarea className="mt-4" label="Internal escalation reason" required value={data.reason ?? ''} onChange={(e) => setData({ ...data, reason: e.target.value })} />
        <Textarea className="mt-4" label="Public escalation update" required value={data.publicMessage ?? ''} onChange={(e) => setData({ ...data, publicMessage: e.target.value })} />
        <ModalActions mutation={mutation} disabled={(data.reason ?? '').length < 10 || !data.publicMessage} />
      </Modal>
      <Modal open={action === 'resolve'} title="Resolve grievance" description="Provide a complete operational summary and a clear citizen-facing resolution message." onClose={() => setAction(null)}>
        <Textarea label="Internal resolution summary" required value={data.resolutionSummary ?? ''} onChange={(e) => setData({ ...data, resolutionSummary: e.target.value })} />
        <Textarea className="mt-4" label="Public resolution message" required value={data.publicMessage ?? ''} onChange={(e) => setData({ ...data, publicMessage: e.target.value })} />
        <label className="mt-4 flex items-center gap-2 text-sm text-text">
          <input type="checkbox" checked={Boolean(data.sendForReview)} onChange={(e) => setData({ ...data, sendForReview: e.target.checked })} />
          Send for reviewer verification
        </label>
        <ModalActions mutation={mutation} disabled={(data.resolutionSummary ?? '').length < 10 || !data.publicMessage} />
      </Modal>
      <Modal open={action === 'review'} title="Review resolution" description="Approve the resolution for closure or return the grievance for further action." onClose={() => setAction(null)}>
        <Select label="Decision" value={data.decision} onChange={(e) => setData({ ...data, decision: e.target.value })}>
          <option value="APPROVE">Approve resolution</option>
          <option value="RETURN">Return for further action</option>
        </Select>
        <Textarea className="mt-4" label="Review remarks" required value={data.remarks ?? ''} onChange={(e) => setData({ ...data, remarks: e.target.value })} />
        <Textarea className="mt-4" label="Public review update (optional)" value={data.publicMessage ?? ''} onChange={(e) => setData({ ...data, publicMessage: e.target.value })} />
        <ModalActions mutation={mutation} disabled={(data.remarks ?? '').length < 5} />
      </Modal>
      <Modal open={action === 'close'} title="Close grievance" description="Closure is final unless the citizen or an authorised user reopens the grievance." onClose={() => setAction(null)}>
        <Textarea label="Internal closure summary" required value={data.closureSummary ?? ''} onChange={(e) => setData({ ...data, closureSummary: e.target.value })} />
        <Textarea className="mt-4" label="Public closure message" required value={data.publicMessage ?? ''} onChange={(e) => setData({ ...data, publicMessage: e.target.value })} />
        <ModalActions mutation={mutation} disabled={(data.closureSummary ?? '').length < 10 || !data.publicMessage} />
      </Modal>
      <Modal
        open={action === 'document'}
        title="Upload case documents"
        description={`The files are quarantined and scanned before they become available. Total size must be under ${MAX_TOTAL_SIZE_MB} MB.`}
        onClose={() => setAction(null)}
      >
        <Select label="Visibility" helpKey="documents.scan" value={data.visibility} onChange={(e) => setData({ ...data, visibility: e.target.value })}>
          <option value="INTERNAL">Internal users</option>
          <option value="PUBLIC">Citizen and internal users</option>
          <option value="CONFIDENTIAL">Confidential authorised users</option>
        </Select>
        <Input className="mt-4" label="Document type" value={data.documentType ?? 'SUPPORTING'} onChange={(e) => setData({ ...data, documentType: e.target.value })} />
        {files.length > 0 && (
          <ul className="mt-4 space-y-1">
            {files.map((f, i) => (
              <li key={i} className="flex items-center justify-between gap-3 rounded-[var(--radius)] bg-surface-muted px-3 py-1.5 text-sm">
                <span className="truncate text-text">{f.name}</span>
                <span className="shrink-0 text-xs text-text-muted">{(f.size / 1024 / 1024).toFixed(1)} MB</span>
                <button type="button" onClick={() => removeFile(i)} className="shrink-0 text-danger hover:text-danger/80">
                  <Trash2 size={14} />
                </button>
              </li>
            ))}
          </ul>
        )}
        <label
          onDragOver={(e) => {
            e.preventDefault();
            setDragging(true);
          }}
          onDragLeave={() => setDragging(false)}
          onDrop={(e) => {
            e.preventDefault();
            setDragging(false);
            addFiles(e.dataTransfer.files);
          }}
          className={`mt-4 flex cursor-pointer flex-col items-center gap-2 rounded-[var(--radius)] border-2 border-dashed p-6 text-center transition ${dragging ? 'border-primary bg-primary/5' : 'border-border-strong hover:border-primary/50'}`}
        >
          <Upload className="text-text-muted" size={28} />
          <span className="text-sm font-medium text-text">Drop files here or click to browse</span>
          <span className="text-xs text-text-muted">PDF, JPG, JPEG, PNG, DOC, or DOCX</span>
          <input
            type="file"
            multiple
            className="hidden"
            accept=".pdf,.jpg,.jpeg,.png,.doc,.docx"
            onChange={(e) => {
              addFiles(e.target.files);
              e.target.value = '';
            }}
          />
        </label>
        <div className="mt-3 flex items-center justify-between text-xs text-text-muted">
          <span>
            {files.length} file{files.length !== 1 ? 's' : ''} selected
          </span>
          <span>
            {(files.reduce((s, f) => s + f.size, 0) / 1024 / 1024).toFixed(1)} / {MAX_TOTAL_SIZE_MB} MB
          </span>
        </div>
        {fileError && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{fileError}</p>}
        <ModalActions mutation={mutation} disabled={!files.length} />
      </Modal>
    </>
  );
}
function ModalActions({ mutation, disabled }: { mutation: any; disabled: boolean }) {
  return (
    <div className="mt-5">
      <>{mutation.error && <p className="mb-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{mutation.error instanceof Error ? mutation.error.message : 'Action failed.'}</p>}</>
      <div className="flex justify-end">
        <Button onClick={() => mutation.mutate()} disabled={disabled || mutation.isPending}>
          {mutation.isPending ? 'Saving...' : 'Confirm action'}
        </Button>
      </div>
    </div>
  );
}
