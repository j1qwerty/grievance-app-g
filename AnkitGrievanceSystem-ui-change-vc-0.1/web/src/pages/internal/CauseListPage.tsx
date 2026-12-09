import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { BellRing, CalendarDays, Search } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CauseListItem, Paginated } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, PageHeader, Select, StatusBadge } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
import { formatDate } from '../../utils/format';

export function CauseListPage() {
  const { can } = useAuth();
  const lookups = useLookups();
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [mode, setMode] = useState('');
  const [jurisdictionId, setJurisdictionId] = useState('');
  const [dateFrom, setDateFrom] = useState('');
  const [dateTo, setDateTo] = useState('');
  const [page, setPage] = useState(1);
  const [reminderResult, setReminderResult] = useState<{ checked: number; reminded: number } | null>(null);

  const canRunReminders =
    can('HEARING_CREATE') || can('CASEMGMT_UPDATE') || can('ESCALATION_RULE_MANAGE');

  const query = useQuery({
    queryKey: ['cause-list', search, status, mode, jurisdictionId, dateFrom, dateTo, page],
    queryFn: () =>
      api
        .get<ApiResponse<Paginated<CauseListItem>>>(
          `${endpoints.caseManagement.hearings}${queryString({
            search: search || undefined,
            status: status || undefined,
            mode: mode || undefined,
            jurisdictionId: jurisdictionId || undefined,
            dateFrom: dateFrom || undefined,
            dateTo: dateTo || undefined,
            page,
            pageSize: 25,
          })}`,
        )
        .then(unwrap),
  });

  const reminderMutation = useMutation({
    mutationFn: () =>
      api
        .post<ApiResponse<{ checked: number; reminded: number }>>(endpoints.admin.runHearingReminders)
        .then(unwrap),
    onSuccess: (res) => {
      setReminderResult(res);
      void qc.invalidateQueries({ queryKey: ['notifications'] });
    },
  });

  const items = query.data?.items ?? [];
  const pagination = query.data?.pagination;

  return (
    <>
      <PageHeader
        title="Hearings cause list"
        description="Upcoming, adjourned, and scheduled hearings across legal cases in your permitted scope."
        actions={
          canRunReminders ? (
            <Button
              variant="secondary"
              onClick={() => reminderMutation.mutate()}
              disabled={reminderMutation.isPending}
            >
              <BellRing size={16} />
              {reminderMutation.isPending ? 'Sending reminders...' : 'Run 24h hearing reminders'}
            </Button>
          ) : undefined
        }
      />

      {reminderResult && (
        <div className="mb-4 rounded-[var(--radius)] bg-success-soft p-3 text-sm font-medium text-success">
          Hearing reminder check completed: {reminderResult.checked} upcoming checked, {reminderResult.reminded} reminded.
        </div>
      )}
      {reminderMutation.error && (
        <div className="mb-4 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
          {reminderMutation.error instanceof Error
            ? reminderMutation.error.message
            : 'Unable to process hearing reminders.'}
        </div>
      )}

      <Card className="mb-5">
        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-6">
          <label className="block lg:col-span-2">
            <span className="mb-1.5 block text-sm font-medium text-text">Search</span>
            <div className="relative">
              <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" />
              <input
                className="w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2.5 pl-9 text-sm text-text outline-none focus:border-focus-ring"
                placeholder="Case #, party, court, title..."
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value);
                  setPage(1);
                }}
              />
            </div>
          </label>
          <Select
            label="Status"
            value={status}
            onChange={(e) => {
              setStatus(e.target.value);
              setPage(1);
            }}
          >
            <option value="">All statuses</option>
            <option value="SCHEDULED">Scheduled</option>
            <option value="ADJOURNED">Adjourned</option>
            <option value="COMPLETED">Completed</option>
            <option value="CANCELLED">Cancelled</option>
          </Select>
          <Select
            label="Mode"
            value={mode}
            onChange={(e) => {
              setMode(e.target.value);
              setPage(1);
            }}
          >
            <option value="">All modes</option>
            <option value="PHYSICAL">Physical</option>
            <option value="ONLINE">Online</option>
          </Select>
          <Select
            label="Jurisdiction"
            value={jurisdictionId}
            onChange={(e) => {
              setJurisdictionId(e.target.value);
              setPage(1);
            }}
          >
            <option value="">All jurisdictions</option>
            {(lookups.data?.jurisdictions ?? []).map((j: any) => (
              <option key={j.id} value={j.id}>
                {j.name}
              </option>
            ))}
          </Select>
          <div className="grid grid-cols-2 gap-2">
            <Input
              label="From"
              type="date"
              value={dateFrom}
              onChange={(e) => {
                setDateFrom(e.target.value);
                setPage(1);
              }}
            />
            <Input
              label="To"
              type="date"
              value={dateTo}
              onChange={(e) => {
                setDateTo(e.target.value);
                setPage(1);
              }}
            />
          </div>
        </div>
      </Card>

      {query.isLoading ? (
        <LoadingScreen />
      ) : query.error ? (
        <ErrorState error={query.error} retry={() => query.refetch()} />
      ) : items.length === 0 ? (
        <EmptyState
          title="No hearings found"
          description="Schedule a hearing in a legal case or adjust your cause list filters."
        />
      ) : (
        <>
          <div className="overflow-x-auto rounded-[var(--radius)] border border-border bg-surface surface-shadow">
            <table className="min-w-full text-left text-sm">
              <thead className="border-b border-border bg-surface-muted text-xs uppercase tracking-wide text-text-muted">
                <tr>
                  <th className="px-4 py-3">Date &amp; time</th>
                  <th className="px-4 py-3">Case &amp; parties</th>
                  <th className="px-4 py-3">Hearing</th>
                  <th className="px-4 py-3">Forum / venue</th>
                  <th className="px-4 py-3">Officer</th>
                  <th className="px-4 py-3">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {items.map((item) => (
                  <tr key={item.id} className="hover:bg-surface-muted/60">
                    <td className="whitespace-nowrap px-4 py-4 text-text">
                      <div className="flex items-center gap-1.5 font-medium">
                        <CalendarDays size={15} className="text-primary" />
                        <span>{formatDate(item.scheduledAt)}</span>
                      </div>
                      <div className="mt-1 text-xs text-text-muted">{item.durationMinutes} min · {item.mode}</div>
                    </td>
                    <td className="px-4 py-4">
                      <Link
                        to={`/department/case-management/${item.legalCaseId}`}
                        className="font-semibold text-primary hover:underline"
                      >
                        {item.caseNumber}
                      </Link>
                      <div className="mt-0.5 font-medium text-text">{item.caseTitle}</div>
                      {(item.petitioner || item.respondent) && (
                        <div className="mt-1 text-xs text-text-muted">
                          {item.petitioner || '—'} vs {item.respondent || '—'}
                        </div>
                      )}
                    </td>
                    <td className="px-4 py-4">
                      <div className="font-medium text-text">{item.title}</div>
                      {item.agenda && <div className="mt-1 text-xs text-text-muted">{item.agenda}</div>}
                    </td>
                    <td className="px-4 py-4 text-text-muted">
                      <div>{item.courtName || item.jurisdictionName || '—'}</div>
                      <div className="mt-1 text-xs">
                        {item.mode === 'ONLINE'
                          ? item.meetingLink
                            ? 'Online link configured'
                            : item.meetingProvider || 'ONLINE'
                          : item.venue || 'Venue pending'}
                      </div>
                    </td>
                    <td className="px-4 py-4 text-text-muted">{item.assigneeName || 'Unassigned'}</td>
                    <td className="px-4 py-4">
                      <StatusBadge status={item.status} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {pagination && pagination.totalPages > 1 && (
            <div className="mt-4 flex items-center justify-between text-sm text-text-muted">
              <span>
                Page {pagination.page} of {pagination.totalPages} ({pagination.total} total)
              </span>
              <div className="flex gap-2">
                <Button
                  variant="secondary"
                  disabled={page <= 1}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                >
                  Previous
                </Button>
                <Button
                  variant="secondary"
                  disabled={page >= pagination.totalPages}
                  onClick={() => setPage((p) => p + 1)}
                >
                  Next
                </Button>
              </div>
            </div>
          )}
        </>
      )}
    </>
  );
}
