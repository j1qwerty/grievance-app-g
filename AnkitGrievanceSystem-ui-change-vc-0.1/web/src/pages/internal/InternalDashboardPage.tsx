import { useQuery } from '@tanstack/react-query';
import { AlertTriangle, Bug, CheckCircle2, ClockAlert, ClipboardList, FileText, Siren, UserCheck } from 'lucide-react';
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  ComposedChart,
  Legend,
  Line,
  LineChart,
  Pie,
  PieChart,
  PolarAngleAxis,
  PolarGrid,
  PolarRadiusAxis,
  Radar,
  RadarChart,
  RadialBar,
  RadialBarChart,
  ResponsiveContainer,
  Scatter,
  ScatterChart,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { Link } from 'react-router-dom';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse } from '../../api/types';
import { Card, ErrorState, LoadingScreen, MetricCard, StatusBadge } from '../../components/ui';
import { formatDate } from '../../utils/format';

function color(i: number, palette: string[]) {
  return palette[i % palette.length]!;
}

const COLORS = ['var(--primary)', 'var(--success)', 'var(--warning)', 'var(--info)', 'var(--danger)', '#6d28d9', '#db2777', '#0d9488', '#ea580c', '#4338ca'];

const STATUS_COLOR_MAP: Record<string, string> = {
  CLOSED: 'var(--success)',
  RESOLVED: 'var(--success)',
  OPEN: '#6b7280',
  REOPEN: '#7c3aed',
  IN_PROGRESS: '#3b82f6',
  TRANSFERRED: '#eab308',
  MORE_INFO: '#f97316',
  MORE_INFO_REQUIRED: '#f97316',
};

export function InternalDashboardPage({ admin = false }: { admin?: boolean }) {
  const query = useQuery({
    queryKey: ['internal-dashboard'],
    queryFn: () => api.get<ApiResponse<any>>(endpoints.dashboard.internal).then(unwrap),
    refetchInterval: 60000,
  });

  if (query.isLoading) return <LoadingScreen label="Loading dashboard..." />;
  if (query.error) return <ErrorState error={query.error} retry={() => query.refetch()} />;

  const d = query.data;
  const m = d.metrics ?? {};
  const byStatus = d.byStatus ?? [];
  const byCategory = d.byCategory ?? [];
  const recent = d.recent ?? [];
  const workload = d.workload ?? [];
  const byPriority = d.byPriority ?? [];
  const monthlyTrend = d.monthlyTrend ?? [];
  const weeklyTrend = d.weeklyTrend ?? [];
  const resolutionTime = d.resolutionTime ?? [];
  const jurisdictionPerformance = d.jurisdictionPerformance ?? [];
  const districtData = d.districtData ?? [];
  const officerPerformance = d.officerPerformance ?? [];
  const modules = d.modules ?? { grievances: true, legalCases: false, hearings: false, compliance: false };

  const activeWork = (m.open ?? 0) + (m.assigned ?? 0) + (m.inProgress ?? 0);

  return (
    <>
      {/* <PageHeader
        title={admin ? 'State administration dashboard' : 'Operations dashboard'}
      /> */}

      {(modules.legalCases || modules.hearings || modules.compliance) && (
        <div className="mb-6 grid gap-4 sm:grid-cols-2 xl:grid-cols-5">
          {modules.legalCases && <>
            <MetricCard label="Legal cases" value={d.legalMetrics?.total ?? 0} icon={<FileText />} tone="blue" />
            <MetricCard label="Active legal cases" value={d.legalMetrics?.active ?? 0} icon={<ClipboardList />} tone="amber" />
          </>}
          {modules.hearings && <MetricCard label="Upcoming hearings" value={d.hearingMetrics?.upcoming ?? 0} icon={<ClockAlert />} tone="violet" />}
          {modules.compliance && <>
            <MetricCard label="Active compliance" value={d.complianceMetrics?.active ?? 0} icon={<CheckCircle2 />} tone="green" />
            <MetricCard label="Overdue compliance" value={d.complianceMetrics?.overdue ?? 0} icon={<Siren />} tone="red" />
            <MetricCard label="Contempt candidates" value={d.complianceMetrics?.contemptCandidates ?? 0} icon={<AlertTriangle />} tone="amber" />
          </>}
        </div>
      )}
      {modules.grievances && (
      <>
      {/* ── KPI Metrics Row ── */}
      <div className="grid gap-4 grid-cols-2 xl:grid-cols-4">
        <MetricCard label="Total accessible" value={m.total ?? 0} icon={<ClipboardList />} tone="blue" />
        <MetricCard label="Active work" value={activeWork} icon={<UserCheck />} tone="amber" />
        <MetricCard label="SLA breached" value={m.slaBreached ?? 0} caption={`${m.nearBreach ?? 0} near breach`} icon={<ClockAlert />} tone="red" />
        <MetricCard label="Escalated" value={m.escalated ?? 0} icon={<Siren />} tone="violet" />
        <MetricCard label="Resolved" value={m.resolved ?? 0} icon={<CheckCircle2 />} tone="green" />
        <MetricCard label="Transferred" value={m.transferred ?? 0} icon={<AlertTriangle />} tone="blue" />
        <MetricCard label="Open" value={m.open ?? 0} icon={<FileText />} tone="amber" />
        <MetricCard label="Assigned" value={m.assigned ?? 0} icon={<Bug />} tone="primary" />
      </div>
      {(m.nearBreach ?? 0) > 0 && (
        <div className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-[var(--radius)] border border-warning bg-warning-soft px-4 py-3 text-sm">
          <div className="flex items-center gap-2 font-medium text-warning">
            <AlertTriangle size={16} />
            <span>{m.nearBreach} active grievance{m.nearBreach === 1 ? '' : 's'} nearing SLA deadline.</span>
          </div>
          <Link to="/department/cases/sla-warning" className="font-semibold text-primary hover:underline">
            View SLA warning queue
          </Link>
        </div>
      )}

      {/* ── Row 2: Distribution Charts ── */}
      <div className="mt-6 grid gap-6 lg:grid-cols-3">
        {/* Donut — Cases by Status */}
        <Card>
          <h2 className="font-bold text-text">Cases by status</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie data={byStatus} dataKey="value" nameKey="name" innerRadius={55} outerRadius={90} paddingAngle={3}>
                  {byStatus.map((entry: any, i: number) => (
                    <Cell key={i} fill={STATUS_COLOR_MAP[entry.name.toUpperCase().replace(/\s+/g, '_')] ?? color(i, ['#6366f1', '#8b5cf6', '#a855f7', '#d946ef', '#ec4899', '#f43f5e'])} />
                  ))}
                </Pie>
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </div>
        </Card>

        {/* Horizontal Bar — Top Categories */}
        <Card>
          <h2 className="font-bold text-text">Top service categories</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={byCategory} layout="vertical" margin={{ left: 20 }}>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis type="number" stroke="var(--text-muted)" />
                <YAxis type="category" dataKey="name" width={120} stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Bar dataKey="value" radius={[0, 6, 6, 0]}>
                  {byCategory.map((_: any, i: number) => (
                    <Cell key={i} fill={color(i, COLORS)} />
                  ))}
                </Bar>
              </BarChart>
            </ResponsiveContainer>
          </div>
        </Card>

        {/* Area Chart — Monthly Trend */}
        <Card>
          <h2 className="font-bold text-text">Monthly grievance trend</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={monthlyTrend}>
                <defs>
                  <linearGradient id="totalGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="var(--primary)" stopOpacity={0.3} />
                    <stop offset="95%" stopColor="var(--primary)" stopOpacity={0} />
                  </linearGradient>
                  <linearGradient id="resolvedGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="var(--success)" stopOpacity={0.3} />
                    <stop offset="95%" stopColor="var(--success)" stopOpacity={0} />
                  </linearGradient>
                </defs>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis dataKey="month" stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <YAxis stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
                <Area type="monotone" dataKey="created" stroke="var(--primary)" fill="url(#totalGrad)" strokeWidth={2} name="Total" />
                <Area type="monotone" dataKey="disposed" stroke="var(--success)" fill="url(#resolvedGrad)" strokeWidth={2} name="Resolved" />
              </AreaChart>
            </ResponsiveContainer>
          </div>
        </Card>
      </div>

      {/* ── Row 3: Advanced Charts ── */}
      <div className="mt-6 grid gap-6 lg:grid-cols-3">
        {/* Priority Distribution — Pie */}
        <Card>
          <h2 className="font-bold text-text">Priority distribution</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie data={byPriority} dataKey="value" nameKey="name" outerRadius={80} label>
                  {byPriority.map((entry: any, i: number) => (
                    <Cell key={i} fill={color(i, COLORS)} />
                  ))}
                </Pie>
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </div>
        </Card>

        {/* Radar — Department Performance */}
        <Card>
          <h2 className="font-bold text-text">Department performance</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <RadarChart data={jurisdictionPerformance}>
                <PolarGrid stroke="var(--border)" />
                <PolarAngleAxis dataKey="jurisdictionName" stroke="var(--text-muted)" tick={{ fontSize: 10 }} />
                <PolarRadiusAxis stroke="var(--text-muted)" tick={{ fontSize: 10 }} domain={[0, 100]} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
                <Radar name="Resolution rate %" dataKey="resolutionRate" stroke="var(--primary)" fill="var(--primary)" fillOpacity={0.2} />
                <Radar name="SLA compliance %" dataKey="slaComplianceRate" stroke="var(--warning)" fill="var(--warning)" fillOpacity={0.2} />
              </RadarChart>
            </ResponsiveContainer>
          </div>
        </Card>

        {/* Weekly Trend — Composed Chart */}
        <Card>
          <h2 className="font-bold text-text">Weekly activity</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <ComposedChart data={weeklyTrend}>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis dataKey="day" stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <YAxis stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
                <Bar dataKey="created" fill="var(--primary)" radius={[4, 4, 0, 0]} name="Created" />
                <Bar dataKey="disposed" fill="var(--success)" radius={[4, 4, 0, 0]} name="Resolved" />
                <Line type="monotone" dataKey="escalated" stroke="var(--danger)" strokeWidth={2} name="Escalated" />
              </ComposedChart>
            </ResponsiveContainer>
          </div>
        </Card>
      </div>

      {/* ── Row 4: More Charts ── */}
      <div className="mt-6 grid gap-6 lg:grid-cols-3">
        {/* Radial Bar — Resolution Time */}
        <Card>
          <h2 className="font-bold text-text">Resolution SLA distribution</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <RadialBarChart data={resolutionTime.map((x: any, i: number) => ({ ...x, fill: color(i, COLORS) }))} innerRadius={20} outerRadius={110} barSize={18} startAngle={180} endAngle={-180}>
                <RadialBar dataKey="value" cornerRadius={8} label={{ fill: 'var(--text-muted)', fontSize: 11 }} />
                <Legend iconType="circle" />
              </RadialBarChart>
            </ResponsiveContainer>
          </div>
        </Card>

        {/* Scatter — Officer Score vs Cases */}
        <Card>
          <h2 className="font-bold text-text">Officer productivity</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <ScatterChart>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis dataKey="assigned" name="Assigned cases" stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <YAxis dataKey="resolutionRate" name="Resolution rate %" domain={[0, 100]} stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} cursor={{ strokeDasharray: '3 3' }} />
                <Scatter data={officerPerformance} fill="var(--primary)" />
              </ScatterChart>
            </ResponsiveContainer>
          </div>
        </Card>

        {/* Top Districts — Horizontal Bar */}
        <Card>
          <h2 className="font-bold text-text">Top districts by volume</h2>
          <div className="mt-4 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={districtData.slice(0, 6)} layout="vertical" margin={{ left: 20 }}>
                <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                <XAxis type="number" stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <YAxis type="category" dataKey="jurisdictionName" width={90} stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                <Legend />
                <Bar dataKey="resolved" fill="var(--success)" radius={[0, 4, 4, 0]} name="Resolved" stackId="a" />
                <Bar dataKey="pending" fill="var(--warning)" radius={[0, 4, 4, 0]} name="Pending" stackId="a" />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </Card>
      </div>

      {/* ── Row 5: Bar and Line Charts ── */}
      {admin && (
        <div className="mt-6 grid gap-6 lg:grid-cols-2">
          {/* Vertical Bar — District totals */}
          <Card>
            <h2 className="font-bold text-text">District-wise grievance count</h2>
            <div className="mt-4 h-72">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={districtData} margin={{ bottom: 40 }}>
                  <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                  <XAxis dataKey="district" stroke="var(--text-muted)" tick={{ fontSize: 10 }} angle={-30} textAnchor="end" />
                  <YAxis stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                  <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                  <Bar dataKey="count" radius={[6, 6, 0, 0]}>
                    {districtData.map((_: any, i: number) => (
                      <Cell key={i} fill={color(i, COLORS)} />
                    ))}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            </div>
          </Card>

          {/* Line — Monthly escalation trend */}
          <Card>
            <h2 className="font-bold text-text">Monthly escalation trend</h2>
            <div className="mt-4 h-72">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={monthlyTrend}>
                  <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" />
                  <XAxis dataKey="month" stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                  <YAxis stroke="var(--text-muted)" tick={{ fontSize: 11 }} />
                  <Tooltip contentStyle={{ background: 'var(--surface)', borderColor: 'var(--border)', borderRadius: 'var(--radius)' }} />
                  <Legend />
                  <Line type="monotone" dataKey="escalated" stroke="var(--danger)" strokeWidth={2} dot={{ r: 4 }} activeDot={{ r: 6 }} name="Escalated" />
                  <Line type="monotone" dataKey="total" stroke="var(--primary)" strokeWidth={2} dot={{ r: 4 }} name="Total" />
                </LineChart>
              </ResponsiveContainer>
            </div>
          </Card>
        </div>
      )}

      {/* ── Row 6: Tables / Lists ── */}
      <div className="mt-6 grid gap-6 xl:grid-cols-[1.2fr_.8fr]">
        <Card>
          <div className="flex items-center justify-between">
            <h2 className="font-bold text-text">Recently updated grievances</h2>
            <Link className="text-sm font-semibold text-primary" to="/department/cases">
              View all
            </Link>
          </div>
          <div className="mt-4 divide-y divide-border">
            {recent.map((x: any) => (
              <Link key={x.id} to={`/department/cases/${x.id}`} className="flex flex-col gap-2 py-3 hover:bg-surface-muted sm:flex-row sm:items-center sm:justify-between">
                <div>
                  <strong className="text-sm text-text">
                    {x.referenceNo} — {x.title}
                  </strong>
                  <p className="mt-1 text-xs text-text-muted">
                    {x.jurisdictionName} | {x.categoryName} | SLA {formatDate(x.slaDueAt)}
                  </p>
                </div>
                <StatusBadge status={x.status} />
              </Link>
            ))}
          </div>
        </Card>

        <Card>
          <h2 className="font-bold text-text">Officer workload</h2>
          <div className="mt-4 space-y-3">
            {workload.map((x: any) => (
              <div key={x.id} className="flex items-center justify-between rounded-[var(--radius)] bg-surface-muted p-3">
                <div>
                  <strong className="text-sm text-text">{x.name}</strong>
                  <p className="text-xs text-text-muted">{x.designation}</p>
                </div>
                <span className="rounded-full bg-secondary px-3 py-1 text-sm font-bold text-secondary-foreground">{x.pending}</span>
              </div>
            ))}
          </div>
        </Card>
      </div>
      </>
      )}
    </>
  );
}
