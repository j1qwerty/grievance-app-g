import { useQuery } from '@tanstack/react-query';
import { Bell } from 'lucide-react';
import { Link } from 'react-router-dom';
import { api, unwrap } from '../api/client';
import { endpoints } from '../api/endpoints';
import type { ApiResponse, NotificationUnreadCount } from '../api/types';
import { useAuth } from '../auth/AuthProvider';

export function NotificationBell({ to }: { to: string }) {
  const { session } = useAuth();
  const query = useQuery({
    queryKey: ['notification-unread', session?.actorType, session?.user.id],
    queryFn: () => api.get<ApiResponse<NotificationUnreadCount>>(endpoints.notifications.unread).then(unwrap),
    enabled: Boolean(session),
    refetchInterval: 30_000,
    refetchOnWindowFocus: true,
  });
  const count = query.data?.count ?? 0;
  return (
    <Link to={to} aria-label={count ? `Notifications, ${count} unread` : 'Notifications'} className="relative rounded-full p-2 text-text-muted hover:bg-orange-700 hover:text-black">
      <Bell size={19} />
      {count > 0 ? (
        <span className="absolute -right-1 -top-1 inline-flex min-w-5 items-center justify-center rounded-full bg-danger px-1.5 py-0.5 text-[10px] font-bold leading-none text-white">
          {count > 99 ? '99+' : count}
        </span>
      ) : null}
    </Link>
  );
}
