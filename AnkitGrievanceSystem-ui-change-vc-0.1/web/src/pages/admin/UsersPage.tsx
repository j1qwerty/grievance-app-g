import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { flexRender, getCoreRowModel, getSortedRowModel, useReactTable, type SortingState } from '@tanstack/react-table';
import { ChevronDown, ChevronUp, ChevronsUpDown, Edit3, Plus } from 'lucide-react';
import { useState } from 'react';
import { z } from 'zod';
import { api, ApiError, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, Paginated } from '../../api/types';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, SearchInput, Select, StatusBadge } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
const initial = {
  organizationId: 'ORG_UP',
  jurisdictionId: '',
  designationId: '',
  managerId: '',
  username: '',
  password: '',
  newPassword: '',
  fullName: '',
  email: '',
  phone: '',
  roleIds: [] as string[],
  isActive: true,
};
type UserForm = typeof initial;
type UserField = keyof UserForm;
type UserFieldErrors = Partial<Record<UserField, string>>;
interface EligibleManagerOptions {
  managers: Array<{
    id: string;
    fullName: string;
    designationName: string;
    jurisdictionName: string;
  }>;
  fallbackUsed: boolean;
  notice: string | null;
  configuredManagerDesignationId: string | null;
  configuredManagerDesignationName: string | null;
}
const emailSchema = z.string().email();

function validateUserForm(form: UserForm, isNew: boolean): UserFieldErrors {
  const errors: UserFieldErrors = {};
  const fullName = form.fullName.trim();
  const username = form.username.trim();
  const email = form.email.trim();
  const phone = form.phone.trim();

  if (fullName.length < 2) errors.fullName = 'Enter a full name with at least 2 characters.';
  else if (fullName.length > 150) errors.fullName = 'Full name must be 150 characters or fewer.';
  if (!form.jurisdictionId) errors.jurisdictionId = 'Select a jurisdiction.';
  if (!form.designationId) errors.designationId = 'Select a designation.';
  if (!form.roleIds.length) errors.roleIds = 'Select at least one role.';
  if (email && !emailSchema.safeParse(email).success) errors.email = 'Enter a valid email address, for example name@example.com.';
  if (phone && !/^\d{10}$/.test(phone)) errors.phone = 'Enter a valid 10-digit phone number.';

  if (isNew) {
    if (username.length < 3) errors.username = 'Username must contain at least 3 characters.';
    else if (username.length > 60) errors.username = 'Username must be 60 characters or fewer.';
    if (form.password.length < 10) errors.password = 'Temporary password must contain at least 10 characters.';
    else if (form.password.length > 100) errors.password = 'Temporary password must be 100 characters or fewer.';
  } else if (form.newPassword) {
    if (form.newPassword.length < 10) errors.newPassword = 'New password must contain at least 10 characters.';
    else if (form.newPassword.length > 100) errors.newPassword = 'New password must be 100 characters or fewer.';
  }

  return errors;
}

function getBackendFieldErrors(error: unknown): UserFieldErrors {
  if (!(error instanceof ApiError) || !error.errors || typeof error.errors !== 'object' || Array.isArray(error.errors)) return {};
  const fieldErrors = (error.errors as { fieldErrors?: Record<string, unknown> }).fieldErrors;
  if (!fieldErrors || typeof fieldErrors !== 'object') return {};
  const result: UserFieldErrors = {};
  Object.entries(fieldErrors).forEach(([field, messages]) => {
    if (!(field in initial) || !Array.isArray(messages)) return;
    const message = messages.find((item): item is string => typeof item === 'string' && item.length > 0);
    if (message) result[field as UserField] = message;
  });
  return result;
}

function getSaveErrorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) return error instanceof Error ? error.message : 'Save failed.';
  const details = error.errors && typeof error.errors === 'object' && !Array.isArray(error.errors) ? (error.errors as { formErrors?: unknown }) : undefined;
  const formErrors = Array.isArray(details?.formErrors) ? details.formErrors.filter((item): item is string => typeof item === 'string' && item.length > 0) : [];
  if (formErrors.length) return formErrors.join(' ');
  if (Object.keys(getBackendFieldErrors(error)).length) return 'Please correct the highlighted fields.';
  return error.message;
}

export function UsersPage() {
  const qc = useQueryClient();
  const lookups = useLookups();
  const [search, setSearch] = useState('');
  const [editing, setEditing] = useState<any | null>(null);
  const [form, setForm] = useState<UserForm>(initial);
  const [fieldErrors, setFieldErrors] = useState<UserFieldErrors>({});
  const query = useQuery({ queryKey: ['admin-users', search], queryFn: () => api.get<ApiResponse<Paginated<any>>>(`${endpoints.admin.users}${queryString({ search, pageSize: 100 })}`).then(unwrap) });
  const managers = useQuery({
    queryKey: ['eligible-managers', form.jurisdictionId, form.designationId, editing?.id],
    enabled: Boolean(form.jurisdictionId && form.designationId && editing),
    queryFn: () =>
      api
        .get<ApiResponse<EligibleManagerOptions>>(`${endpoints.admin.eligibleManagers}${queryString({ jurisdictionId: form.jurisdictionId, designationId: form.designationId, excludeUserId: editing?.id })}`)
        .then(unwrap),
  });
  const mutation = useMutation({
    mutationFn: () =>
      editing?.new
        ? api.post(endpoints.admin.users, {
            organizationId: form.organizationId,
            jurisdictionId: form.jurisdictionId,
            designationId: form.designationId,
            managerId: form.managerId || null,
            username: form.username.trim(),
            password: form.password,
            fullName: form.fullName.trim(),
            email: form.email.trim() || undefined,
            phone: form.phone.trim() || undefined,
            roleIds: form.roleIds,
          })
        : api.put(`${endpoints.admin.users}/${editing.id}`, {
            jurisdictionId: form.jurisdictionId,
            designationId: form.designationId,
            managerId: form.managerId || null,
            fullName: form.fullName.trim(),
            email: form.email.trim(),
            phone: form.phone.trim(),
            isActive: form.isActive,
            roleIds: form.roleIds,
            newPassword: form.newPassword || undefined,
          }),
    onSuccess: () => {
      setEditing(null);
      setForm(initial);
      setFieldErrors({});
      void qc.invalidateQueries({ queryKey: ['admin-users'] });
    },
    onError: (error) => setFieldErrors((current) => ({ ...current, ...getBackendFieldErrors(error) })),
  });
  const setField = <K extends UserField>(field: K, value: UserForm[K]) => {
    setForm((current) => ({ ...current, [field]: value }));
    setFieldErrors((current) => {
      if (!current[field]) return current;
      const next = { ...current };
      delete next[field];
      return next;
    });
    if (mutation.error) mutation.reset();
  };
  const closeModal = () => {
    setEditing(null);
    setFieldErrors({});
    mutation.reset();
  };
  const saveUser = () => {
    mutation.reset();
    const errors = validateUserForm(form, Boolean(editing?.new));
    setFieldErrors(errors);
    if (Object.keys(errors).length) return;
    mutation.mutate();
  };
  const openNew = () => {
    setForm(initial);
    setFieldErrors({});
    mutation.reset();
    setEditing({ new: true });
  };
  const openEdit = async (row: any) => {
    setFieldErrors({});
    mutation.reset();
    const detail = unwrap(await api.get<ApiResponse<any>>(`${endpoints.admin.users}/${row.id}`));
    setForm({
      organizationId: detail.organization_id,
      jurisdictionId: detail.jurisdiction_id,
      designationId: detail.designation_id,
      managerId: detail.manager_id ?? '',
      username: detail.username,
      password: '',
      newPassword: '',
      fullName: detail.full_name,
      email: detail.email ?? '',
      phone: detail.phone ?? '',
      roleIds: detail.roles.map((r: any) => r.id),
      isActive: Boolean(detail.is_active),
    });
    setEditing(detail);
  };
  const [sorting, setSorting] = useState<SortingState>([]);
  const columns = [
    {
      accessorKey: 'fullName',
      header: 'User',
      cell: (info: any) => (
        <>
          <strong className="text-text">{info.getValue()}</strong>
          <p className="text-xs text-text-muted">
            {info.row.original.username} | {info.row.original.email ?? info.row.original.phone ?? 'No contact'}
          </p>
        </>
      ),
    },
    {
      accessorKey: 'designationName',
      header: 'Designation',
      cell: (info: any) => (
        <>
          {info.getValue()}
          <p className="text-xs text-text-muted">Rank {info.row.original.rankLevel}</p>
        </>
      ),
    },
    { accessorKey: 'jurisdictionName', header: 'Jurisdiction' },
    { accessorKey: 'roleCodes', header: 'Roles', cell: (info: any) => <span className="text-xs">{info.getValue() ?? 'None'}</span> },
    { accessorKey: 'isActive', header: 'Status', cell: (info: any) => <StatusBadge status={info.getValue() ? 'ACTIVE' : 'INACTIVE'} /> },
    {
      accessorKey: 'lastLoginAt',
      header: 'Last login',
      cell: (info: any) => <span className="text-xs text-text-muted">{info.getValue() ? new Date(info.getValue()).toLocaleString('en-IN') : 'Never'}</span>,
    },
    {
      id: 'actions',
      header: 'Action',
      enableSorting: false,
      cell: (info: any) => {
        const u = info.row.original;
        return u.canEdit === false ? (
          <span className="text-xs text-text-muted">Current user</span>
        ) : (
          <Button variant="ghost" onClick={() => void openEdit(u)}>
            <Edit3 size={15} />
            Edit
          </Button>
        );
      },
    },
  ];
  const table = useReactTable({
    data: query.data?.items ?? [],
    columns,
    state: { sorting },
    onSortingChange: setSorting,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
  });
  return (
    <>
      <PageHeader
        title="Users and reporting hierarchy"
        description="Create internal users, assign designation and roles, and select an officer from the configured reporting designation, with higher-authority fallback when that officer is unavailable."
        helpKey="admin.designations"
        actions={
          <Button onClick={openNew}>
            <Plus size={16} />
            Create user
          </Button>
        }
      />
      <div className="mb-4 max-w-md">
        <SearchInput value={search} onChange={setSearch} placeholder="Name, username, email, or phone" />
      </div>
      {query.isLoading ? (
        <LoadingScreen />
      ) : query.error ? (
        <ErrorState error={query.error} />
      ) : query.data?.items.length ? (
        <Card className="overflow-x-auto p-0">
          <table className="w-full min-w-[900px] text-left text-sm">
            <thead className="bg-surface-muted">
              {table.getHeaderGroups().map((group) => (
                <tr key={group.id}>
                  {group.headers.map((header) => (
                    <th key={header.id} className="border-b border-border px-4 py-3 text-text-muted">
                      <button className="flex items-center gap-1" onClick={header.column.getToggleSortingHandler()} disabled={!header.column.getCanSort()}>
                        {flexRender(header.column.columnDef.header, header.getContext())}
                        {header.column.getCanSort() &&
                          (header.column.getIsSorted() === 'asc' ? <ChevronUp size={14} /> : header.column.getIsSorted() === 'desc' ? <ChevronDown size={14} /> : <ChevronsUpDown size={14} />)}
                      </button>
                    </th>
                  ))}
                </tr>
              ))}
            </thead>
            <tbody className="divide-y divide-border">
              {table.getRowModel().rows.map((row) => (
                <tr key={row.id} className="hover:bg-surface-muted">
                  {row.getVisibleCells().map((cell) => (
                    <td key={cell.id} className="px-4 py-3 text-text">
                      {flexRender(cell.column.columnDef.cell, cell.getContext())}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </Card>
      ) : (
        <EmptyState action={<Button onClick={openNew}>Create first user</Button>} />
      )}
      <Modal
        open={Boolean(editing)}
        title={editing?.new ? 'Create user' : 'Edit user'}
        description="Manager choices use the designation's configured reporting level first. Higher authorities appear only when a fallback is required."
        onClose={closeModal}
        size="lg"
      >
        <div className="grid gap-4 md:grid-cols-2">
          <Input label="Full name" required value={form.fullName} error={fieldErrors.fullName} onChange={(e) => setField('fullName', e.target.value)} />
          <Input label="Username" required disabled={!editing?.new} value={form.username} error={fieldErrors.username} onChange={(e) => setField('username', e.target.value)} />
          <Input label="Email" type="email" value={form.email} error={fieldErrors.email} onChange={(e) => setField('email', e.target.value)} />
          <Input label="Phone" inputMode="numeric" maxLength={10} value={form.phone} error={fieldErrors.phone} onChange={(e) => setField('phone', e.target.value)} />
          <Select
            label="Jurisdiction"
            required
            value={form.jurisdictionId}
            error={fieldErrors.jurisdictionId}
            onChange={(e) => {
              setField('jurisdictionId', e.target.value);
              setField('managerId', '');
            }}
          >
            <option value="">Select jurisdiction</option>
            {lookups.data?.jurisdictions.map((x: any) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
          </Select>
          <Select
            label="Designation"
            required
            helpKey="admin.designations"
            value={form.designationId}
            error={fieldErrors.designationId}
            onChange={(e) => {
              setField('designationId', e.target.value);
              setField('managerId', '');
            }}
          >
            <option value="">Select designation</option>
            {lookups.data?.designations.map((x: any) => (
              <option key={x.id} value={x.id}>
                {x.name} - rank {x.rankLevel}
              </option>
            ))}
          </Select>
          <div>
            <Select
              label="Reporting manager"
              value={form.managerId}
              error={fieldErrors.managerId ?? (managers.error instanceof Error ? managers.error.message : undefined)}
              onChange={(e) => setField('managerId', e.target.value)}
            >
              <option value="">{managers.isLoading ? 'Loading managers...' : 'No manager / top level'}</option>
              {managers.data?.managers.map((manager) => (
                <option key={manager.id} value={manager.id}>
                  {manager.fullName} - {manager.designationName} ({manager.jurisdictionName})
                </option>
              ))}
            </Select>
            {managers.data?.notice && (
              <p role="status" className="mt-2 rounded-[var(--radius)] border border-warning bg-warning-soft/40 p-3 text-xs leading-5 text-warning">
                {managers.data.notice}
              </p>
            )}
          </div>
          {editing?.new ? (
            <Input label="Temporary password" required type="password" value={form.password} error={fieldErrors.password} onChange={(e) => setField('password', e.target.value)} />
          ) : (
            <Input
              label="New password"
              type="password"
              placeholder="Leave blank to keep current"
              value={form.newPassword}
              error={fieldErrors.newPassword}
              onChange={(e) => setField('newPassword', e.target.value)}
            />
          )}
          <div className="md:col-span-2">
            <p className="mb-2 text-sm font-medium text-text">Roles</p>
            <div className={`grid gap-2 rounded-[var(--radius)] border p-3 sm:grid-cols-2 ${fieldErrors.roleIds ? 'border-danger' : 'border-border'}`} aria-invalid={Boolean(fieldErrors.roleIds)}>
              {lookups.data?.roles.map((role: any) => (
                <label key={role.id} className="flex items-center gap-2 text-sm text-text">
                  <input
                    type="checkbox"
                    checked={form.roleIds.includes(role.id)}
                    onChange={(e) => setField('roleIds', e.target.checked ? [...form.roleIds, role.id] : form.roleIds.filter((x: string) => x !== role.id))}
                  />
                  {role.name}
                </label>
              ))}
            </div>
            {fieldErrors.roleIds && <p className="mt-1 text-xs text-danger">{fieldErrors.roleIds}</p>}
          </div>
          {!editing?.new && (
            <label className="flex items-center gap-2 text-sm text-text">
              <input type="checkbox" checked={form.isActive} onChange={(e) => setField('isActive', e.target.checked)} />
              Active account
            </label>
          )}
        </div>
        {mutation.error && <p className="mt-4 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{getSaveErrorMessage(mutation.error)}</p>}
        <div className="mt-6 flex justify-end gap-2">
          <Button variant="secondary" onClick={closeModal}>
            Cancel
          </Button>
          <Button onClick={saveUser} disabled={mutation.isPending}>
            {mutation.isPending ? 'Saving...' : 'Save user'}
          </Button>
        </div>
      </Modal>
    </>
  );
}
