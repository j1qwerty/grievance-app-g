import { createColumnHelper } from '@tanstack/react-table';
import { useQuery } from '@tanstack/react-query';
import { FilePlus2 } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseListItem, Paginated } from '../../api/types';
import { DataTable } from '../../components/DataTable';
import { Button, ErrorState, LoadingScreen, PageHeader, SearchInput, StatusBadge } from '../../components/ui';
import { formatDate, slaState } from '../../utils/format';

const ch = createColumnHelper<CaseListItem>();

export function PublicDashboardPage() {
  const [search, setSearch] = useState('');
  const dashboardQuery = useQuery({ queryKey: ['public-dashboard'], queryFn: () => api.get<ApiResponse<any>>(endpoints.dashboard.public).then(unwrap) });
  const casesQuery = useQuery({
    queryKey: ['public-cases', search],
    queryFn: () => api.get<ApiResponse<Paginated<CaseListItem>>>(`${endpoints.publicCases.list}${queryString({ search, pageSize: 50 })}`).then(unwrap),
  });

  const allCases = useMemo(() => casesQuery.data?.items ?? [], [casesQuery.data]);

  const columns = [
    ch.accessor('referenceNo', {
      header: 'Reference',
      cell: (x) => (
        <Link className="font-semibold text-primary hover:underline" to={`/public/grievances/${x.row.original.id}`}>
          {x.getValue()}
        </Link>
      ),
    }),
    ch.accessor('title', { header: 'Grievance' }),
    ch.accessor('status', { header: 'Status', cell: (x) => <StatusBadge status={x.getValue()} /> }),
    ch.accessor('jurisdictionName', { header: 'District' }),
    ch.accessor('categoryName', { header: 'Category' }),
    ch.accessor('slaDueAt', {
      header: 'Expected resolution',
      cell: (x) => (
        <div>
          <span>{formatDate(x.getValue())}</span>
          <div className="mt-1 text-xs text-text-muted">{slaState(x.getValue(), x.row.original.status).label}</div>
        </div>
      ),
    }),
    ch.accessor('createdAt', { header: 'Submitted', cell: (x) => formatDate(x.getValue()) }),
  ];

  if (dashboardQuery.isLoading) return <LoadingScreen label="Loading your grievance dashboard..." />;
  if (dashboardQuery.error) return <ErrorState error={dashboardQuery.error} retry={() => dashboardQuery.refetch()} />;

  return (
    <>
      <PageHeader
        title="My grievance dashboard"
        description="A private summary of your submitted grievances and latest updates."
        actions={
          <Link to="/public/submit-grievance">
            <Button>
              <FilePlus2 size={17} />
              New grievance
            </Button>
          </Link>
        }
      />

      {/* ── Personal KPI Cards ── */}
      {/* <div className="grid gap-4 grid-cols-2 lg:grid-cols-5">
        <MetricCard label="Total" value={metrics.total ?? 0} icon={<ClipboardList />} tone="blue" />
        <MetricCard label="Pending" value={metrics.pending ?? 0} icon={<Clock3 />} tone="amber" />
        <MetricCard label="Resolved" value={metrics.resolved ?? 0} icon={<CheckCircle2 />} tone="green" />
        <MetricCard label="Closed" value={metrics.closed ?? 0} icon={<ShieldCheck />} tone="primary" />
        <MetricCard label="Reopened" value={metrics.reopened ?? 0} icon={<RefreshCcw />} tone="violet" />
      </div> */}

      {/* ── My Cases Status + Global Overview ── */}
      {/* <div className="mt-6 grid gap-6 lg:grid-cols-3">
        {casesQuery.isSuccess && byStatus.length > 0 && (
          <Card>
            <h2 className="font-bold text-text">My cases by status</h2>
            <div className="mt-4 h-72">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie data={byStatus} dataKey="value" nameKey="name" innerRadius={55} outerRadius={90} paddingAngle={3}>
                    {byStatus.map((entry: any, i: number) => (
                      <Cell key={i} fill={STATUS_COLOR_MAP[entry.name.toUpperCase().replace(/\s+/g, '_')] ?? color(i)} />
                    ))}
                  </Pie>
                  <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                  <Legend />
                </PieChart>
              </ResponsiveContainer>
            </div>
          </Card>
        )}

        {casesQuery.isSuccess && byCategory.length > 0 && (
          <Card>
            <h2 className="font-bold text-text">My cases by category</h2>
            <div className="mt-4 h-72">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={byCategory} layout="vertical" margin={{ left: 20 }}>
                  <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                  <XAxis type="number" stroke="var(--text-muted)" />
                  <YAxis type="category" dataKey="name" width={120} stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                  <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                  <Bar dataKey="value" radius={[0, 6, 6, 0]}>
                    {byCategory.map((_, i) => (
                      <Cell key={i} fill={color(i)} />
                    ))}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            </div>
          </Card>
        )}

       
        <Card>
          <h2 className="font-bold text-text">System-wide monthly trend</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={mockGlobalMonthlyTrend}>
                <defs>
                  <linearGradient id="filedGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="var(--primary)" stopOpacity={0.3} />
                    <stop offset="95%" stopColor="var(--primary)" stopOpacity={0} />
                  </linearGradient>
                  <linearGradient id="resolvedGradPub" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="var(--success)" stopOpacity={0.3} />
                    <stop offset="95%" stopColor="var(--success)" stopOpacity={0} />
                  </linearGradient>
                </defs>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis dataKey="month" stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <YAxis stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
                <Area type="monotone" dataKey="filed" stroke="var(--primary)" fill="url(#filedGrad)" strokeWidth={2} name="Filed" />
                <Area type="monotone" dataKey="resolved" stroke="var(--success)" fill="url(#resolvedGradPub)" strokeWidth={2} name="Resolved" />
              </AreaChart>
            </ResponsiveContainer>
          </div>
        </Card>
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-3">
     
        <Card>
          <h2 className="font-bold text-text">Top grievance categories</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={mockGlobalCategories} layout="vertical" margin={{ left: 20 }}>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis type="number" stroke="var(--text-muted)" />
                <YAxis type="category" dataKey="name" width={110} stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Bar dataKey="count" radius={[0, 6, 6, 0]}>
                  {mockGlobalCategories.map((_, i) => (
                    <Cell key={i} fill={color(i)} />
                  ))}
                </Bar>
              </BarChart>
            </ResponsiveContainer>
          </div>
        </Card>

        <Card>
          <h2 className="font-bold text-text">District-wise grievance volume</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={mockGlobalDistricts} margin={{ bottom: 40 }}>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis dataKey="district" stroke="var(--text-muted)" tick={{ fontSize: 10 }} angle={-30} textAnchor="end" />
                <YAxis stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
                <Bar dataKey="count" fill="var(--primary)" radius={[6, 6, 0, 0]} name="Total" />
                <Bar dataKey="resolved" fill="var(--success)" radius={[6, 6, 0, 0]} name="Resolved" />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </Card>

        <Card>
          <h2 className="font-bold text-text">Priority distribution</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie data={mockPriorityDist} dataKey="value" nameKey="name" outerRadius={80} label>
                  {mockPriorityDist.map((entry, i) => (
                    <Cell key={i} fill={entry.fill} />
                  ))}
                </Pie>
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </div>
        </Card>
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-2">
        <Card>
          <h2 className="font-bold text-text">Resolution SLA distribution</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <RadialBarChart data={mockResolutionTime.map((x, i) => ({ ...x, fill: color(i) }))} innerRadius={20} outerRadius={110} barSize={18} startAngle={180} endAngle={-180}>
                <RadialBar dataKey="value" cornerRadius={8} label={{ fill: 'var(--text-muted)', fontSize: 11 }} />
                <Legend iconType="circle" />
              </RadialBarChart>
            </ResponsiveContainer>
          </div>
        </Card>

        <Card>
          <h2 className="font-bold text-text">System-wide resolution trend</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <LineChart data={mockGlobalMonthlyTrend}>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis dataKey="month" stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <YAxis stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
                <Line type="monotone" dataKey="filed" stroke="var(--primary)" strokeWidth={2} dot={{ r: 3 }} name="Filed" />
                <Line type="monotone" dataKey="resolved" stroke="var(--success)" strokeWidth={2} dot={{ r: 3 }} name="Resolved" />
              </LineChart>
            </ResponsiveContainer>
          </div>
        </Card>
      </div> */}

      {/* ── My Cases Table ── */}
      <div className="mt-6">
        <div className="mb-4 max-w-md">
          <SearchInput value={search} onChange={setSearch} placeholder="Search by reference or title" />
        </div>
        {casesQuery.isLoading ? <LoadingScreen /> : casesQuery.error ? <ErrorState error={casesQuery.error} retry={() => casesQuery.refetch()} /> : <DataTable data={allCases} columns={columns} />}
      </div>
    </>
  );
}
