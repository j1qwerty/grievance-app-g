import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CalendarDays, CheckCircle2, FileText, Gavel, RotateCcw, Trash2, Upload } from 'lucide-react';
import { useState } from 'react';
import { Link, useLocation, useParams } from 'react-router-dom';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseDetail } from '../../api/types';
import { Timeline } from '../../components/Timeline';
import { Button, Card, ErrorState, Input, LoadingScreen, Modal, PageHeader, StatusBadge, Textarea } from '../../components/ui';
import { formatDate, formatDateOnly, text } from '../../utils/format';
export function PublicCaseDetailPage() {
  const { caseReferenceId: id = '' } = useParams();
  const location = useLocation();
  const qc = useQueryClient();
  const [reopen, setReopen] = useState(false);
  const [reason, setReason] = useState('');
  const [edit, setEdit] = useState(false);
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const [dragging, setDragging] = useState(false);
  const [fileError, setFileError] = useState<string | null>(null);
  const MAX_TOTAL_SIZE = (Number(import.meta.env.VITE_MAX_UPLOAD_SIZE) || 50) * 1024 * 1024;
  const MAX_TOTAL_SIZE_MB = Math.round(MAX_TOTAL_SIZE / 1024 / 1024);
  const query = useQuery({
    queryKey: ['public-case', id],
    queryFn: () => api.get<ApiResponse<CaseDetail>>(endpoints.publicCases.detail(id)).then(unwrap),
  });
  const mutation = useMutation({
    mutationFn: () => api.post(endpoints.publicCases.reopen(id), { reason }),
    onSuccess: () => {
      setReopen(false);
      setReason('');
      void qc.invalidateQueries({ queryKey: ['public-case', id] });
    },
  });
  const ackMutation = useMutation({
    mutationFn: () => api.post(endpoints.publicCases.acknowledge(id)),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['public-case', id] });
    },
  });
  const editMutation = useMutation({
    mutationFn: async () => {
      if (title !== query.data?.title || description !== query.data?.description) await api.patch(endpoints.publicCases.update(id), { title, description });
      for (const f of files) {
        const fd = new FormData();
        fd.append('documentType', 'SUPPORTING');
        fd.append('file', f);
        await api.post(endpoints.publicCases.documents(id), fd);
      }
    },
    onSuccess: () => {
      setEdit(false);
      setFiles([]);
      setFileError(null);
    },
    onSettled: () => void qc.invalidateQueries({ queryKey: ['public-case', id] }),
  });
  if (query.isLoading) return <LoadingScreen />;
  if (query.error || !query.data) return <ErrorState error={query.error} />;
  const c = query.data;
  const canReopen = ['RESOLVED', 'CLOSED', 'REJECTED'].includes(c.status);
  const hasEditChanges = title !== c.title || description !== c.description || files.length > 0;
  // const openEdit = () => {
  //   setTitle(c.title ?? '');
  //   setDescription(c.description ?? '');
  //   setFiles([]);
  //   setFileError(null);
  //   setEdit(true);
  // };
  const closeEdit = () => {
    setEdit(false);
    setFiles([]);
    setFileError(null);
    setDragging(false);
  };
  const addFiles = (newFiles: FileList | null) => {
    if (!newFiles) return;
    const combined = [...files, ...Array.from(newFiles)];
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
  return (
    <>
      <Link to="/public/dashboard" className="mb-4 inline-flex items-center gap-2 text-sm text-primary">
        <ArrowLeft size={16} />
        Back to dashboard
      </Link>
      <PageHeader
        title={c.title}
        description={`Reference: ${c.referenceNo ?? c.reference_no}`}
        actions={
          <div className="flex flex-wrap gap-2">
            <StatusBadge status={c.status} />
            <Button
              variant="secondary"
              onClick={() => ackMutation.mutate()}
              disabled={ackMutation.isPending}
            >
              <CheckCircle2 size={16} />
              {ackMutation.isPending ? 'Acknowledging...' : c.citizenUpdateAckAt ? 'Acknowledge latest update' : 'Acknowledge update'}
            </Button>
            {canReopen && (
              <Button variant="secondary" onClick={() => setReopen(true)}>
                <RotateCcw size={16} />
                Reopen
              </Button>
            )}
            {/* {canEdit && (
              <Button variant="secondary" onClick={openEdit}>
                <Pencil size={16} />
                Edit
              </Button>
            )} */}
          </div>
        }
      />
      {(location.state as any)?.submitted && (
        <Card className="mb-5 border-success bg-success-soft text-success">
          <p className="text-sm">Grievance submitted successfully.</p>
          <p className="mt-2 text-2xl font-bold tracking-wide">{c.referenceNo ?? c.reference_no}</p>
          <p className="mt-1 text-sm">Save this reference number for future tracking.</p>
        </Card>
      )}
      <div className="grid gap-6 lg:grid-cols-[1fr_1.3fr]">
        <div className="space-y-6">
          <Card>
            <h2 className="text-lg font-bold text-text">Description</h2>
            <p className="mt-3 whitespace-pre-wrap text-sm leading-7 text-text-muted">{c.description}</p>
          </Card>
          <Card>
            <h2 className="font-bold text-text">Current information</h2>
            <dl className="mt-4 space-y-4 text-sm">
              {[
                ['Status', c.status],
                ['District', c.jurisdiction_name],
                [
                  'Assigned office',
                  c.assignedOffice
                    ? [c.assignedOffice.designationName, c.assignedOffice.jurisdictionName].filter(Boolean).join(' · ')
                    : undefined,
                ],
                ['Service category', c.category_name],
                ['Priority', c.priority_name],
                ['Incident date', (c.incidentDate ?? c.incident_date) ? formatDateOnly(c.incidentDate ?? c.incident_date) : undefined],
                ['Incident location', c.location],
                ['Submitted', formatDate(c.created_at)],
                ['Expected resolution', formatDate(c.sla_due_at)],
                ['Citizen update acknowledged', c.citizenUpdateAckAt ? formatDate(c.citizenUpdateAckAt) : 'Not acknowledged yet'],
                ['Resolved', formatDate(c.resolved_at)],
                ['Closed', formatDate(c.closed_at)],
              ].map(([k, v]) => (
                <div key={k}>
                  <dt className="text-xs uppercase tracking-wide text-text-muted">{k}</dt>
                  <dd className="mt-1 font-medium text-text">{text(v)}</dd>
                </div>
              ))}
            </dl>
          </Card>
          {Boolean(c.upcomingHearings?.length) && (
            <Card>
              <div className="flex items-center gap-2">
                <CalendarDays className="text-primary" />
                <h2 className="text-lg font-bold text-text">Upcoming hearings</h2>
              </div>
              <div className="mt-4 space-y-3">
                {c.upcomingHearings?.map((h) => (
                  <div key={h.id} className="rounded-[var(--radius)] bg-surface-muted p-4 text-sm">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <strong className="text-text">{h.caseNumber} · {h.title}</strong>
                      <StatusBadge status={h.status} />
                    </div>
                    <p className="mt-1 text-xs text-text-muted">
                      {formatDate(h.scheduledAt)} · {h.mode}
                      {h.venue ? ` · Venue: ${h.venue}` : ''}
                    </p>
                    {h.meetingLink && (
                      <a
                        href={h.meetingLink}
                        target="_blank"
                        rel="noreferrer"
                        className="mt-2 inline-block text-xs font-semibold text-primary underline"
                      >
                        Join hearing link
                      </a>
                    )}
                  </div>
                ))}
              </div>
            </Card>
          )}
          {Boolean(c.finalOrders?.length) && (
            <Card>
              <div className="flex items-center gap-2">
                <Gavel className="text-primary" />
                <h2 className="text-lg font-bold text-text">Approved orders &amp; rulings</h2>
              </div>
              <div className="mt-4 space-y-3">
                {c.finalOrders?.map((o) => (
                  <div key={o.id} className="rounded-[var(--radius)] bg-surface-muted p-4 text-sm">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <strong className="text-text">{o.title}</strong>
                      <span className="text-xs text-text-muted">{formatDateOnly(o.orderDate)}</span>
                    </div>
                    <p className="mt-1 text-xs text-text-muted">
                      {o.caseNumber} · {o.orderType}{o.orderNumber ? ` · #${o.orderNumber}` : ''}
                    </p>
                    <p className="mt-2 whitespace-pre-wrap text-sm text-text">{o.summary}</p>
                  </div>
                ))}
              </div>
            </Card>
          )}
          {c.remarks?.length > 0 && (
            <Card>
              <h2 className="text-lg font-bold text-text">Public remarks and resolution</h2>
              <div className="mt-4 space-y-3">
                {c.remarks.map((r: any) => (
                  <div key={r.id} className="rounded-[var(--radius)] bg-surface-muted p-4">
                    <StatusBadge status={r.remark_type} />
                    <p className="mt-2 text-sm leading-6 text-text">{r.message}</p>
                    <time className="mt-2 block text-xs text-text-muted">{formatDate(r.created_at)}</time>
                  </div>
                ))}
              </div>
            </Card>
          )}
          <Card>
            <div className="flex items-center gap-2">
              <FileText className="text-primary" />
              <h2 className="font-bold text-text">Public documents</h2>
            </div>
            {c.documents?.length ? (
              <ul className="mt-4 space-y-2">
                {c.documents.map((d: any) => (
                  <li key={d.id} className="flex items-center justify-between gap-3 rounded-[var(--radius)] bg-surface-muted p-3 text-sm text-text">
                    <span className="truncate">{d.originalName}</span>
                    <Button variant="secondary" onClick={() => void api.download(endpoints.publicCases.download(c.id, d.id), d.originalName)}>
                      Download
                    </Button>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="mt-3 text-sm text-text-muted">No public documents are available.</p>
            )}
          </Card>
        </div>
        <div className="space-y-6">
          <Card>
            <h2 className="text-lg font-bold text-text">Public timeline</h2>
            <div className="mt-5">
              <Timeline items={c.history} />
            </div>
          </Card>
        </div>
      </div>
      <Modal open={reopen} title="Reopen grievance" description="Explain why the resolution or closure requires further action." onClose={() => setReopen(false)}>
        <Textarea label="Reason" required value={reason} onChange={(e) => setReason(e.target.value)} {...(mutation.error instanceof Error ? { error: mutation.error.message } : {})} />
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setReopen(false)}>
            Cancel
          </Button>
          <Button onClick={() => mutation.mutate()} disabled={reason.length < 10 || mutation.isPending}>
            {mutation.isPending ? 'Reopening...' : 'Confirm reopen'}
          </Button>
        </div>
      </Modal>
      <Modal open={edit} title="Edit grievance details" description="Update the title and description. Routing, priority, and assigned officer remain unchanged." onClose={closeEdit}>
        <Input label="Short title" required value={title} onChange={(e) => setTitle(e.target.value)} error={editMutation.error instanceof Error ? editMutation.error.message : undefined} />
        <Textarea className="mt-4" label="Detailed description" required value={description} onChange={(e) => setDescription(e.target.value)} />
        <div className="mt-5">
          <h2 className="font-bold text-text">Supporting documents</h2>
          <p className="mt-1 text-sm text-text-muted">Optional. PDF, JPG, PNG, DOC, or DOCX. Total size must be under {MAX_TOTAL_SIZE_MB} MB. Files are scanned before acceptance.</p>
          {files.length > 0 && (
            <ul className="mt-4 space-y-2">
              {files.map((f, i) => (
                <li key={i} className="flex items-center justify-between gap-3 rounded-[var(--radius)] bg-surface-muted px-3 py-2 text-sm">
                  <span className="truncate text-text">{f.name}</span>
                  <span className="shrink-0 text-xs text-text-muted">{(f.size / 1024 / 1024).toFixed(1)} MB</span>
                  <button type="button" onClick={() => removeFile(i)} className="shrink-0 text-danger hover:text-danger/80">
                    <Trash2 size={15} />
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
            <span className="text-xs text-text-muted">PDF, JPG, PNG, DOC, DOCX, audio or video</span>
            <input
              type="file"
              multiple
             accept="image/*,audio/*,video/*,.pdf,.doc,.docx"
              className="hidden"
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
        </div>
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="secondary" onClick={closeEdit}>
            Cancel
          </Button>
          <Button onClick={() => editMutation.mutate()} disabled={!hasEditChanges || title.length < 5 || description.length < 20 || editMutation.isPending}>
            {editMutation.isPending ? 'Saving...' : 'Save changes'}
          </Button>
        </div>
      </Modal>
    </>
  );
}
