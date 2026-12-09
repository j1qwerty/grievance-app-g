import { createColumnHelper } from '@tanstack/react-table';
import { useInfiniteQuery } from '@tanstack/react-query';
import { useMemo, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseListItem, CursorPaginated } from '../../api/types';
import { CaseFilters, emptyCaseFilters } from '../../components/Filters';
import { DataTable } from '../../components/DataTable';
import { Button, ErrorState, LoadingScreen, PageHeader, StatusBadge } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
import { formatDate, slaState } from '../../utils/format';
const ch = createColumnHelper<CaseListItem>();
export function CaseListPage() {
  const location = useLocation();
  const [filters, setFilters] = useState(emptyCaseFilters);
  const lookups = useLookups();
  const config = useMemo(() => {
    if (location.pathname.endsWith('/assigned'))
      return {
        title: 'Assigned to me',
        description: 'Grievances where you are the current responsible officer.',
        endpoint: endpoints.cases.assigned,
      };
    if (location.pathname.endsWith('/jurisdiction'))
      return {
        title: 'Jurisdiction grievances',
        description: 'All grievances in your permitted geographic jurisdiction.',
        endpoint: endpoints.cases.jurisdiction,
      };
    if (location.pathname.endsWith('/escalated'))
      return {
        title: 'Escalated grievances',
        description: 'Cases that require higher-authority attention.',
        endpoint: endpoints.cases.escalated,
      };
    if (location.pathname.endsWith('/sla-warning'))
      return {
        title: 'SLA warning grievances',
        description: 'Active cases approaching their expected resolution deadline.',
        endpoint: endpoints.cases.warning,
      };
    if (location.pathname.endsWith('/sla-breached'))
      return {
        title: 'SLA breached grievances',
        description: 'Active cases whose expected resolution time has passed.',
        endpoint: endpoints.cases.breached,
      };
    return {
      title: 'Accessible grievances',
      description: 'Search and filter every grievance available under your permissions and scope.',
      endpoint: endpoints.cases.list,
    };
  }, [location.pathname]);
  const query = useInfiniteQuery({
    queryKey: ['cases', config.endpoint, filters],
    queryFn: ({ pageParam }) =>
      api.get<ApiResponse<CursorPaginated<CaseListItem>>>(`${config.endpoint}${queryString({ ...filters, pageSize: 50, ...(pageParam ? { cursor: pageParam } : {}) })}`).then(unwrap),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (lastPage) => lastPage.nextCursor,
  });
  const items = useMemo(() => query.data?.pages.flatMap((p) => p.items) ?? [], [query.data]);
  const columns = [
    ch.accessor('referenceNo', {
      header: 'Reference',
      cell: (x) => (
        <Link className="font-semibold text-primary hover:underline" to={`/department/cases/${x.row.original.id}`}>
          {x.getValue()}
        </Link>
      ),
    }),

    ch.accessor('title', {
      header: 'Grievance',
      cell: (x) => (
        <div>
          <strong className="block text-sm">{x.getValue()}</strong>
          <p className="mt-1 text-xs text-text-muted">
            {x.row.original.requesterName} {x.row.original.requesterMobile && `| ${x.row.original.requesterMobile}`}
          </p>
        </div>
      ),
    }),
    ch.accessor('createdAt', {
      header: 'Filed on',
      cell: (x) => <span className="text-sm text-text-muted">{formatDate(x.getValue())}</span>,
    }),
    ch.accessor('citizenUpdatedAt', {
      header: 'Citizen updated',
      cell: (x) => (
        <div className="inline-flex flex-col">
          {Boolean(x.row.original.hasUnreadCitizenUpdate) && (
            <span className="mb-1 inline-flex flex-col items-center rounded-full bg-info-soft px-2 py-0.5 text-xs font-medium text-info">
              <span>Citizen update</span>
              {/* <span>{x.row.original.citizenUpdatedAt}</span> */}
            </span>
          )}
          <span className="text-sm text-text-muted">{x.getValue() ? formatDate(x.getValue()) : '\u2014'}</span>
        </div>
      ),
    }),
    ch.accessor('status', {
      header: 'Status',
      cell: (x) => (
        <div className="flex flex-wrap items-center gap-1.5">
          <StatusBadge status={x.getValue()} />
          {Boolean(x.row.original.hasPendingTransferRequest) && <StatusBadge status="TRANSFER_REQUESTED" />}
        </div>
      ),
    }),
    ch.accessor('priorityName', { header: 'Priority' }),
    ch.accessor('jurisdictionName', { header: 'Jurisdiction' }),
    ch.accessor('categoryName', { header: 'Category' }),
    ch.accessor('assigneeName', {
      header: 'Assignee',
      cell: (x) => x.getValue() ?? 'Unassigned',
    }),
    ch.accessor('slaDueAt', {
      header: 'SLA',
      cell: (x) => {
        const state = slaState(x.getValue(), x.row.original.status);
        return (
          <div>
            <span className={state.kind === 'danger' ? 'font-semibold text-danger' : state.kind === 'warning' ? 'font-semibold text-warning' : ''}>{state.label}</span>
            <p className="mt-1 text-xs text-text-muted">{formatDate(x.getValue())}</p>
          </div>
        );
      },
    }),
  ];
  return (
    <>
      <PageHeader title={config.title} description={config.description} />
      <CaseFilters value={filters} onChange={setFilters} lookups={lookups.data} />
      <div className="mt-5">
        {query.isLoading ? (
          <LoadingScreen />
        ) : query.error ? (
          <ErrorState error={query.error} retry={() => query.refetch()} />
        ) : (
          <>
            <DataTable data={items} columns={columns} />
            {query.hasNextPage && (
              <div className="mt-4 flex justify-center">
                <Button onClick={() => query.fetchNextPage()} disabled={query.isFetchingNextPage}>
                  {query.isFetchingNextPage ? 'Loading more...' : 'Load more'}
                </Button>
              </div>
            )}
            {!query.hasNextPage && items.length > 0 && <p className="mt-4 text-center text-sm text-text-muted">All grievances loaded.</p>}
          </>
        )}
      </div>
    </>
  );
}
