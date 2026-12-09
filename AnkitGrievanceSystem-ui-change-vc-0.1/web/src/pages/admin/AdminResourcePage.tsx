import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { flexRender, getCoreRowModel, getSortedRowModel, useReactTable, type SortingState } from '@tanstack/react-table';
import { ChevronDown, ChevronUp, ChevronsUpDown, Edit3, Plus } from 'lucide-react';
import { useMemo, useState } from 'react';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse } from '../../api/types';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';

type Resource = 'organizations' | 'jurisdictions' | 'designations' | 'categories' | 'priorities' | 'routingRules' | 'escalationRules' | 'notificationTemplates';
type Field = {
  name: string;
  label: string;
  type: 'text' | 'number' | 'textarea' | 'boolean' | 'select';
  required?: boolean;
  options?: string;
  helpKey?: string;
};
type Config = {
  title: string;
  description: string;
  helpKey?: string;
  endpoint: string;
  columns: [string, string][];
  fields: Field[];
  defaults: Record<string, any>;
  fromRow: (row: any) => Record<string, any>;
  toPayload: (form: Record<string, any>, lookups: any) => Record<string, any>;
};
const configs: Record<Resource, Config> = {
  organizations: {
    title: 'Organisation profile',
    description: 'Configure the organisation represented by this grievance platform.',
    endpoint: endpoints.admin.organizations,
    columns: [
      ['name', 'Name'],
      ['code', 'Code'],
      ['state_code', 'State code'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'name', label: 'Organisation name', type: 'text', required: true },
      { name: 'code', label: 'Organisation code', type: 'text', required: true },
      { name: 'stateCode', label: 'State code', type: 'text' },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: { name: '', code: '', stateCode: 'UP', isActive: true },
    fromRow: (r) => ({ name: r.name, code: r.code, stateCode: r.state_code ?? '', isActive: Boolean(r.is_active) }),
    toPayload: (f) => f,
  },
  jurisdictions: {
    title: 'Jurisdictions',
    description: 'Configure state, district, division, block, office, or other geographic/administrative units. These are not departments.',
    endpoint: endpoints.admin.jurisdictions,
    columns: [
      ['name', 'Name'],
      ['code', 'Code'],
      ['unit_type', 'Type'],
      ['parent_name', 'Parent'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'organizationId', label: 'Organisation', type: 'select', options: 'organizations', required: true },
      { name: 'parentId', label: 'Parent jurisdiction', type: 'select', options: 'jurisdictions' },
      { name: 'name', label: 'Name', type: 'text', required: true },
      { name: 'code', label: 'Code', type: 'text', required: true },
      { name: 'unitType', label: 'Unit type', type: 'select', options: 'unitTypes', required: true },
      { name: 'stateCode', label: 'State code', type: 'text' },
      { name: 'districtCode', label: 'District code', type: 'text' },
      { name: 'sortOrder', label: 'Sort order', type: 'number' },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: { organizationId: 'ORG_UP', parentId: 'JUR_UP', unitType: 'DISTRICT', stateCode: 'UP', sortOrder: 0, isActive: true },
    fromRow: (r) => ({
      organizationId: r.organization_id,
      parentId: r.parent_id ?? '',
      name: r.name,
      code: r.code,
      unitType: r.unit_type,
      stateCode: r.state_code ?? '',
      districtCode: r.district_code ?? '',
      sortOrder: r.sort_order,
      isActive: Boolean(r.is_active),
    }),
    toPayload: (f) => ({ ...f, parentId: f.parentId || null, sortOrder: Number(f.sortOrder) }),
  },
  designations: {
    title: 'Designations and levels',
    description: 'Define designation rank independently for each organisational model. Higher rank levels are eligible managers for lower designations.',
    helpKey: 'admin.designations',
    endpoint: endpoints.admin.designations,
    columns: [
      ['name', 'Name'],
      ['code', 'Code'],
      ['rank_level', 'Rank level'],
      ['manager_designation_name', 'Reports to designation'],
      ['scope_type', 'Scope'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'organizationId', label: 'Organisation', type: 'select', options: 'organizations', required: true },
      { name: 'name', label: 'Designation name', type: 'text', required: true },
      { name: 'code', label: 'Code', type: 'text', required: true },
      { name: 'rankLevel', label: 'Rank level', type: 'number', required: true, helpKey: 'admin.designations' },
      { name: 'managerDesignationId', label: 'Reports to designation', type: 'select', options: 'designations', helpKey: 'admin.designations' },
      { name: 'scopeType', label: 'Scope type', type: 'select', options: 'scopeTypes', required: true },
      { name: 'description', label: 'Description', type: 'textarea' },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: { organizationId: 'ORG_UP', rankLevel: 10, scopeType: 'DISTRICT', isActive: true },
    fromRow: (r) => ({
      organizationId: r.organization_id,
      name: r.name,
      code: r.code,
      rankLevel: r.rank_level,
      managerDesignationId: r.manager_designation_id ?? '',
      scopeType: r.scope_type,
      description: r.description ?? '',
      isActive: Boolean(r.is_active),
    }),
    toPayload: (f) => ({ ...f, managerDesignationId: f.managerDesignationId || null, rankLevel: Number(f.rankLevel) }),
  },
  categories: {
    title: 'Service categories',
    description: 'Create a public category tree used for classification and routing. Service responsibility comes from category rules, not a department master.',
    endpoint: endpoints.admin.categories,
    columns: [
      ['name', 'Name'],
      ['code', 'Code'],
      ['parent_name', 'Parent'],
      ['level', 'Level'],
      ['public_label', 'Public label'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'organizationId', label: 'Organisation', type: 'select', options: 'organizations', required: true },
      { name: 'parentId', label: 'Parent category', type: 'select', options: 'categories' },
      { name: 'name', label: 'Category name', type: 'text', required: true },
      { name: 'code', label: 'Code', type: 'text', required: true },
      { name: 'publicLabel', label: 'Public label', type: 'text' },
      { name: 'description', label: 'Description', type: 'textarea' },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: { organizationId: 'ORG_UP', parentId: '', isActive: true },
    fromRow: (r) => ({
      organizationId: r.organization_id,
      parentId: r.parent_id ?? '',
      name: r.name,
      code: r.code,
      publicLabel: r.public_label ?? '',
      description: r.description ?? '',
      isActive: Boolean(r.is_active),
    }),
    toPayload: (f) => ({ ...f, parentId: f.parentId || null }),
  },
  priorities: {
    title: 'Priority and SLA',
    description: 'Configure the public resolution deadline and near-breach warning window for each priority.',
    endpoint: endpoints.admin.priorities,
    columns: [
      ['name', 'Name'],
      ['code', 'Code'],
      ['sla_hours', 'SLA hours'],
      ['warning_hours', 'Warning hours'],
      ['sort_order', 'Order'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'organizationId', label: 'Organisation', type: 'select', options: 'organizations', required: true },
      { name: 'name', label: 'Priority name', type: 'text', required: true },
      { name: 'code', label: 'Code', type: 'text', required: true },
      { name: 'slaHours', label: 'SLA hours', type: 'number', required: true, helpKey: 'case.sla' },
      { name: 'warningHours', label: 'Near-breach warning hours', type: 'number', required: true },
      { name: 'sortOrder', label: 'Sort order', type: 'number' },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: { organizationId: 'ORG_UP', slaHours: 72, warningHours: 12, sortOrder: 0, isActive: true },
    fromRow: (r) => ({ organizationId: r.organization_id, name: r.name, code: r.code, slaHours: r.sla_hours, warningHours: r.warning_hours, sortOrder: r.sort_order, isActive: Boolean(r.is_active) }),
    toPayload: (f) => ({ ...f, slaHours: Number(f.slaHours), warningHours: Number(f.warningHours), sortOrder: Number(f.sortOrder) }),
  },
  routingRules: {
    title: 'Category routing rules',
    description:
      'This page lets you create rules that decide which officer will handle a grievance automatically when a citizen submits it.\n\nHow to set up a rule:\n1. Choose the Organisation this rule applies to.\n2. Optionally select a Jurisdiction (district), Category (service type), and Priority. Leave any of these blank to match all grievances regardless of that field.\n3. Decide who should get the grievance \u2014 choose a Designation (e.g. "District Magistrate"), a Role (e.g. "Grievance Officer"), or a specific named person.\n4. Set a Rule Weight. When multiple rules could match, the one with higher weight takes priority.\n5. If this type of grievance needs a faster or slower resolution time than the standard priority allows, enter SLA override hours.\n6. Turn the rule Active when ready.\n\nHow rules work:\n- When a citizen files a grievance, the system looks at all active rules.\n- It picks the rule that matches the grievance most closely (more specific conditions beat general ones).\n- If two rules are equally specific, the one with higher weight wins.\n- The grievance is then assigned to the officer identified by the winning rule.\n\nExample:\nYou want all "Road Repair" complaints in "Lucknow District" marked as "High" priority to go directly to the "Chief Engineer" (Designation).\n- Set Jurisdiction = Lucknow District\n- Set Category = Road Repair\n- Set Priority = High\n- Set Target Designation = Chief Engineer\n- Set Weight = 100\nNow whenever someone files a high-priority road repair complaint in Lucknow, it will automatically reach the Chief Engineer without anyone having to assign it manually.',
    helpKey: 'admin.routing',
    endpoint: endpoints.admin.routingRules,
    columns: [
      ['jurisdiction_name', 'Jurisdiction'],
      ['category_name', 'Category'],
      ['priority_name', 'Priority'],
      ['target_designation_name', 'Designation target'],
      ['target_role_name', 'Role target'],
      ['target_user_name', 'User target'],
      ['weight', 'Weight'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'organizationId', label: 'Organisation', type: 'select', options: 'organizations', required: true },
      { name: 'jurisdictionId', label: 'Jurisdiction (blank = any)', type: 'select', options: 'jurisdictions' },
      { name: 'categoryId', label: 'Category (blank = any)', type: 'select', options: 'categories' },
      { name: 'priorityId', label: 'Priority (blank = any)', type: 'select', options: 'priorities' },
      { name: 'targetDesignationId', label: 'Target designation', type: 'select', options: 'designations', helpKey: 'admin.routing' },
      // { name: 'targetRoleId', label: 'Target role', type: 'select', options: 'roles' },
      { name: 'targetUserId', label: 'Named target user', type: 'select', options: 'users' },
      { name: 'slaOverrideHours', label: 'SLA override hours', type: 'number' },
      { name: 'weight', label: 'Rule weight', type: 'number', required: true },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: { organizationId: 'ORG_UP', weight: 100, isActive: true },
    fromRow: (r) => ({
      organizationId: r.organization_id,
      jurisdictionId: r.jurisdiction_id ?? '',
      categoryId: r.category_id ?? '',
      priorityId: r.priority_id ?? '',
      targetDesignationId: r.target_designation_id ?? '',
      targetRoleId: r.target_role_id ?? '',
      targetUserId: r.target_user_id ?? '',
      slaOverrideHours: r.sla_override_hours ?? '',
      weight: r.weight,
      isActive: Boolean(r.is_active),
    }),
    toPayload: (f) => ({
      ...f,
      jurisdictionId: f.jurisdictionId || null,
      categoryId: f.categoryId || null,
      priorityId: f.priorityId || null,
      targetDesignationId: f.targetDesignationId || null,
      targetRoleId: f.targetRoleId || null,
      targetUserId: f.targetUserId || null,
      slaOverrideHours: f.slaOverrideHours ? Number(f.slaOverrideHours) : null,
      weight: Number(f.weight),
    }),
  },
  escalationRules: {
    title: 'Automatic escalation rules',
    description:
      'This page lets you create rules that automatically move a grievance to a higher-ranking officer if it is not resolved within the expected time (SLA deadline).\n\nHow to set up a rule:\n1. Choose the Organisation this rule applies to.\n2. Optionally select a Jurisdiction, Category, or Priority to limit when this rule triggers. Leave blank to apply to all.\n3. From Escalation Level: The current level at which this rule should activate. Level 0 means freshly assigned grievances.\n4. To Escalation Level: The level the grievance should move up to.\n5. Minutes after SLA breach: How long after the deadline passes should this rule kick in? Set 0 for immediate escalation.\n6. Target Type: Choose who the grievance should go to:\n   - Manager - The current officer\u2019s reporting manager\n   - Designation - Anyone holding a specific designation\n   - Role - Anyone assigned to a specific role\n   - User - A specific named person\n7. Maximum Escalation Level: The highest level this rule can push a grievance.\n8. Allow Repeat: If checked, this rule can escalate the same grievance again if conditions are met later.\n9. Public Escalation Message: What citizens will see when their grievance gets escalated.\n10. Turn the rule Active when ready.\n\nHow rules work:\n- The system checks for overdue grievances at regular intervals.\n- For each overdue grievance, it looks for a matching active escalation rule.\n- The most specific matching rule is applied.\n- The grievance is moved to the designated higher authority, and the citizen is notified.\n\nExample:\nYou want any "Road Repair" grievance in "Lucknow District" that is overdue by more than 2 days (2880 minutes) to go from Level 0 to Level 1 and be assigned to the "District Magistrate" (Designation).\n- Set Jurisdiction = Lucknow District\n- Set Category = Road Repair\n- Set From Escalation Level = 0\n- Set To Escalation Level = 1\n- Set Minutes after SLA breach = 2880\n- Set Target Type = Designation\n- Set Target Designation = District Magistrate\n- Set Max Escalation Level = 5\n- Set Public Message = "Your complaint has been escalated to the District Magistrate for priority attention."\nNow if a road repair complaint in Lucknow is not resolved within its SLA, after 2 days it will automatically be escalated to the District Magistrate.',
    helpKey: 'case.escalation',
    endpoint: endpoints.admin.escalationRules,
    columns: [
      ['from_escalation_level', 'From level'],
      ['to_escalation_level', 'To level'],
      ['after_breach_minutes', 'Minutes after breach'],
      ['target_type', 'Target type'],
      ['target_designation_name', 'Designation'],
      ['target_role_name', 'Role'],
      ['target_user_name', 'User'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'organizationId', label: 'Organisation', type: 'select', options: 'organizations', required: true },
      { name: 'jurisdictionId', label: 'Jurisdiction (blank = any)', type: 'select', options: 'jurisdictions' },
      { name: 'categoryId', label: 'Category (blank = any)', type: 'select', options: 'categories' },
      { name: 'priorityId', label: 'Priority (blank = any)', type: 'select', options: 'priorities' },
      { name: 'fromEscalationLevel', label: 'From escalation level', type: 'number', required: true },
      { name: 'toEscalationLevel', label: 'To escalation level', type: 'number', required: true },
      { name: 'afterBreachMinutes', label: 'Minutes after SLA breach', type: 'number', required: true },
      { name: 'targetType', label: 'Target type', type: 'select', options: 'targetTypes', required: true },
      { name: 'targetDesignationId', label: 'Target designation', type: 'select', options: 'designations' },
      { name: 'targetRoleId', label: 'Target role', type: 'select', options: 'roles' },
      { name: 'targetUserId', label: 'Target user', type: 'select', options: 'users' },
      { name: 'maxEscalationLevel', label: 'Maximum escalation level', type: 'number', required: true },
      { name: 'repeatAllowed', label: 'Allow repeat', type: 'boolean' },
      { name: 'publicMessage', label: 'Public escalation message', type: 'textarea', required: true },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: {
      organizationId: 'ORG_UP',
      fromEscalationLevel: 0,
      toEscalationLevel: 1,
      afterBreachMinutes: 0,
      targetType: 'MANAGER',
      maxEscalationLevel: 3,
      repeatAllowed: false,
      publicMessage: 'Your grievance has been escalated to a higher authority for further action.',
      isActive: true,
    },
    fromRow: (r) => ({
      organizationId: r.organization_id,
      jurisdictionId: r.jurisdiction_id ?? '',
      categoryId: r.category_id ?? '',
      priorityId: r.priority_id ?? '',
      fromEscalationLevel: r.from_escalation_level,
      toEscalationLevel: r.to_escalation_level,
      afterBreachMinutes: r.after_breach_minutes,
      targetType: r.target_type,
      targetDesignationId: r.target_designation_id ?? '',
      targetRoleId: r.target_role_id ?? '',
      targetUserId: r.target_user_id ?? '',
      maxEscalationLevel: r.max_escalation_level,
      repeatAllowed: Boolean(r.repeat_allowed),
      publicMessage: r.public_message,
      isActive: Boolean(r.is_active),
    }),
    toPayload: (f) => ({
      ...f,
      jurisdictionId: f.jurisdictionId || null,
      categoryId: f.categoryId || null,
      priorityId: f.priorityId || null,
      targetDesignationId: f.targetDesignationId || null,
      targetRoleId: f.targetRoleId || null,
      targetUserId: f.targetUserId || null,
      fromEscalationLevel: Number(f.fromEscalationLevel),
      toEscalationLevel: Number(f.toEscalationLevel),
      afterBreachMinutes: Number(f.afterBreachMinutes),
      maxEscalationLevel: Number(f.maxEscalationLevel),
    }),
  },
  notificationTemplates: {
    title: 'Notification templates',
    description: 'Configure in-app, email, and SMS message templates for grievance workflow events.',
    endpoint: endpoints.admin.notificationTemplates,
    columns: [
      ['event_code', 'Event'],
      ['channel', 'Channel'],
      ['title_template', 'Title'],
      ['body_template', 'Message'],
      ['is_active', 'Status'],
    ],
    fields: [
      { name: 'organizationId', label: 'Organisation', type: 'select', options: 'organizations', required: true },
      { name: 'eventCode', label: 'Event code', type: 'text', required: true },
      { name: 'channel', label: 'Channel', type: 'select', options: 'channels', required: true },
      { name: 'titleTemplate', label: 'Title template', type: 'text', required: true },
      { name: 'bodyTemplate', label: 'Body template', type: 'textarea', required: true },
      { name: 'isActive', label: 'Active', type: 'boolean' },
    ],
    defaults: { organizationId: 'ORG_UP', channel: 'IN_APP', isActive: true },
    fromRow: (r) => ({
      organizationId: r.organization_id,
      eventCode: r.event_code,
      channel: r.channel,
      titleTemplate: r.title_template,
      bodyTemplate: r.body_template,
      isActive: Boolean(r.is_active),
    }),
    toPayload: (f) => f,
  },
};
export function AdminResourcePage({ resource }: { resource: Resource }) {
  const config = configs[resource];
  const lookups = useLookups();
  const qc = useQueryClient();
  const [editing, setEditing] = useState<any | null>(null);
  const [form, setForm] = useState<Record<string, any>>(config.defaults);
  const query = useQuery({ queryKey: ['admin-resource', resource], queryFn: () => api.get<ApiResponse<any[]>>(config.endpoint).then(unwrap) });
  const userJurisdictionId = resource === 'routingRules' ? form.jurisdictionId : undefined;
  const userDesignationId = resource === 'routingRules' ? form.targetDesignationId : undefined;
  const users = useQuery({
    queryKey: ['admin-resource-users-options', resource, userJurisdictionId ?? '', userDesignationId ?? ''],
    enabled: resource === 'routingRules' || resource === 'escalationRules',
    queryFn: () =>
      api
        .get<ApiResponse<any>>(
          `${endpoints.admin.users}${queryString({
            pageSize: 100,
            isActive: true,
            jurisdictionId: userJurisdictionId,
            designationId: userDesignationId,
          })}`,
        )
        .then(unwrap),
  });
  const options = useMemo(
    () => ({
      ...lookups.data,
      unitTypes: ['STATE', 'DISTRICT', 'DIVISION', 'BLOCK', 'OFFICE', 'OTHER'],
      scopeTypes: ['STATE', 'DISTRICT', 'LOCAL', 'ANY'],
      targetTypes: ['MANAGER', 'DESIGNATION', 'ROLE', 'USER'],
      channels: ['IN_APP', 'EMAIL', 'SMS'],
      users: users.data?.items ?? [],
    }),
    [lookups.data, users.data],
  );
  const mutation = useMutation({
    mutationFn: () => (editing?.id ? api.put(`${config.endpoint}/${editing.id}`, config.toPayload(form, lookups.data)) : api.post(config.endpoint, config.toPayload(form, lookups.data))),
    onSuccess: () => {
      setEditing(null);
      setForm(config.defaults);
      void qc.invalidateQueries({ queryKey: ['admin-resource', resource] });
    },
  });
  const openNew = () => {
    setEditing({ new: true });
    setForm(config.defaults);
  };
  const openEdit = (row: any) => {
    setEditing(row);
    setForm(config.fromRow(row));
  };
  const setFieldValue = (fieldName: string, value: any) => {
    setForm((current) => ({
      ...current,
      [fieldName]: value,
      ...(resource === 'routingRules' && (fieldName === 'jurisdictionId' || fieldName === 'targetDesignationId') ? { targetUserId: '' } : {}),
    }));
  };
  const [sorting, setSorting] = useState<SortingState>([]);
  const columns: any[] = [
    ...config.columns.map(([key, label]) => ({
      accessorKey: key,
      header: label,
      ...(key === 'is_active' ? { cell: (info: any) => <StatusBadge status={info.getValue() ? 'ACTIVE' : 'INACTIVE'} /> } : {}),
    })),
    {
      id: 'actions',
      header: 'Action',
      enableSorting: false,
      cell: (info: any) => {
        const row = info.row.original;
        return row.can_edit === false ? (
          <span className="text-xs text-text-muted">Restricted</span>
        ) : (
          <Button variant="ghost" onClick={() => openEdit(row)}>
            <Edit3 size={15} />
            Edit
          </Button>
        );
      },
    },
  ];
  const table = useReactTable({
    data: query.data ?? [],
    columns,
    state: { sorting },
    onSortingChange: setSorting,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
  });
  return (
    <>
      <PageHeader
        title={config.title}
        description={config.description}
        helpKey={config.helpKey}
        actions={
          <Button onClick={openNew}>
            <Plus size={16} />
            Add record
          </Button>
        }
      />
      {query.isLoading ? (
        <LoadingScreen />
      ) : query.error ? (
        <ErrorState error={query.error} />
      ) : query.data?.length ? (
        <Card className="overflow-x-auto p-0">
          <table className="w-full min-w-[760px] text-left text-sm">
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
        <EmptyState action={<Button onClick={openNew}>Add first record</Button>} />
      )}
      <Modal
        open={Boolean(editing)}
        title={`${editing?.new ? 'Add' : 'Edit'} ${config.title.toLowerCase()}`}
        description="Fields are validated again by the backend before persistence."
        onClose={() => setEditing(null)}
        size="lg"
      >
        <div className="grid gap-4 md:grid-cols-2">
          {config.fields.map((field) => (
            <DynamicField
              key={field.name}
              field={field}
              value={form[field.name]}
              setValue={(value) => setFieldValue(field.name, value)}
              options={(options as any)[field.options ?? ''] ?? []}
            />
          ))}
        </div>
        {mutation.error && <p className="mt-4 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{mutation.error instanceof Error ? mutation.error.message : 'Save failed.'}</p>}
        <div className="mt-6 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setEditing(null)}>
            Cancel
          </Button>
          <Button onClick={() => mutation.mutate()} disabled={mutation.isPending}>
            {mutation.isPending ? 'Saving...' : 'Save record'}
          </Button>
        </div>
      </Modal>
    </>
  );
}
function DynamicField({ field, value, setValue, options }: { field: Field; value: any; setValue: (v: any) => void; options: any[] }) {
  if (field.type === 'boolean')
    return (
      <label className="flex items-center gap-2 self-end rounded-[var(--radius)] border border-border bg-surface-muted px-4 py-3 text-sm text-text">
        <input type="checkbox" checked={Boolean(value)} onChange={(e) => setValue(e.target.checked)} />
        {field.label}
      </label>
    );
  if (field.type === 'textarea')
    return (
      <div className="md:col-span-2">
        <Textarea label={field.label} required={field.required} helpKey={field.helpKey} value={value ?? ''} onChange={(e) => setValue(e.target.value)} />
      </div>
    );
  if (field.type === 'select')
    return (
      <Select label={field.label} required={field.required} helpKey={field.helpKey} value={value ?? ''} onChange={(e) => setValue(e.target.value)}>
        <option value="">Select or leave blank</option>
        {options.map((x: any) =>
          typeof x === 'string' ? (
            <option key={x} value={x}>
              {x.replaceAll('_', ' ')}
            </option>
          ) : (
            <option key={x.id} value={x.id}>
              {x.fullName ?? x.name}
              {x.level ? ` (level ${x.level})` : ''}
            </option>
          ),
        )}
      </Select>
    );
  return (
    <Input label={field.label} required={field.required} helpKey={field.helpKey} type={field.type === 'number' ? 'number' : 'text'} value={value ?? ''} onChange={(e) => setValue(e.target.value)} />
  );
}
