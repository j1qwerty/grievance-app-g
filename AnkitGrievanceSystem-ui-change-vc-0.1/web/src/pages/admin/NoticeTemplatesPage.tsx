import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil, Plus } from 'lucide-react';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, NoticeTemplate } from '../../api/types';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';

const TYPES = ['SUMMONS', 'HEARING', 'ADJOURNMENT', 'COMPLIANCE', 'REMINDER'] as const;
const emptyForm = { code: '', name: '', noticeType: 'HEARING', subjectTemplate: '', bodyTemplate: '', isActive: true };

export function NoticeTemplatesPage() {
  const queryClient = useQueryClient();
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<NoticeTemplate | null>(null);
  const [form, setForm] = useState(emptyForm);

  const query = useQuery({
    queryKey: ['notice-templates-admin'],
    queryFn: () => api.get<ApiResponse<NoticeTemplate[]>>(endpoints.noticeTemplates.list).then(unwrap),
  });

  const save = useMutation({
    mutationFn: () =>
      editing
        ? api.patch<ApiResponse<NoticeTemplate>>(endpoints.noticeTemplates.update(editing.id), form).then(unwrap)
        : api.post<ApiResponse<NoticeTemplate>>(endpoints.noticeTemplates.create, form).then(unwrap),
    onSuccess: () => {
      setOpen(false);
      setEditing(null);
      setForm(emptyForm);
      queryClient.invalidateQueries({ queryKey: ['notice-templates-admin'] });
      queryClient.invalidateQueries({ queryKey: ['active-notice-templates'] });
    },
  });

  const items = useMemo(() => query.data ?? [], [query.data]);

  function beginCreate() {
    setEditing(null);
    setForm(emptyForm);
    setOpen(true);
  }

  function beginEdit(item: NoticeTemplate) {
    setEditing(item);
    setForm({
      code: item.code,
      name: item.name,
      noticeType: item.noticeType,
      subjectTemplate: item.subjectTemplate,
      bodyTemplate: item.bodyTemplate,
      isActive: Boolean(item.isActive),
    });
    setOpen(true);
  }

  return (
    <>
      <PageHeader title="Notice templates" description="Manage reusable summons and notice templates used by authorized operators." actions={<Button onClick={beginCreate}><Plus size={17} />New template</Button>} />
      {query.isLoading ? <LoadingScreen /> : query.error ? <ErrorState error={query.error} retry={() => query.refetch()} /> : items.length === 0 ? <EmptyState title="No templates" description="Create the first notice template." /> : (
        <div className="grid gap-4 lg:grid-cols-2">
          {items.map((item) => (
            <Card key={item.id}>
              <div className="flex items-start justify-between gap-3">
                <div><h3 className="font-semibold text-text">{item.name}</h3><p className="mt-1 text-xs text-text-muted">{item.code} · {item.noticeType} · v{item.version}</p></div>
                <Button variant="secondary" onClick={() => beginEdit(item)}><Pencil size={15} />Edit</Button>
              </div>
              <div className="mt-4 rounded-[var(--radius)] bg-surface-muted p-3 text-sm text-text"><strong>Subject:</strong> {item.subjectTemplate}</div>
              <pre className="mt-2 max-h-52 overflow-auto whitespace-pre-wrap rounded-[var(--radius)] bg-surface-muted p-3 text-xs text-text-muted">{item.bodyTemplate}</pre>
              <div className="mt-3"><StatusBadge status={item.isActive ? 'ACTIVE' : 'INACTIVE'} /></div>
            </Card>
          ))}
        </div>
      )}

      <Modal open={open} title={editing ? 'Edit notice template' : 'Create notice template'} description="Use {{placeholders}} for case, grievance, hearing and recipient values." onClose={() => setOpen(false)} size="xl">
        <div className="grid gap-4 md:grid-cols-2">
          <Input label="Code" required disabled={Boolean(editing)} value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value })} />
          <Input label="Name" required value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
          <Select label="Notice type" value={form.noticeType} disabled={Boolean(editing)} onChange={(e) => setForm({ ...form, noticeType: e.target.value })}>{TYPES.map((item) => <option key={item}>{item}</option>)}</Select>
          <Select label="Status" value={form.isActive ? 'ACTIVE' : 'INACTIVE'} onChange={(e) => setForm({ ...form, isActive: e.target.value === 'ACTIVE' })}><option value="ACTIVE">Active</option><option value="INACTIVE">Inactive</option></Select>
        </div>
        <Input className="mt-4" label="Subject template" required value={form.subjectTemplate} onChange={(e) => setForm({ ...form, subjectTemplate: e.target.value })} />
        <Textarea className="mt-4" label="Body template" required value={form.bodyTemplate} onChange={(e) => setForm({ ...form, bodyTemplate: e.target.value })} rows={12} />
        {save.error && <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{save.error instanceof Error ? save.error.message : 'Template save failed.'}</p>}
        <div className="mt-5 flex justify-end gap-2"><Button variant="secondary" onClick={() => setOpen(false)}>Cancel</Button><Button disabled={save.isPending || !form.code.trim() || !form.name.trim() || !form.subjectTemplate.trim() || form.bodyTemplate.trim().length < 10} onClick={() => save.mutate()}>{save.isPending ? 'Saving...' : editing ? 'Save changes' : 'Create template'}</Button></div>
      </Modal>
    </>
  );
}
