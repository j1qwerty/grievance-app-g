import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Edit3, HelpCircle, Plus, ShieldCheck } from 'lucide-react';
import { useMemo, useState } from 'react';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse } from '../../api/types';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, StatusBadge, Textarea } from '../../components/ui';
const initial = { organizationId: 'ORG_UP', name: '', code: '', description: '', isActive: true, permissionIds: [] as string[] };
const ADMIN_MODULES = new Set(['CONFIG', 'AUDIT', 'USER', 'ACCESS', 'REPORT']);
const DESCRIPTION_OVERRIDES: Record<string, string> = {
  DASHBOARD_VIEW_STATE: 'View admin dashboard',
  DASHBOARD_VIEW_JURISDICTION: 'See all cases for your role specific jurisdiction',
};
function isAdminPermission(p: any): boolean {
  return ADMIN_MODULES.has(p.module) || p.code === 'DASHBOARD_VIEW_STATE';
}
function PermissionCheckbox({ p, checked, onChange }: { p: any; checked: boolean; onChange: (checked: boolean) => void }) {
  const [helpOpen, setHelpOpen] = useState(false);
  const desc = DESCRIPTION_OVERRIDES[p.code] ?? p.name;
  return (
    <label className="flex items-start gap-2 text-sm text-text">
      <input className="mt-1" type="checkbox" checked={checked} onChange={(e) => onChange(e.target.checked)} />
      <span className="flex-1 min-w-0">
        <strong className="block truncate text-xs">{p.code}</strong>
        <span className="text-xs text-text-muted">{desc}</span>
      </span>
      <div className="relative shrink-0">
        <button
          type="button"
          className="flex cursor-pointer rounded-full p-1 text-text-muted hover:bg-surface-muted hover:text-primary"
          onClick={(e) => {
            e.preventDefault();
            setHelpOpen((v) => !v);
          }}
          aria-label={`Help: ${p.code}`}
        >
          <HelpCircle size={14} />
        </button>
        {helpOpen && (
          <div className="absolute right-0 top-7 z-50 w-64 rounded-[var(--radius)] border border-border bg-surface-elevated p-3 text-xs elevated-shadow" onClick={(e) => e.stopPropagation()}>
            <strong className="block text-text">{p.code}</strong>
            <p className="mt-1 leading-5 text-text-muted">{desc}</p>
          </div>
        )}
      </div>
    </label>
  );
}
export function RolesPage() {
  const qc = useQueryClient();
  const [editing, setEditing] = useState<any | null>(null);
  const [form, setForm] = useState<any>(initial);
  const roles = useQuery({ queryKey: ['roles'], queryFn: () => api.get<ApiResponse<any[]>>(endpoints.admin.roles).then(unwrap) });
  const permissions = useQuery({ queryKey: ['permissions'], queryFn: () => api.get<ApiResponse<any[]>>(endpoints.admin.permissions).then(unwrap) });
  const allPermissions = (permissions.data ?? []) as any[];
  const deptPerms = useMemo(() => allPermissions.filter((p) => !isAdminPermission(p)), [allPermissions]);
  const adminPerms = useMemo(() => allPermissions.filter(isAdminPermission), [allPermissions]);
  const groupedDept = useMemo(
    () =>
      deptPerms.reduce<Record<string, any[]>>((acc, p) => {
        (acc[p.module] ??= []).push(p);
        return acc;
      }, {}),
    [deptPerms],
  );
  const groupedAdmin = useMemo(
    () =>
      adminPerms.reduce<Record<string, any[]>>((acc, p) => {
        (acc[p.module] ??= []).push(p);
        return acc;
      }, {}),
    [adminPerms],
  );
  const save = useMutation({
    mutationFn: async () => {
      if (editing?.new) return api.post(endpoints.admin.roles, form);
      await api.put(`${endpoints.admin.roles}/${editing.id}`, { name: form.name, code: form.code, description: form.description, isActive: form.isActive });
      return api.put(`${endpoints.admin.roles}/${editing.id}/permissions`, { permissionIds: form.permissionIds });
    },
    onSuccess: () => {
      setEditing(null);
      setForm(initial);
      void qc.invalidateQueries({ queryKey: ['roles'] });
    },
  });
  const openEdit = async (row: any) => {
    const detail = unwrap(await api.get<ApiResponse<any>>(`${endpoints.admin.roles}/${row.id}`));
    setForm({
      organizationId: detail.organization_id,
      name: detail.name,
      code: detail.code,
      description: detail.description ?? '',
      isActive: Boolean(detail.is_active),
      permissionIds: detail.permissions.map((p: any) => p.id),
    });
    setEditing(detail);
  };
  const togglePermission = (permissionId: string, permissionCode: string, checked: boolean) => {
    let newIds = checked ? [...form.permissionIds, permissionId] : form.permissionIds.filter((id: string) => id !== permissionId);
    if (checked && (ADMIN_MODULES.has(permissionCode) || isAdminPermission({ code: permissionCode, module: '' }))) {
      const dashState = allPermissions.find((p: any) => p.code === 'DASHBOARD_VIEW_STATE');
      if (dashState && !newIds.includes(dashState.id)) newIds.push(dashState.id);
    }
    setForm({ ...form, permissionIds: newIds });
  };
  const toggleAll = (list: any[], currentIds: string[]) => {
    const ids = list.map((p: any) => p.id);
    const all = ids.every((id) => currentIds.includes(id));
    let newIds = all ? currentIds.filter((id: string) => !ids.includes(id)) : Array.from(new Set([...currentIds, ...ids]));
    if (!all && list.some((p: any) => isAdminPermission(p))) {
      const dashState = allPermissions.find((p: any) => p.code === 'DASHBOARD_VIEW_STATE');
      if (dashState && !newIds.includes(dashState.id)) newIds.push(dashState.id);
    }
    setForm({ ...form, permissionIds: newIds });
  };
  function PermissionGroup({ title, list }: { title: string; list: any[] }) {
    return (
      <Card className="p-4">
        <div className="flex items-center justify-between">
          <strong className="text-sm text-text">{title}</strong>
          <button className="text-xs font-semibold text-primary" onClick={() => toggleAll(list, form.permissionIds)}>
            {list.every((p: any) => form.permissionIds.includes(p.id)) ? 'Deselect All' : 'Select All'}
          </button>
        </div>
        <div className="mt-3 space-y-2">
          {list.map((p: any) => (
            <PermissionCheckbox key={p.id} p={p} checked={form.permissionIds.includes(p.id)} onChange={(checked) => togglePermission(p.id, p.code, checked)} />
          ))}
        </div>
      </Card>
    );
  }
  return (
    <>
      <PageHeader
        title="Roles and permission matrix"
        description="Roles are dynamic labels. Permissions, jurisdiction scope, case ownership, and status rules jointly control access."
        helpKey="admin.permissions"
        actions={
          <Button
            onClick={() => {
              setForm(initial);
              setEditing({ new: true });
            }}
          >
            <Plus size={16} />
            Create role
          </Button>
        }
      />
      {roles.isLoading ? (
        <LoadingScreen />
      ) : roles.error ? (
        <ErrorState error={roles.error} />
      ) : roles.data?.length ? (
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {roles.data.map((r: any) => (
            <Card key={r.id}>
              <div className="flex items-start justify-between gap-3">
                <span className="rounded-[var(--radius)] bg-secondary p-2 text-secondary-foreground">
                  <ShieldCheck size={19} />
                </span>
                <StatusBadge status={r.is_active ? 'ACTIVE' : 'INACTIVE'} />
              </div>
              <h2 className="mt-4 font-bold text-text">{r.name}</h2>
              <p className="mt-1 text-xs font-semibold text-primary">{r.code}</p>
              <p className="mt-3 text-sm text-text-muted">{r.description ?? 'No description'}</p>
              <div className="mt-4 flex gap-4 text-xs text-text-muted">
                <span>{r.user_count} users</span>
                <span>{r.permission_count} permissions</span>
              </div>
              <Button variant="secondary" className="mt-4 w-full" onClick={() => void openEdit(r)}>
                <Edit3 size={15} />
                Edit role and permissions
              </Button>
            </Card>
          ))}
        </div>
      ) : (
        <EmptyState />
      )}
      <Modal
        open={Boolean(editing)}
        title={editing?.new ? 'Create role' : 'Edit role and permissions'}
        description="Select only the actions required for this responsibility. The backend still enforces scope and object-level access."
        onClose={() => setEditing(null)}
        size="xl"
      >
        <div className="grid gap-4 md:grid-cols-2">
          <Input label="Role name" required value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
          <Input label="Role code" required value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value.toUpperCase().replaceAll(' ', '_') })} />
          <div className="md:col-span-2">
            <Textarea label="Description" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
          </div>
          <label className="flex items-center gap-2 text-sm text-text">
            <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} />
            Active role
          </label>
        </div>
        <div className="mt-6">
          <h3 className="font-bold text-text">Permission matrix</h3>
          <div className="mt-3 grid gap-6 lg:grid-cols-2">
            <div>
              <h4 className="mb-3 text-sm font-semibold uppercase tracking-wide text-text-muted">Department operations</h4>
              <div className="space-y-4">
                {Object.entries(groupedDept).map(([module, list]) => (
                  <PermissionGroup key={module} title={module} list={list as any[]} />
                ))}
              </div>
            </div>
            <div>
              <h4 className="mb-3 text-sm font-semibold uppercase tracking-wide text-text-muted">Administration</h4>
              <div className="space-y-4">
                {Object.entries(groupedAdmin).map(([module, list]) => (
                  <PermissionGroup key={module} title={module} list={list as any[]} />
                ))}
              </div>
            </div>
          </div>
        </div>
        {save.error && <p className="mt-4 text-sm text-danger">{save.error instanceof Error ? save.error.message : 'Save failed.'}</p>}
        <div className="mt-6 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setEditing(null)}>
            Cancel
          </Button>
          <Button onClick={() => save.mutate()} disabled={save.isPending || !form.name || !form.code}>
            {save.isPending ? 'Saving...' : 'Save role'}
          </Button>
        </div>
      </Modal>
    </>
  );
}
