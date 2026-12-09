import { useQuery } from '@tanstack/react-query';
import { flexRender, getCoreRowModel, getSortedRowModel, useReactTable, type SortingState } from '@tanstack/react-table';
import { ChevronDown, ChevronUp, ChevronsUpDown } from 'lucide-react';
import { useState } from 'react';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, Paginated } from '../../api/types';
import { Card, ErrorState, Input, LoadingScreen, PageHeader, Select, StatusBadge } from '../../components/ui';
import { formatDate, text } from '../../utils/format';
export function AuditLogsPage() {
  const [filters, setFilters] = useState({ action: '', entityType: '', outcome: '', dateFrom: '', dateTo: '' });
  const query = useQuery({
    queryKey: ['audit', filters],
    queryFn: () => api.get<ApiResponse<Paginated<any>>>(`${endpoints.admin.auditLogs}${queryString({ ...filters, pageSize: 100 })}`).then(unwrap),
  });
  const [sorting, setSorting] = useState<SortingState>([]);
  const columns = [
    { accessorKey: 'created_at', header: 'Time', cell: (info: any) => <span className="text-xs">{formatDate(info.getValue())}</span> },
    { accessorKey: 'internal_user_name', header: 'User', cell: (info: any) => info.row.original.internal_user_name ?? info.row.original.public_user_name ?? 'System' },
    { accessorKey: 'action', header: 'Action', cell: (info: any) => <span className="font-medium">{info.getValue()}</span> },
    {
      accessorKey: 'entity_type',
      header: 'Entity',
      cell: (info: any) => (
        <>
          {text(info.getValue())}
          <p className="text-xs text-text-muted">{info.row.original.entity_id}</p>
        </>
      ),
    },
    { accessorKey: 'outcome', header: 'Outcome', cell: (info: any) => <StatusBadge status={info.getValue()} /> },
    { accessorKey: 'ip_address', header: 'IP', cell: (info: any) => <span className="text-xs">{info.getValue()}</span> },
    { accessorKey: 'correlation_id', header: 'Correlation', cell: (info: any) => <span className="text-xs">{info.getValue()}</span> },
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
      <PageHeader title="Audit logs" description="Security and operational trace for authentication, configuration, case movement, document access, and reports." />
      <Card className="mb-5">
        <div className="grid gap-3 md:grid-cols-5">
          <Input placeholder="Action code" value={filters.action} onChange={(e) => setFilters({ ...filters, action: e.target.value })} />
          <Input placeholder="Entity type" value={filters.entityType} onChange={(e) => setFilters({ ...filters, entityType: e.target.value })} />
          <Select value={filters.outcome} onChange={(e) => setFilters({ ...filters, outcome: e.target.value })}>
            <option value="">All outcomes</option>
            <option value="SUCCESS">Success</option>
            <option value="FAILURE">Failure</option>
          </Select>
          <Input type="date" value={filters.dateFrom} onChange={(e) => setFilters({ ...filters, dateFrom: e.target.value })} />
          <Input type="date" value={filters.dateTo} onChange={(e) => setFilters({ ...filters, dateTo: e.target.value })} />
        </div>
      </Card>
      {query.isLoading ? (
        <LoadingScreen />
      ) : query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <Card className="overflow-x-auto p-0">
          <table className="w-full min-w-[1000px] text-left text-sm">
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
                <tr key={row.id}>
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
      )}
    </>
  );
}
