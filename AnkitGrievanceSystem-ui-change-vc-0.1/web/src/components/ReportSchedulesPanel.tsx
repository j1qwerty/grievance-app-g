import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarClock, Play, Plus } from 'lucide-react';
import { useState } from 'react';
import { api, unwrap } from '../api/client';
import { endpoints } from '../api/endpoints';
import type { ApiResponse, ReportSchedule } from '../api/types';
import { useAuth } from '../auth/AuthProvider';
import { formatDate } from '../utils/format';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, Select, StatusBadge } from './ui';

export function ReportSchedulesPanel({
  defaultReportType = 'CASES',
  currentFilters,
}: {
  defaultReportType?: 'CASES' | 'MIS';
  currentFilters?: Record<string, unknown>;
}) {
  const { can } = useAuth();
  const qc = useQueryClient();
  const canManage = can('REPORT_SCHEDULE_MANAGE') || can('REPORT_EXPORT');
  const canRunDueJob = can('REPORT_SCHEDULE_MANAGE') || can('ESCALATION_RULE_MANAGE');

  const [createOpen, setCreateOpen] = useState(false);
  const [name, setName] = useState('');
  const [reportType, setReportType] = useState<'CASES' | 'MIS'>(defaultReportType);
  const [format, setFormat] = useState<'CSV' | 'XLSX' | 'PDF'>('PDF');
  const [frequency, setFrequency] = useState<'DAILY' | 'WEEKLY' | 'MONTHLY'>('WEEKLY');
  const [emailsInput, setEmailsInput] = useState('');
  const [formError, setFormError] = useState<string | null>(null);
  const [jobMessage, setJobMessage] = useState<string | null>(null);

  const query = useQuery({
    queryKey: ['report-schedules'],
    queryFn: () => api.get<ApiResponse<ReportSchedule[]>>(endpoints.reports.schedules).then(unwrap),
  });

  const invalidate = () => {
    void qc.invalidateQueries({ queryKey: ['report-schedules'] });
    void qc.invalidateQueries({ queryKey: ['notifications'] });
  };

  const createMutation = useMutation({
    mutationFn: (recipientEmails: string[]) =>
      api
        .post<ApiResponse<ReportSchedule>>(endpoints.reports.schedules, {
          name: name.trim(),
          reportType,
          format,
          frequency,
          recipientEmails,
          filters: currentFilters ?? undefined,
          isActive: true,
        })
        .then(unwrap),
    onSuccess: () => {
      setCreateOpen(false);
      setName('');
      setEmailsInput('');
      setFormError(null);
      setJobMessage('Scheduled report created.');
      invalidate();
    },
  });

  const toggleMutation = useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      api.patch<ApiResponse<ReportSchedule>>(endpoints.reports.scheduleUpdate(id), { isActive }).then(unwrap),
    onSuccess: invalidate,
  });

  const runOneMutation = useMutation({
    mutationFn: (id: string) => api.post<ApiResponse<unknown>>(endpoints.reports.scheduleRun(id)).then(unwrap),
    onSuccess: () => {
      setJobMessage('Scheduled report executed and queued for recipients.');
      invalidate();
    },
  });

  const runDueMutation = useMutation({
    mutationFn: () => api.post<ApiResponse<{ processed?: number }>>(endpoints.admin.runScheduledReports).then(unwrap),
    onSuccess: (res) => {
      setJobMessage(`Scheduled report job completed${typeof res?.processed === 'number' ? ` (${res.processed} processed)` : ''}.`);
      invalidate();
    },
  });

  const handleCreate = () => {
    setFormError(null);
    const parsed = emailsInput
      .split(/[\s,;]+/)
      .map((s) => s.trim())
      .filter(Boolean);
    if (name.trim().length < 3) {
      setFormError('Schedule name must be at least 3 characters.');
      return;
    }
    if (parsed.length === 0 || parsed.length > 20) {
      setFormError('Enter between 1 and 20 valid recipient email addresses.');
      return;
    }
    const invalid = parsed.find((email) => !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email));
    if (invalid) {
      setFormError(`Invalid email address: ${invalid}`);
      return;
    }
    createMutation.mutate(parsed);
  };

  const schedules = query.data ?? [];

  return (
    <Card className="mt-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <CalendarClock className="text-primary" />
          <div>
            <h2 className="text-lg font-bold text-text">Scheduled reports</h2>
            <p className="text-xs text-text-muted">Automate recurring CSV, Excel, or PDF reports to designated recipients.</p>
          </div>
        </div>
        <div className="flex flex-wrap gap-2">
          {canRunDueJob && (
            <Button variant="secondary" disabled={runDueMutation.isPending} onClick={() => runDueMutation.mutate()}>
              <Play size={15} />
              {runDueMutation.isPending ? 'Running due...' : 'Process due schedules'}
            </Button>
          )}
          {canManage && (
            <Button onClick={() => setCreateOpen(true)}>
              <Plus size={15} />
              New schedule
            </Button>
          )}
        </div>
      </div>

      {jobMessage && (
        <div className="mt-4 rounded-[var(--radius)] bg-success-soft p-3 text-sm font-medium text-success">
          {jobMessage}
        </div>
      )}

      {query.isLoading ? (
        <div className="mt-4">
          <LoadingScreen label="Loading report schedules..." />
        </div>
      ) : query.error ? (
        <div className="mt-4">
          <ErrorState error={query.error} retry={() => query.refetch()} />
        </div>
      ) : schedules.length === 0 ? (
        <div className="mt-4">
          <EmptyState
            title="No scheduled reports"
            description="Create a schedule to deliver recurring case or MIS reports automatically."
          />
        </div>
      ) : (
        <div className="mt-4 overflow-x-auto">
          <table className="min-w-full text-left text-sm">
            <thead className="border-b border-border bg-surface-muted text-xs uppercase tracking-wide text-text-muted">
              <tr>
                <th className="px-3 py-2.5">Name</th>
                <th className="px-3 py-2.5">Type / Format</th>
                <th className="px-3 py-2.5">Frequency</th>
                <th className="px-3 py-2.5">Recipients</th>
                <th className="px-3 py-2.5">Status</th>
                <th className="px-3 py-2.5">Next run</th>
                {canManage && <th className="px-3 py-2.5 text-right">Actions</th>}
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {schedules.map((item) => {
                const active = Boolean(item.isActive);
                return (
                  <tr key={item.id} className="hover:bg-surface-muted/50">
                    <td className="px-3 py-3">
                      <div className="font-semibold text-text">{item.name}</div>
                      {item.lastRunAt && (
                        <div className="text-xs text-text-muted">Last run: {formatDate(item.lastRunAt)}</div>
                      )}
                    </td>
                    <td className="px-3 py-3 text-text-muted">
                      {item.reportType} · {item.format}
                    </td>
                    <td className="px-3 py-3 text-text-muted">{item.frequency}</td>
                    <td className="px-3 py-3 text-xs text-text-muted">{item.recipientEmails}</td>
                    <td className="px-3 py-3">
                      <StatusBadge status={active ? 'ACTIVE' : 'INACTIVE'} />
                    </td>
                    <td className="px-3 py-3 text-xs text-text-muted">{formatDate(item.nextRunAt)}</td>
                    {canManage && (
                      <td className="px-3 py-3">
                        <div className="flex justify-end gap-2">
                          <Button
                            variant="secondary"
                            disabled={toggleMutation.isPending}
                            onClick={() => toggleMutation.mutate({ id: item.id, isActive: !active })}
                          >
                            {active ? 'Pause' : 'Resume'}
                          </Button>
                          <Button
                            variant="secondary"
                            disabled={runOneMutation.isPending}
                            onClick={() => runOneMutation.mutate(item.id)}
                          >
                            Run now
                          </Button>
                        </div>
                      </td>
                    )}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      <Modal
        open={createOpen}
        title="Schedule recurring report"
        description="Configure report type, delivery frequency, and recipient emails."
        onClose={() => setCreateOpen(false)}
      >
        <div className="space-y-4">
          <Input
            label="Schedule name"
            required
            placeholder="Weekly pending grievances digest"
            value={name}
            onChange={(e) => setName(e.target.value)}
          />
          <div className="grid gap-4 sm:grid-cols-3">
            <Select label="Report type" value={reportType} onChange={(e) => setReportType(e.target.value as 'CASES' | 'MIS')}>
              <option value="CASES">Case report</option>
              <option value="MIS">MIS summary</option>
            </Select>
            <Select label="Format" value={format} onChange={(e) => setFormat(e.target.value as 'CSV' | 'XLSX' | 'PDF')}>
              <option value="PDF">PDF</option>
              <option value="CSV">CSV</option>
              <option value="XLSX">Excel (XLSX)</option>
            </Select>
            <Select label="Frequency" value={frequency} onChange={(e) => setFrequency(e.target.value as 'DAILY' | 'WEEKLY' | 'MONTHLY')}>
              <option value="DAILY">Daily</option>
              <option value="WEEKLY">Weekly</option>
              <option value="MONTHLY">Monthly</option>
            </Select>
          </div>
          <Input
            label="Recipient emails (comma-separated)"
            required
            placeholder="nodal@gov.in, secretary@gov.in"
            value={emailsInput}
            onChange={(e) => setEmailsInput(e.target.value)}
          />
          {(formError || createMutation.error) && (
            <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
              {formError || (createMutation.error instanceof Error ? createMutation.error.message : 'Unable to save schedule.')}
            </p>
          )}
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setCreateOpen(false)}>
              Cancel
            </Button>
            <Button type="button" disabled={createMutation.isPending} onClick={handleCreate}>
              {createMutation.isPending ? 'Saving...' : 'Create schedule'}
            </Button>
          </div>
        </div>
      </Modal>
    </Card>
  );
}
