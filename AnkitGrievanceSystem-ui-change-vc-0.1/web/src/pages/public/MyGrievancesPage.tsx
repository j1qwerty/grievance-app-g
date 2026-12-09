import { createColumnHelper } from '@tanstack/react-table';
import { useQuery } from '@tanstack/react-query';
import { FilePlus2 } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseListItem, Paginated } from '../../api/types';
import { DataTable } from '../../components/DataTable';
import { Button, ErrorState, LoadingScreen, PageHeader, SearchInput, StatusBadge } from '../../components/ui';
import { formatDate, slaState } from '../../utils/format';
const ch = createColumnHelper<CaseListItem>();
export function MyGrievancesPage() {
  const [search, setSearch] = useState('');
  const query = useQuery({
    queryKey: ['public-cases', search],
    queryFn: () => api.get<ApiResponse<Paginated<CaseListItem>>>(`${endpoints.publicCases.list}${queryString({ search, pageSize: 50 })}`).then(unwrap),
  });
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
    ch.accessor('status', {
      header: 'Status',
      cell: (x) => <StatusBadge status={x.getValue()} />,
    }),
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
    ch.accessor('createdAt', {
      header: 'Submitted',
      cell: (x) => formatDate(x.getValue()),
    }),
  ];
  return (
    <>
      <PageHeader
        title="My grievances"
        description="Review current status, expected resolution time, and the latest public updates."
        actions={
          <Link to="/public/submit-grievance">
            <Button>
              <FilePlus2 size={17} />
              New grievance
            </Button>
          </Link>
        }
      />
      <div className="mb-4 max-w-md">
        <SearchInput value={search} onChange={setSearch} placeholder="Search by reference or title" />
      </div>
      {query.isLoading ? <LoadingScreen /> : query.error ? <ErrorState error={query.error} retry={() => query.refetch()} /> : <DataTable data={query.data?.items ?? []} columns={columns} />}
    </>
  );
}
