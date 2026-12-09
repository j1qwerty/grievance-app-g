import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { BellRing, FileText, Plus, Search } from 'lucide-react';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, NoticeDetail, NoticeListItem, NoticeTemplate, Paginated } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { formatDate } from '../../utils/format';

const NOTICE_TYPES = ['SUMMONS', 'HEARING', 'ADJOURNMENT', 'COMPLIANCE', 'REMINDER'] as const;

export function NoticeManagementPage() {
  const { can } = useAuth();
  const queryClient = useQueryClient();
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [noticeType, setNoticeType] = useState('');
  const [createOpen, setCreateOpen] = useState(false);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [cancelId, setCancelId] = useState<string | null>(null);
  const [cancelReason, setCancelReason] = useState('');
  const [form, setForm] = useState({
    noticeType: 'HEARING',
    templateId: '',
    legalCaseId: 'CASE_DEMO_1',
    grievanceId: '',
    hearingId: 'HRG_DEMO_1',
    jurisdictionId: 'JUR_LUCKNOW',
    subject: '',
    body: '',
    recipientType: 'RESPONDENT',
    recipientName: '',
    recipientMobile: '',
    recipientEmail: '',
    recipientAddress: '',
  });

  const list = useQuery({
    queryKey: ['notice-management', search, status, noticeType],
    queryFn: () => api.get<ApiResponse<Paginated<NoticeListItem>>>(
      endpoints.noticeManagement.notices + queryString({ search: search || undefined, status: status || undefined, noticeType: noticeType || undefined, page: 1, pageSize: 50 }),
    ).then(unwrap),
  });

  const templates = useQuery({
    queryKey: ['active-notice-templates'],
    queryFn: () => api.get<ApiResponse<NoticeTemplate[]>>(endpoints.noticeManagement.templates).then(unwrap),
  });

  const detail = useQuery({
    queryKey: ['notice-management-detail', detailId],
    queryFn: () => api.get<ApiResponse<NoticeDetail>>(endpoints.noticeManagement.detail(detailId!)).then(unwrap),
    enabled: Boolean(detailId),
  });

  const create = useMutation({
    mutationFn: () => api.post<ApiResponse<NoticeDetail>>(endpoints.noticeManagement.create, {
      noticeType: form.noticeType,
      templateId: form.templateId || undefined,
      legalCaseId: form.legalCaseId || undefined,
      grievanceId: form.grievanceId || undefined,
      hearingId: form.hearingId || undefined,
      jurisdictionId: form.jurisdictionId || undefined,
      subject: form.subject,
      body: form.body,
      recipients: [{
        type: form.recipientType,
        name: form.recipientName,
        mobile: form.recipientMobile || undefined,
        email: form.recipientEmail || undefined,
        address: form.recipientAddress || undefined,
      }],
    }).then(unwrap),
    onSuccess: (data) => {
      setCreateOpen(false);
      setDetailId(data.notice.id);
      queryClient.invalidateQueries({ queryKey: ['notice-management'] });
      setForm((current) => ({ ...current, subject: '', body: '', recipientName: '', recipientMobile: '', recipientEmail: '', recipientAddress: '' }));
    },
  });

  const generate = useMutation({
    mutationFn: (id: string) => api.post<ApiResponse<NoticeDetail>>(endpoints.noticeManagement.generate(id, String(detail.data?.template?.id ?? form.templateId) || undefined)).then(unwrap),
    onSuccess: (data) => {
      setDetailId(data.notice.id);
      queryClient.invalidateQueries({ queryKey: ['notice-management'] });
      queryClient.invalidateQueries({ queryKey: ['notice-management-detail', data.notice.id] });
    },
  });

  const issue = useMutation({
    mutationFn: (id: string) => api.post<ApiResponse<NoticeDetail>>(endpoints.noticeManagement.issue(id)).then(unwrap),
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['notice-management'] });
      queryClient.invalidateQueries({ queryKey: ['notice-management-detail', data.notice.id] });
    },
  });

  const remind = useMutation({
    mutationFn: (id: string) => api.post<ApiResponse<NoticeDetail>>(endpoints.noticeManagement.remind(id)).then(unwrap),
    onSuccess: (_data, id) => {
      queryClient.invalidateQueries({ queryKey: ['notice-management'] });
      queryClient.invalidateQueries({ queryKey: ['notice-management-detail', id] });
    },
  });

  const cancel = useMutation({
    mutationFn: (id: string) => api.post<ApiResponse<NoticeDetail>>(endpoints.noticeManagement.cancel(id), { reason: cancelReason }).then(unwrap),
    onSuccess: (data) => {
      setCancelId(null);
      setCancelReason('');
      queryClient.invalidateQueries({ queryKey: ['notice-management'] });
      queryClient.invalidateQueries({ queryKey: ['notice-management-detail', data.notice.id] });
    },
  });

  const logDelivery = useMutation({
    mutationFn: ({ noticeId, recipientId }: { noticeId: string; recipientId: string }) =>
      api.post<ApiResponse<NoticeDetail>>(endpoints.noticeManagement.delivery(noticeId, recipientId), {
        channel: 'SMS',
        method: 'MANUAL',
        status: 'DELIVERED',
      }).then(unwrap),
    onSuccess: (data) => queryClient.invalidateQueries({ queryKey: ['notice-management-detail', data.notice.id] }),
  });

  const items = useMemo(() => list.data?.items ?? [], [list.data]);

  return (
    <>
      <PageHeader title="Notices & summons"
        description="Create, generate, issue and track hearing, summons, adjournment, compliance and reminder notices within the existing operations workflow."
        actions={can('NOTICE_CREATE') ? <Button onClick={() => setCreateOpen(true)}><Plus size={17} />New notice</Button> : undefined}
      />
      <Card className="mb-5">
        <div className="grid gap-4 md:grid-cols-[1fr_190px_190px]">
          <label className="block"><span className="mb-1.5 block text-sm font-medium text-text">Search</span><div className="relative"><Search size={17} className="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" /><input className="w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2.5 pl-9 text-sm text-text outline-none focus:border-focus-ring" placeholder="Notice number, subject, case..." value={search} onChange={(e) => setSearch(e.target.value)} /></div></label>
          <Select label="Type" value={noticeType} onChange={(e) => setNoticeType(e.target.value)}><option value="">All types</option>{NOTICE_TYPES.map((item) => <option key={item}>{item}</option>)}</Select>
          <Select label="Status" value={status} onChange={(e) => setStatus(e.target.value)}><option value="">All statuses</option><option value="DRAFT">Draft</option><option value="GENERATED">Generated</option><option value="ISSUED">Issued</option><option value="CANCELLED">Cancelled</option></Select>
        </div>
      </Card>
      {list.isLoading ? <LoadingScreen /> : list.error ? <ErrorState error={list.error} retry={() => list.refetch()} /> : items.length === 0 ? <EmptyState title="No notices found" description="Create a notice or adjust the filters." /> : (
        <div className="overflow-x-auto rounded-[var(--radius)] border border-border bg-surface surface-shadow">
          <table className="min-w-full text-left text-sm">
            <thead className="border-b border-border bg-surface-muted text-xs uppercase tracking-wide text-text-muted"><tr><th className="px-4 py-3">Notice</th><th className="px-4 py-3">Type</th><th className="px-4 py-3">Case</th><th className="px-4 py-3">Hearing</th><th className="px-4 py-3">Recipients</th><th className="px-4 py-3">Status</th><th className="px-4 py-3">Updated</th></tr></thead>
            <tbody className="divide-y divide-border">{items.map((item) => <tr key={item.id} className="hover:bg-surface-muted/60"><td className="px-4 py-4"><button className="font-semibold text-primary hover:underline" onClick={() => setDetailId(item.id)}>{item.noticeNumber}</button><div className="mt-1 text-xs text-text-muted">{item.subject || 'No subject'}</div></td><td className="px-4 py-4 text-text-muted">{item.noticeType}</td><td className="px-4 py-4 text-text-muted">{item.caseNumber || item.grievanceReference || '—'}</td><td className="px-4 py-4 text-text-muted">{item.hearingTitle || '—'}{item.hearingScheduledAt && <div className="mt-1 text-xs">{formatDate(item.hearingScheduledAt)}</div>}</td><td className="px-4 py-4 text-text-muted">{item.recipientCount}</td><td className="px-4 py-4"><StatusBadge status={item.status} /></td><td className="px-4 py-4 text-text-muted">{formatDate(item.updatedAt)}</td></tr>)}</tbody>
          </table>
        </div>
      )}

      <Modal open={createOpen} title="Create notice" description="Keep notices linked to a case, grievance or hearing whenever possible." onClose={() => setCreateOpen(false)} size="xl">
        <div className="grid gap-4 md:grid-cols-2">
          <Select label="Notice type" value={form.noticeType} onChange={(e) => setForm({ ...form, noticeType: e.target.value })}>{NOTICE_TYPES.map((item) => <option key={item}>{item}</option>)}</Select>
          <Select label="Template" value={form.templateId} onChange={(e) => setForm({ ...form, templateId: e.target.value })}><option value="">Select a template for generation</option>{(templates.data ?? []).filter((item) => item.noticeType === form.noticeType).map((item) => <option key={item.id} value={item.id}>{item.name} · {item.noticeType}</option>)}</Select>
          <Input label="Legal case ID" value={form.legalCaseId} onChange={(e) => setForm({ ...form, legalCaseId: e.target.value })} />
          <Input label="Hearing ID" value={form.hearingId} onChange={(e) => setForm({ ...form, hearingId: e.target.value })} />
          <Input label="Grievance ID (optional)" value={form.grievanceId} onChange={(e) => setForm({ ...form, grievanceId: e.target.value })} />
          <Input label="Jurisdiction (standalone only)" value={form.jurisdictionId} onChange={(e) => setForm({ ...form, jurisdictionId: e.target.value })} />
          <Input label="Subject (optional before generation)" value={form.subject} onChange={(e) => setForm({ ...form, subject: e.target.value })} />
          <Input label="Recipient type" value={form.recipientType} onChange={(e) => setForm({ ...form, recipientType: e.target.value })} />
          <Input label="Recipient name" required value={form.recipientName} onChange={(e) => setForm({ ...form, recipientName: e.target.value })} />
          <Input label="Recipient mobile" value={form.recipientMobile} onChange={(e) => setForm({ ...form, recipientMobile: e.target.value })} />
          <Input label="Recipient email" type="email" value={form.recipientEmail} onChange={(e) => setForm({ ...form, recipientEmail: e.target.value })} />
          <Input label="Recipient address" value={form.recipientAddress} onChange={(e) => setForm({ ...form, recipientAddress: e.target.value })} />
        </div>
        <Textarea className="mt-4" label="Body (can be generated from template)" value={form.body} onChange={(e) => setForm({ ...form, body: e.target.value })} />
        {create.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{create.error instanceof Error ? create.error.message : 'Notice creation failed.'}</p>}
        <div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setCreateOpen(false)}>Cancel</Button><Button disabled={create.isPending || !form.recipientName.trim()} onClick={() => create.mutate()}>{create.isPending ? 'Creating...' : 'Create notice'}</Button></div>
      </Modal>

      <Modal open={Boolean(detailId)} title={detail.data?.notice?.notice_number ?? 'Notice'} description="Notice lifecycle, recipients, delivery history and generated documents." onClose={() => setDetailId(null)} size="xl">
        {detail.isLoading ? <LoadingScreen /> : detail.error ? <ErrorState error={detail.error} retry={() => detail.refetch()} /> : detail.data ? (
          <div className="space-y-5">
            <div className="flex flex-wrap items-start justify-between gap-3"><div><p className="text-xs uppercase tracking-wide text-text-muted">{detail.data.notice.notice_type}</p><h3 className="mt-1 text-xl font-bold text-text">{detail.data.notice.subject || 'Untitled notice'}</h3><p className="mt-1 text-sm text-text-muted">{detail.data.notice.case_number || detail.data.notice.grievance_id || 'No linked case'}</p></div><StatusBadge status={String(detail.data.notice.status)} /></div>
            <div className="rounded-[var(--radius)] bg-surface-muted p-4 whitespace-pre-wrap text-sm text-text">{detail.data.notice.body || 'Content not generated yet.'}</div>
            {generate.error && <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{generate.error instanceof Error ? generate.error.message : 'Generation failed.'}</p>}
            {issue.error && <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{issue.error instanceof Error ? issue.error.message : 'Issue failed.'}</p>}
            {remind.error && <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{remind.error instanceof Error ? remind.error.message : 'Reminder failed.'}</p>}
            <div className="flex flex-wrap gap-2">
              {can('NOTICE_GENERATE') && detail.data.notice.status !== 'ISSUED' && detail.data.notice.status !== 'CANCELLED' && <Button disabled={generate.isPending} onClick={() => generate.mutate(detailId!)}><FileText size={16} />{generate.isPending ? 'Generating...' : 'Generate'}</Button>}
              {can('NOTICE_ISSUE') && (detail.data.notice.status === 'GENERATED' || detail.data.notice.status === 'DRAFT') && <Button disabled={issue.isPending || !detail.data.notice.body} onClick={() => issue.mutate(detailId!)}>{issue.isPending ? 'Issuing...' : 'Issue notice'}</Button>}
              {(can('NOTICE_DELIVERY_MANAGE') || can('NOTICE_ISSUE')) && detail.data.notice.status === 'ISSUED' && (
                <Button variant="secondary" disabled={remind.isPending} onClick={() => remind.mutate(detailId!)}>
                  <BellRing size={16} />
                  {remind.isPending ? 'Sending...' : 'Send reminder'}
                </Button>
              )}
              {can('NOTICE_CANCEL') && detail.data.notice.status !== 'CANCELLED' && detail.data.notice.status !== 'ISSUED' && <Button variant="secondary" onClick={() => setCancelId(detailId)}>Cancel</Button>}
            </div>
            {detail.data.generatedDocuments.length > 0 && <Card><h4 className="font-semibold text-text">Generated documents</h4><div className="mt-3 space-y-2">{detail.data.generatedDocuments.map((doc) => <div key={doc.id} className="flex flex-wrap items-center justify-between gap-2 rounded-[var(--radius)] bg-surface-muted p-3"><span className="text-sm text-text">{doc.documentNumber} · v{doc.currentVersion}</span>{can('DOC_REPO_DOWNLOAD') && <Button variant="secondary" onClick={() => api.download(endpoints.documentRepository.download(doc.id), doc.documentNumber + '.txt')}>Download</Button>}</div>)}</div></Card>}
            <Card><h4 className="font-semibold text-text">Recipients & delivery</h4><div className="mt-3 space-y-3">{detail.data.recipients.map((recipient) => <div key={recipient.id} className="rounded-[var(--radius)] border border-border p-3"><div className="flex flex-wrap justify-between gap-3"><div><strong className="text-sm text-text">{recipient.name}</strong><p className="text-xs text-text-muted">{recipient.recipientType}{recipient.mobile ? ' · ' + recipient.mobile : ''}</p></div><StatusBadge status={recipient.status} /></div><div className="mt-3 flex items-center gap-2 text-xs text-text-muted"><span>{detail.data.deliveries.filter((delivery) => delivery.recipientName === recipient.name).length} delivery record(s)</span>{can('NOTICE_DELIVERY_MANAGE') && <Button variant="secondary" onClick={() => logDelivery.mutate({ noticeId: detailId!, recipientId: recipient.id })}>Mark delivered manually</Button>}</div></div>)}</div></Card>
            {detail.data.deliveries.length > 0 && <Card><h4 className="font-semibold text-text">Delivery history</h4><div className="mt-3 space-y-2">{detail.data.deliveries.map((delivery) => <div key={delivery.id} className="flex flex-wrap justify-between gap-2 rounded-[var(--radius)] bg-surface-muted p-3 text-sm"><span className="text-text">{delivery.recipientName} · {delivery.channel}</span><span className="text-text-muted">{delivery.status} · {formatDate(delivery.createdAt)}</span></div>)}</div></Card>}
          </div>
        ) : null}
      </Modal>

      <Modal open={Boolean(cancelId)} title="Cancel notice" description="Cancellation is allowed before issue and requires a recorded reason." onClose={() => setCancelId(null)}>
        <Textarea label="Reason" required value={cancelReason} onChange={(e) => setCancelReason(e.target.value)} />
        {cancel.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{cancel.error instanceof Error ? cancel.error.message : 'Cancellation failed.'}</p>}
        <div className="mt-5 flex justify-end"><Button disabled={cancel.isPending || cancelReason.trim().length < 5} onClick={() => cancel.mutate(cancelId!)}>{cancel.isPending ? 'Cancelling...' : 'Cancel notice'}</Button></div>
      </Modal>
    </>
  );
}
