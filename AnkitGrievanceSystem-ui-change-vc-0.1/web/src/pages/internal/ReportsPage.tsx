import { createColumnHelper } from '@tanstack/react-table';
import { useQuery } from '@tanstack/react-query';
import { Download, FileSpreadsheet, FileText } from 'lucide-react';
import { useState } from 'react';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseListItem, Paginated } from '../../api/types';
import { CaseFilters, emptyCaseFilters } from '../../components/Filters';
import { DataTable } from '../../components/DataTable';
import { ReportSchedulesPanel } from '../../components/ReportSchedulesPanel';
import { Button, Card, ErrorState, LoadingScreen, MetricCard, PageHeader, StatusBadge } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
import { formatDate } from '../../utils/format';
const ch = createColumnHelper<CaseListItem>();
export function ReportsPage() {
  const [filters, setFilters] = useState(emptyCaseFilters);
  const lookups = useLookups();
  const qs = queryString({ ...filters, pageSize: 100 } as unknown as Record<string, unknown>);
  const list = useQuery({ queryKey: ['reports-cases', filters], queryFn: () => api.get<ApiResponse<Paginated<CaseListItem>>>(`${endpoints.reports.cases}${qs}`).then(unwrap) });
  const summary = useQuery({
    queryKey: ['reports-summary', filters],
    queryFn: () => api.get<ApiResponse<any>>(`${endpoints.reports.summary}${queryString(filters as unknown as Record<string, unknown>)}`).then(unwrap),
  });
  const columns = [
    ch.accessor('referenceNo', { header: 'Reference' }),
    ch.accessor('title', { header: 'Title' }),
    ch.accessor('status', { header: 'Status', cell: (x) => <StatusBadge status={x.getValue()} /> }),
    ch.accessor('jurisdictionName', { header: 'Jurisdiction' }),
    ch.accessor('categoryName', { header: 'Category' }),
    ch.accessor('priorityName', { header: 'Priority' }),
    ch.accessor('assigneeName', { header: 'Assignee' }),
    ch.accessor('createdAt', { header: 'Created', cell: (x) => formatDate(x.getValue()) }),
  ];
  const exportFile = (type: 'csv' | 'xlsx' | 'pdf') =>
    api.download(
      `${type === 'csv' ? endpoints.reports.csv : type === 'xlsx' ? endpoints.reports.xlsx : endpoints.reports.pdf}${queryString(filters as unknown as Record<string, unknown>)}`,
      `grievance-report.${type}`,
    );
  return (
    <>
      <PageHeader
        title="Grievance reports"
        description="Filter permission-scoped data and export official CSV, Excel, or PDF reports."
        helpKey="reports.filters"
        actions={
          <>
            <Button variant="secondary" onClick={() => exportFile('csv')}>
              <Download size={16} />
              CSV
            </Button>
            <Button variant="secondary" onClick={() => exportFile('xlsx')}>
              <FileSpreadsheet size={16} />
              Excel
            </Button>
            <Button variant="secondary" onClick={() => exportFile('pdf')}>
              <FileText size={16} />
              PDF
            </Button>
          </>
        }
      />
      <CaseFilters value={filters} onChange={setFilters} lookups={lookups.data} />
      {summary.data && (
        <div className="mt-5 grid gap-4 grid-cols-2 xl:grid-cols-4">
          <MetricCard label="Total" value={summary.data.summary.total ?? 0} />
          <MetricCard label="Resolved/closed" value={summary.data.summary.resolved ?? 0} />
          <MetricCard label="SLA breached" value={summary.data.summary.breached ?? 0} />
          <MetricCard label="Resolution rate" value={`${summary.data.summary.resolutionRate ?? 0}%`} />
        </div>
      )}
      <Card className="mt-6">
        <h2 className="mb-4 text-lg font-bold text-text">Filtered grievance records</h2>
        {list.isLoading ? <LoadingScreen /> : list.error ? <ErrorState error={list.error} retry={() => list.refetch()} /> : <DataTable data={list.data?.items ?? []} columns={columns} />}
      </Card>
      <ReportSchedulesPanel defaultReportType="CASES" currentFilters={filters as unknown as Record<string, unknown>} />
    </>
  );
}
