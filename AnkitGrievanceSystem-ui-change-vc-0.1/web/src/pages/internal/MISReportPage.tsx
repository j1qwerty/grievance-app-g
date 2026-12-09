import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Download, FileSpreadsheet, FileText } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, MISReport } from '../../api/types';
import { Button, Card, ErrorState, Input, LoadingScreen, MetricCard, PageHeader, Select } from '../../components/ui';
import { ReportSchedulesPanel } from '../../components/ReportSchedulesPanel';
import { useLookups } from '../../hooks/useLookups';
import { formatDate } from '../../utils/format';

export function MISReportPage() {
  const [period, setPeriod] = useState('month');
  const [dateFrom, setDateFrom] = useState('');
  const [dateTo, setDateTo] = useState('');
  const [hearingDateFrom, setHearingDateFrom] = useState('');
  const [hearingDateTo, setHearingDateTo] = useState('');
  const [jurisdictionId, setJurisdictionId] = useState('');
  const [search, setSearch] = useState('');
  const lookups = useLookups();
  const filterParams = {
    period,
    dateFrom: dateFrom || undefined,
    dateTo: dateTo || undefined,
    hearingDateFrom: hearingDateFrom || undefined,
    hearingDateTo: hearingDateTo || undefined,
    jurisdictionId: jurisdictionId || undefined,
    search: search.trim() || undefined,
  };
  const query = useQuery({
    queryKey: ['mis-report', period, dateFrom, dateTo, hearingDateFrom, hearingDateTo, jurisdictionId, search],
    queryFn: () => api.get<ApiResponse<MISReport>>(endpoints.reports.mis + queryString(filterParams)).then(unwrap),
  });
  const exportFile = (type: 'csv' | 'xlsx' | 'pdf') => {
    const path = type === 'csv' ? endpoints.reports.misCsv : type === 'xlsx' ? endpoints.reports.misXlsx : endpoints.reports.misPdf;
    return api.download(path + queryString(filterParams), 'mis-report.' + type);
  };
  const data = query.data;
  const g = data?.grievances;
  const summary = g ? g.summary : {};
  return (
    <>
      <PageHeader
        title="MIS analytics"
        description="Permission-scoped grievance, case, hearing and enabled optional-module summaries across daily, monthly or annual reporting windows."
        actions={
          <>
            <Button variant="secondary" onClick={() => exportFile('csv')}><Download size={15} />CSV</Button>
            <Button variant="secondary" onClick={() => exportFile('xlsx')}><FileSpreadsheet size={15} />Excel</Button>
            <Button variant="secondary" onClick={() => exportFile('pdf')}><FileText size={15} />PDF</Button>
          </>
        }
      />
      <Card className="mb-5">
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <Select label="Reporting period" value={period} onChange={(e) => setPeriod(e.target.value)}>
            <option value="day">Daily (last 30 days)</option>
            <option value="month">Monthly (last 12 months)</option>
            <option value="year">Annual (last 5 years)</option>
          </Select>
          <Input label="From date" type="date" value={dateFrom} onChange={(e) => setDateFrom(e.target.value)} />
          <Input label="To date" type="date" value={dateTo} onChange={(e) => setDateTo(e.target.value)} />
          <Select label="Jurisdiction" value={jurisdictionId} onChange={(e) => setJurisdictionId(e.target.value)}>
            <option value="">All permitted jurisdictions</option>
            {(lookups.data?.jurisdictions ?? []).map((item: { id: string; name: string }) => <option key={item.id} value={item.id}>{item.name}</option>)}
          </Select>
          <Input label="Search reference, title, citizen" placeholder="Optional keyword" value={search} onChange={(e) => setSearch(e.target.value)} />
          <Input label="Hearings from" type="date" value={hearingDateFrom} onChange={(e) => setHearingDateFrom(e.target.value)} />
          <Input label="Hearings to" type="date" value={hearingDateTo} onChange={(e) => setHearingDateTo(e.target.value)} />
          <div className="flex items-end">
            <Button
              variant="secondary"
              className="w-full"
              onClick={() => {
                setDateFrom('');
                setDateTo('');
                setHearingDateFrom('');
                setHearingDateTo('');
                setJurisdictionId('');
                setSearch('');
              }}
            >
              Reset filters
            </Button>
          </div>
        </div>
      </Card>
      {query.isLoading ? <LoadingScreen label="Building MIS report..." /> : query.error ? <ErrorState error={query.error} retry={() => query.refetch()} /> : data ? (
        <>
          <p className="mb-4 text-xs text-text-muted">Report window: {data.dateFrom} to {data.dateTo} · Generated {formatDate(data.generatedAt)}</p>
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <MetricCard label="Grievances" value={summary.total ?? 0} />
            <MetricCard label="Pending grievances" value={summary.pending ?? 0} />
            <MetricCard label="SLA breached" value={summary.slaBreached ?? 0} />
            <MetricCard label="Disposal rate" value={(summary.disposalRate ?? 0) + '%'} />
            {(data.modules.caseManagement || data.modules.legalManagement) && <>
              <MetricCard label="Legal cases" value={data.legalCases.total ?? 0} />
              <MetricCard label="Active legal cases" value={data.legalCases.active ?? 0} />
              <MetricCard label="Upcoming hearings" value={data.hearings.summary.upcoming ?? 0} />
            </>}
            {data.modules.complianceManagement && data.compliance && <MetricCard label="Overdue compliance" value={data.compliance.overdue ?? 0} />}
          </div>
          <div className="mt-6 grid gap-6 xl:grid-cols-2">
            <Card>
              <h2 className="font-semibold text-text">Created, disposed and escalated trend</h2>
              <div className="mt-4 h-80">
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart data={g?.trend ?? []}>
                    <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                    <XAxis dataKey={period === 'day' ? 'day' : period === 'year' ? 'year' : 'month'} stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                    <YAxis stroke="var(--text-muted)" />
                    <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                    <Legend />
                    <Line type="monotone" dataKey="created" name="Created" stroke="var(--primary)" strokeWidth={2} />
                    <Line type="monotone" dataKey="disposed" name="Disposed" stroke="var(--success)" strokeWidth={2} />
                    <Line type="monotone" dataKey="escalated" name="Escalated" stroke="var(--danger)" strokeWidth={2} />
                  </LineChart>
                </ResponsiveContainer>
              </div>
            </Card>
            <Card>
              <h2 className="font-semibold text-text">Grievances by jurisdiction</h2>
              <div className="mt-4 h-80">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={g?.byJurisdiction ?? []} layout="vertical" margin={{ left: 20 }}>
                    <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                    <XAxis type="number" stroke="var(--text-muted)" />
                    <YAxis type="category" dataKey="jurisdictionName" width={110} stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                    <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                    <Legend />
                    <Bar dataKey="disposed" stackId="status" fill="var(--success)" name="Disposed" />
                    <Bar dataKey="pending" stackId="status" fill="var(--warning)" name="Pending" />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </Card>
          </div>
          <div className="mt-6 grid gap-6 xl:grid-cols-2">
            <Card>
              <h2 className="font-semibold text-text">Grievances by category</h2>
              <div className="mt-4 overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="text-text-muted"><tr><th className="py-2 pr-3">Category</th><th className="py-2 pr-3">Total</th><th className="py-2 pr-3">Disposed</th><th className="py-2">Pending</th></tr></thead>
                  <tbody className="divide-y divide-border">
                    {(g?.byCategory ?? []).map((item) => <tr key={item.categoryId}><td className="py-2 pr-3 text-text">{item.categoryName}</td><td className="py-2 pr-3 text-text">{item.total}</td><td className="py-2 pr-3 text-text">{item.disposed}</td><td className="py-2 text-text">{item.pending}</td></tr>)}
                  </tbody>
                </table>
              </div>
            </Card>
            <Card>
              <h2 className="font-semibold text-text">Officer performance</h2>
              <div className="mt-4 overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="text-text-muted"><tr><th className="py-2 pr-3">Officer</th><th className="py-2 pr-3">Assigned</th><th className="py-2 pr-3">Disposed</th><th className="py-2">Pending</th></tr></thead>
                  <tbody className="divide-y divide-border">
                    {(g?.officerPerformance ?? []).map((item) => <tr key={item.officerId}><td className="py-2 pr-3"><div className="font-medium text-text">{item.officerName}</div><div className="text-xs text-text-muted">{item.designation}</div></td><td className="py-2 pr-3 text-text">{item.assigned}</td><td className="py-2 pr-3 text-text">{item.disposed}</td><td className="py-2 text-text">{item.pending}</td></tr>)}
                  </tbody>
                </table>
              </div>
            </Card>
          </div>
          <div className="mt-6 grid gap-6 xl:grid-cols-2">
            {(data.modules.caseManagement || data.modules.legalManagement) && <Card>
              <h2 className="font-semibold text-text">Upcoming hearings</h2>
              {data.hearings.upcoming.length === 0 ? (
                <p className="mt-3 text-sm text-text-muted">No scheduled hearings in this window.</p>
              ) : (
                <div className="mt-3 space-y-2">
                  {data.hearings.upcoming.slice(0, 20).map((h) => (
                    <div key={h.id} className="flex items-start justify-between gap-3 rounded-[var(--radius)] border border-border p-3">
                      <div>
                        <div className="font-medium text-text">{h.caseNumber} · {h.title}</div>
                        <div className="mt-1 text-xs text-text-muted">{h.jurisdictionName} · {h.mode} · {h.status}</div>
                      </div>
                      <div className="shrink-0 text-xs text-text-muted">{formatDate(h.scheduledAt)}</div>
                    </div>
                  ))}
                </div>
              )}
            </Card>}
            {data.modules.complianceManagement && data.compliance && <Card><h2 className="font-semibold text-text">Compliance summary</h2><div className="mt-3 grid grid-cols-2 gap-3"><MetricCard label="Total obligations" value={data.compliance.total ?? 0} /><MetricCard label="Active" value={data.compliance.active ?? 0} /><MetricCard label="Escalated" value={data.compliance.escalated ?? 0} /><MetricCard label="Contempt candidates" value={data.compliance.contemptCandidates ?? 0} /></div></Card>}
          </div>
        </>
      ) : null}
      <ReportSchedulesPanel defaultReportType="MIS" currentFilters={filterParams} />
    </>
  );
}
