import { Clock } from 'lucide-react';
import type { TimelineItem } from '../api/types';
import { EmptyState, StatusBadge } from './ui';
export function Timeline({ items, internal = false }: { items: TimelineItem[]; internal?: boolean }) {
  if (!items?.length) return <EmptyState title="No timeline entries" description="Updates will appear here as the grievance moves through the workflow." />;
  return (
    <ol className="relative ml-3 border-l border-border pl-6">
      {items.map((item, index) => {
        const date = item.createdAt ?? item.created_at;
        const event = item.eventType ?? item.event_type ?? 'UPDATE';
        const message = internal ? (item.internal_message ?? item.message ?? item.public_message) : (item.message ?? item.public_message);
        const status = item.status ?? item.new_status;
        return (
          <li key={item.id ?? index} className="relative pb-6 last:pb-0">
            <span className="absolute -left-[2.05rem] top-1 flex h-5 w-5 items-center justify-center rounded-full border border-border bg-surface text-primary">
              <Clock size={11} />
            </span>
            <div className="flex flex-wrap items-center gap-2">
              <strong className="text-sm text-text">{event.replaceAll('_', ' ')}</strong>
              {status && <StatusBadge status={status} />}
            </div>
            <p className="mt-1 text-sm leading-6 text-text-muted">{message ?? 'Workflow updated.'}</p>
            {date && <time className="mt-1 block text-xs text-text-muted">{new Date(date).toLocaleString('en-IN')}</time>}
          </li>
        );
      })}
    </ol>
  );
}
