import { useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Download, Search, Upload } from 'lucide-react';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, LegalDocumentDetail, LegalDocumentListItem, Paginated } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { formatDate } from '../../utils/format';

export function DocumentRepositoryPage() {
  const { can } = useAuth();
  const queryClient = useQueryClient();
  const fileRef = useRef<HTMLInputElement>(null);
  const versionRef = useRef<HTMLInputElement>(null);
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('');
  const [detailId, setDetailId] = useState<string | null>(null);
  const [uploadOpen, setUploadOpen] = useState(false);
  const [form, setForm] = useState({
    title: '',
    category: 'CASE_DOCUMENT',
    visibility: 'INTERNAL',
    description: '',
    legalCaseId: 'CASE_DEMO_1',
    grievanceId: '',
    hearingId: '',
    noticeId: '',
    jurisdictionId: 'JUR_LUCKNOW',
  });

  const list = useQuery({
    queryKey: ['document-repository', search, category],
    queryFn: () => api.get<ApiResponse<Paginated<LegalDocumentListItem>>>(
      endpoints.documentRepository.documents + queryString({ search: search || undefined, category: category || undefined, page: 1, pageSize: 50 }),
    ).then(unwrap),
  });

  const detail = useQuery({
    queryKey: ['document-repository-detail', detailId],
    queryFn: () => api.get<ApiResponse<LegalDocumentDetail>>(endpoints.documentRepository.detail(detailId!)).then(unwrap),
    enabled: Boolean(detailId),
  });

  const upload = useMutation({
    mutationFn: async () => {
      const file = fileRef.current?.files?.[0];
      if (!file) throw new Error('Select a file.');
      const data = new FormData();
      data.append('file', file);
      data.append('title', form.title || file.name);
      data.append('category', form.category);
      data.append('visibility', form.visibility);
      data.append('description', form.description);
      if (form.legalCaseId) data.append('legalCaseId', form.legalCaseId);
      if (form.grievanceId) data.append('grievanceId', form.grievanceId);
      if (form.hearingId) data.append('hearingId', form.hearingId);
      if (form.noticeId) data.append('noticeId', form.noticeId);
      if (form.jurisdictionId) data.append('jurisdictionId', form.jurisdictionId);
      return api.post<ApiResponse<LegalDocumentDetail>>(endpoints.documentRepository.upload, data).then(unwrap);
    },
    onSuccess: (data) => {
      setUploadOpen(false);
      setDetailId(data.document.id);
      if (fileRef.current) fileRef.current.value = '';
      queryClient.invalidateQueries({ queryKey: ['document-repository'] });
    },
  });

  const addVersion = useMutation({
    mutationFn: async () => {
      const file = versionRef.current?.files?.[0];
      if (!file) throw new Error('Select a file for the new version.');
      const data = new FormData();
      data.append('file', file);
      return api.post<ApiResponse<LegalDocumentDetail>>(endpoints.documentRepository.version(detailId!), data).then(unwrap);
    },
    onSuccess: () => {
      if (versionRef.current) versionRef.current.value = '';
      queryClient.invalidateQueries({ queryKey: ['document-repository-detail', detailId] });
      queryClient.invalidateQueries({ queryKey: ['document-repository'] });
    },
  });

  const items = useMemo(() => list.data?.items ?? [], [list.data]);

  return (
    <>
      <PageHeader title="Document repository" description="Secure case, grievance, hearing and notice documents with scanned storage, scoped access and version history."
        actions={can('DOC_REPO_UPLOAD') ? <Button onClick={() => setUploadOpen(true)}><Upload size={17} />Upload document</Button> : undefined}
      />
      <Card className="mb-5">
        <div className="grid gap-4 md:grid-cols-[1fr_220px]">
          <label className="block"><span className="mb-1.5 block text-sm font-medium text-text">Search</span><div className="relative"><Search size={17} className="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" /><input className="w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2.5 pl-9 text-sm text-text outline-none focus:border-focus-ring" placeholder="Document number, title, category..." value={search} onChange={(e) => setSearch(e.target.value)} /></div></label>
          <Input label="Category" value={category} placeholder="CASE_DOCUMENT" onChange={(e) => setCategory(e.target.value)} />
        </div>
      </Card>
      {list.isLoading ? <LoadingScreen /> : list.error ? <ErrorState error={list.error} retry={() => list.refetch()} /> : items.length === 0 ? <EmptyState title="No repository documents" description="Upload a case, grievance, hearing or notice document." /> : (
        <div className="overflow-x-auto rounded-[var(--radius)] border border-border bg-surface surface-shadow">
          <table className="min-w-full text-left text-sm">
            <thead className="border-b border-border bg-surface-muted text-xs uppercase tracking-wide text-text-muted"><tr><th className="px-4 py-3">Document</th><th className="px-4 py-3">Category</th><th className="px-4 py-3">Linked record</th><th className="px-4 py-3">Version</th><th className="px-4 py-3">Scan</th><th className="px-4 py-3">Updated</th><th className="px-4 py-3"></th></tr></thead>
            <tbody className="divide-y divide-border">{items.map((item) => <tr key={item.id} className="hover:bg-surface-muted/60"><td className="px-4 py-4"><button className="font-semibold text-primary hover:underline" onClick={() => setDetailId(item.id)}>{item.documentNumber}</button><div className="mt-1 text-xs text-text-muted">{item.title}<br />{item.originalName}</div></td><td className="px-4 py-4 text-text-muted">{item.category}<div className="mt-1 text-xs">{item.visibility}</div></td><td className="px-4 py-4 text-text-muted">{item.caseNumber || item.grievanceReference || item.noticeNumber || item.hearingTitle || '—'}</td><td className="px-4 py-4 text-text-muted">v{item.currentVersion}</td><td className="px-4 py-4"><StatusBadge status={item.scanStatus} /></td><td className="px-4 py-4 text-text-muted">{formatDate(item.updatedAt)}</td><td className="px-4 py-4">{(can('DOC_REPO_DOWNLOAD') || can('LEGAL_DOCUMENT_VIEW')) && <Button variant="secondary" onClick={() => api.download(endpoints.documentRepository.download(item.id), item.originalName)}><Download size={15} /></Button>}</td></tr>)}</tbody>
          </table>
        </div>
      )}

      <Modal open={uploadOpen} title="Upload repository document" description="Only approved, clean files become downloadable." onClose={() => setUploadOpen(false)} size="xl">
        <div className="grid gap-4 md:grid-cols-2">
          <Input label="Title" value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} />
          <Input label="Category" required value={form.category} onChange={(e) => setForm({ ...form, category: e.target.value })} />
          <Select label="Visibility" value={form.visibility} onChange={(e) => setForm({ ...form, visibility: e.target.value })}><option value="INTERNAL">Internal</option><option value="CONFIDENTIAL">Confidential</option><option value="PUBLIC">Public</option></Select>
          <Input label="Legal case ID" value={form.legalCaseId} onChange={(e) => setForm({ ...form, legalCaseId: e.target.value })} />
          <Input label="Grievance ID" value={form.grievanceId} onChange={(e) => setForm({ ...form, grievanceId: e.target.value })} />
          <Input label="Hearing ID" value={form.hearingId} onChange={(e) => setForm({ ...form, hearingId: e.target.value })} />
          <Input label="Notice ID" value={form.noticeId} onChange={(e) => setForm({ ...form, noticeId: e.target.value })} />
          <Input label="Jurisdiction" value={form.jurisdictionId} onChange={(e) => setForm({ ...form, jurisdictionId: e.target.value })} />
          <div className="md:col-span-2"><input ref={fileRef} type="file" className="block w-full rounded-[var(--radius)] border border-border bg-surface p-3 text-sm text-text" /></div>
        </div>
        <Textarea className="mt-4" label="Description" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
        {upload.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{upload.error instanceof Error ? upload.error.message : 'Upload failed.'}</p>}
        <div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setUploadOpen(false)}>Cancel</Button><Button disabled={upload.isPending} onClick={() => upload.mutate()}>{upload.isPending ? 'Uploading...' : 'Upload'}</Button></div>
      </Modal>

      <Modal open={Boolean(detailId)} title={detail.data?.document?.document_number ?? 'Document'} description="Metadata, integrity information and version history." onClose={() => setDetailId(null)} size="lg">
        {detail.isLoading ? <LoadingScreen /> : detail.error ? <ErrorState error={detail.error} retry={() => detail.refetch()} /> : detail.data ? (
          <div className="space-y-5">
            <div className="grid gap-3 sm:grid-cols-2"><div className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="text-xs text-text-muted">File</div><div className="mt-1 text-sm font-semibold text-text">{String(detail.data.document.original_name)}</div></div><div className="rounded-[var(--radius)] bg-surface-muted p-3"><div className="text-xs text-text-muted">SHA-256</div><div className="mt-1 break-all text-xs text-text">{String(detail.data.versions[0]?.sha256 ?? '—')}</div></div></div>
            {(can('DOC_REPO_DOWNLOAD') || can('LEGAL_DOCUMENT_VIEW')) && <Button variant="secondary" onClick={() => api.download(endpoints.documentRepository.download(detailId!), String(detail.data!.document.original_name))}><Download size={15} />Download current</Button>}
            {can('DOC_REPO_VERSION') && <div className="rounded-[var(--radius)] border border-border p-4"><p className="text-sm font-semibold text-text">Add new version</p><div className="mt-3 flex flex-col gap-3 sm:flex-row sm:items-center"><input ref={versionRef} type="file" className="block flex-1 rounded-[var(--radius)] border border-border bg-surface p-2.5 text-sm text-text" /><Button onClick={() => addVersion.mutate()} disabled={addVersion.isPending}>{addVersion.isPending ? 'Uploading...' : 'Upload version'}</Button></div>{addVersion.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{addVersion.error instanceof Error ? addVersion.error.message : 'Version upload failed.'}</p>}</div>}
            <div><h4 className="font-semibold text-text">Version history</h4><div className="mt-3 space-y-2">{detail.data.versions.map((version) => <div key={version.id} className="flex flex-wrap items-center justify-between gap-2 rounded-[var(--radius)] bg-surface-muted p-3"><div><div className="text-sm font-medium text-text">Version {version.versionNumber} · {version.originalName}</div><div className="mt-1 text-xs text-text-muted">{version.mimeType} · {version.sizeBytes} bytes · {version.scanStatus}/{version.storageStatus}</div></div>{(can('DOC_REPO_DOWNLOAD') || can('LEGAL_DOCUMENT_VIEW')) && <Button variant="secondary" onClick={() => api.download(endpoints.documentRepository.versionDownload(detailId!, version.versionNumber), version.originalName)}><Download size={15} /></Button>}</div>)}</div></div>
          </div>
        ) : null}
      </Modal>
    </>
  );
}
