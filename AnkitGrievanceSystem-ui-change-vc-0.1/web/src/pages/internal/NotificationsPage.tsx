import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bell, CheckCheck, ExternalLink } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ActorType, ApiResponse, NotificationItem, Paginated } from '../../api/types';
import { Button, Card, EmptyState, ErrorState, LoadingScreen, PageHeader, Select } from '../../components/ui';
import { formatDate } from '../../utils/format';

export function NotificationsPage({ audience }: { audience: ActorType }) {
  const qc = useQueryClient();
  const navigate = useNavigate();
  const [channel, setChannel] = useState('');
  const queryKey = ['notifications', audience, channel] as const;
  const refreshCounts = () => {
    void qc.invalidateQueries({ queryKey: ['notifications'] });
    void qc.invalidateQueries({ queryKey: ['notification-unread'] });
  };
  const query = useQuery({
    queryKey,
    queryFn: () =>
      api
        .get<ApiResponse<Paginated<NotificationItem>>>(
          `${endpoints.notifications.list}${queryString({ pageSize: 100, channel: channel || undefined })}`,
        )
        .then(unwrap),
    refetchOnWindowFocus: true,
  });
  const read = useMutation({ mutationFn: (id: string) => api.patch(endpoints.notifications.read(id)), onSuccess: refreshCounts });
  const all = useMutation({ mutationFn: () => api.patch(endpoints.notifications.readAll), onSuccess: refreshCounts });
  const openNotification = async (notification: NotificationItem) => {
    if (!notification.readAt) await read.mutateAsync(notification.id);
    if (notification.grievanceId) navigate(audience === 'public' ? `/public/grievances/${notification.grievanceId}` : `/department/cases/${notification.grievanceId}`);
  };
  return (
    <>
      <PageHeader
        title="Notifications"
        description={audience === 'public' ? 'Updates about your submitted grievances.' : 'Assignment, transfer, escalation, status, and SLA events addressed to your account.'}
        actions={
          <div className="flex flex-wrap items-center gap-2">
            <Select
              aria-label="Channel"
              value={channel}
              onChange={(e) => setChannel(e.target.value)}
            >
              <option value="">All channels</option>
              <option value="IN_APP">In-app</option>
              <option value="EMAIL">Email</option>
              <option value="SMS">SMS</option>
            </Select>
            <Button variant="secondary" onClick={() => all.mutate()} disabled={all.isPending}>
              <CheckCheck size={16} />
              {all.isPending ? 'Marking...' : 'Mark all read'}
            </Button>
          </div>
        }
      />
      {query.isLoading ? (
        <LoadingScreen />
      ) : query.error ? (
        <ErrorState error={query.error} retry={() => query.refetch()} />
      ) : query.data?.items.length ? (
        <div className="space-y-3">
          {query.data.items.map((notification) => (
            <Card key={notification.id} className={notification.readAt ? '' : 'border-primary bg-info-soft/30'}>
              <div className="flex items-start gap-4">
                <span className={`rounded-full p-2 ${notification.readAt ? 'bg-surface-muted text-text-muted' : 'bg-secondary text-secondary-foreground'}`}>
                  <Bell size={18} />
                </span>
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div>
                      <div className="flex flex-wrap items-center gap-2">
                        <h2 className="font-bold text-text">{notification.title}</h2>
                        {!notification.readAt ? <span className="rounded-full bg-primary px-2 py-0.5 text-[11px] font-bold text-primary-foreground">New</span> : null}
                      </div>
                      <p className="mt-1 text-sm leading-6 text-text-muted">{notification.message}</p>
                    </div>
                    <div className="flex flex-wrap items-center gap-1.5">
                      <span className="rounded-full bg-surface-muted px-2.5 py-1 text-xs font-semibold text-text-muted">{notification.channel} · {notification.deliveryStatus}</span>
                      <span className="rounded-full bg-surface-muted px-2.5 py-1 text-xs font-semibold text-text-muted">{notification.eventCode.replaceAll('_', ' ')}</span>
                    </div>
                  </div>
                  <div className="mt-3 flex flex-wrap items-center justify-between gap-2">
                    <div className="flex flex-wrap gap-3 text-xs text-text-muted">
                      <time>{formatDate(notification.createdAt)}</time>
                      {notification.sentAt && <span>Sent {formatDate(notification.sentAt)}</span>}
                      {notification.deliveredAt && <span>Delivered {formatDate(notification.deliveredAt)}</span>}
                    </div>
                    <div className="flex items-center gap-2">
                      {!notification.readAt ? (
                        <Button variant="ghost" onClick={() => read.mutate(notification.id)} disabled={read.isPending}>
                          Mark read
                        </Button>
                      ) : null}
                      {notification.grievanceId ? (
                        <Button variant="secondary" onClick={() => void openNotification(notification)}>
                          <ExternalLink size={15} />
                          View grievance
                        </Button>
                      ) : null}
                    </div>
                  </div>
                </div>
              </div>
            </Card>
          ))}
        </div>
      ) : (
        <EmptyState title="No notifications" description="New grievance updates will appear here." />
      )}
    </>
  );
}
