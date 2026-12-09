import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeftRight, FolderSync, Plus, Search } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { api, queryString, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, FileMovementDetail, FileMovementItem, Paginated } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, Modal, PageHeader, Select, StatusBadge, Textarea } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
import { formatDate } from '../../utils/format';

export function FileMovementsPage() {
  const { can } = useAuth();
  const lookups = useLookups();
  const qc = useQueryClient();
  const canManage = can('FILE_MOVEMENT_MANAGE');

  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [page, setPage] = useState(1);
  const [dispatchOpen, setDispatchOpen] = useState(false);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [receiveRemarks, setReceiveRemarks] = useState('');
  const [returnRemarks, setReturnRemarks] = useState('');
  const [dispatchForm, setDispatchForm] = useState({
    fileReference: '',
    grievanceId: '',
    legalCaseId: '',
    fromSection: '',
    toSection: '',
    toJurisdictionId: '',
    purpose: '',
    remarks: '',
  });

  const list = useQuery({
    queryKey: ['file-movements', search, status, page],
    queryFn: () =>
      api
        .get<ApiResponse<Paginated<FileMovementItem>>>(
          `${endpoints.fileMovements.list}${queryString({
            search: search || undefined,
            status: status || undefined,
            page,
            pageSize: 25,
          })}`,
        )
        .then(unwrap),
  });

  const detail = useQuery({
    queryKey: ['file-movement-detail', detailId],
    enabled: Boolean(detailId),
    queryFn: () =>
      api
        .get<ApiResponse<FileMovementDetail>>(endpoints.fileMovements.detail(detailId || ''))
        .then(unwrap),
  });

  const invalidate = () => {
    void qc.invalidateQueries({ queryKey: ['file-movements'] });
    if (detailId) void qc.invalidateQueries({ queryKey: ['file-movement-detail', detailId] });
  };

  const dispatchMutation = useMutation({
    mutationFn: () =>
      api
        .post<ApiResponse<FileMovementDetail>>(endpoints.fileMovements.dispatch, {
          fileReference: dispatchForm.fileReference.trim() || undefined,
          grievanceId: dispatchForm.grievanceId.trim() || undefined,
          legalCaseId: dispatchForm.legalCaseId.trim() || undefined,
          fromSection: dispatchForm.fromSection.trim() || undefined,
          toSection: dispatchForm.toSection.trim(),
          toJurisdictionId: dispatchForm.toJurisdictionId || undefined,
          purpose: dispatchForm.purpose.trim(),
          remarks: dispatchForm.remarks.trim() || undefined,
        })
        .then(unwrap),
    onSuccess: (res) => {
      setDispatchOpen(false);
      setDispatchForm({
        fileReference: '',
        grievanceId: '',
        legalCaseId: '',
        fromSection: '',
        toSection: '',
        toJurisdictionId: '',
        purpose: '',
        remarks: '',
      });
      const createdId = String(res.movement?.id ?? '');
      if (createdId) setDetailId(createdId);
      invalidate();
    },
  });

  const receiveMutation = useMutation({
    mutationFn: (id: string) =>
      api
        .post<ApiResponse<FileMovementDetail>>(endpoints.fileMovements.receive(id), {
          remarks: receiveRemarks.trim() || undefined,
        })
        .then(unwrap),
    onSuccess: () => {
      setReceiveRemarks('');
      invalidate();
    },
  });

  const returnMutation = useMutation({
    mutationFn: (id: string) =>
      api
        .post<ApiResponse<FileMovementDetail>>(endpoints.fileMovements.returnFile(id), {
          remarks: returnRemarks.trim(),
        })
        .then(unwrap),
    onSuccess: () => {
      setReturnRemarks('');
      invalidate();
    },
  });

  const items = list.data?.items ?? [];
  const pagination = list.data?.pagination;
  const mv = detail.data?.movement;
  const mvStatus = String(mv?.status ?? '');

  return (
    <>
      <PageHeader
        title="Physical file movements"
        description="Track dispatch, receipt, custody holder, and return trail for physical grievance and legal case files."
        actions={
          canManage ? (
            <Button onClick={() => setDispatchOpen(true)}>
              <Plus size={16} />
              Dispatch file
            </Button>
          ) : undefined
        }
      />

      <Card className="mb-5">
        <div className="grid gap-4 md:grid-cols-[1fr_240px]">
          <label className="block">
            <span className="mb-1.5 block text-sm font-medium text-text">Search</span>
            <div className="relative">
              <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" />
              <input
                className="w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2.5 pl-9 text-sm text-text outline-none focus:border-focus-ring"
                placeholder="File reference, section, purpose..."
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
            <option value="DISPATCHED">Dispatched</option>
            <option value="IN_TRANSIT">In transit</option>
            <option value="RECEIVED">Received</option>
            <option value="RETURNED">Returned</option>
          </Select>
        </div>
      </Card>

      {list.isLoading ? (
        <LoadingScreen />
      ) : list.error ? (
        <ErrorState error={list.error} retry={() => list.refetch()} />
      ) : items.length === 0 ? (
        <EmptyState
          title="No file movements found"
          description="Dispatch a physical file or adjust the search and status filters."
        />
      ) : (
        <>
          <div className="overflow-x-auto rounded-[var(--radius)] border border-border bg-surface surface-shadow">
            <table className="min-w-full text-left text-sm">
              <thead className="border-b border-border bg-surface-muted text-xs uppercase tracking-wide text-text-muted">
                <tr>
                  <th className="px-4 py-3">File reference</th>
                  <th className="px-4 py-3">Linked record</th>
                  <th className="px-4 py-3">Movement</th>
                  <th className="px-4 py-3">Current holder</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3">Dispatched</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {items.map((item) => (
                  <tr key={item.id} className="hover:bg-surface-muted/60">
                    <td className="px-4 py-4">
                      <button
                        type="button"
                        onClick={() => setDetailId(item.id)}
                        className="font-semibold text-primary hover:underline"
                      >
                        {item.fileReference}
                      </button>
                      <div className="mt-1 text-xs text-text-muted">{item.purpose}</div>
                    </td>
                    <td className="px-4 py-4 text-text-muted">
                      {item.grievanceId ? (
                        <Link to={`/department/cases/${item.grievanceId}`} className="text-primary hover:underline">
                          {item.grievanceReference || item.grievanceId}
                        </Link>
                      ) : item.legalCaseId ? (
                        <Link to={`/department/case-management/${item.legalCaseId}`} className="text-primary hover:underline">
                          {item.caseNumber || item.legalCaseId}
                        </Link>
                      ) : (
                        '—'
                      )}
                    </td>
                    <td className="px-4 py-4 text-text">
                      <div>
                        {item.fromSection || 'Origin'} → <strong>{item.toSection}</strong>
                      </div>
                      {item.toJurisdictionName && (
                        <div className="mt-0.5 text-xs text-text-muted">{item.toJurisdictionName}</div>
                      )}
                    </td>
                    <td className="px-4 py-4 text-text-muted">{item.currentHolderName || '—'}</td>
                    <td className="px-4 py-4">
                      <StatusBadge status={item.status} />
                    </td>
                    <td className="px-4 py-4 text-text-muted">{formatDate(item.dispatchedAt || item.createdAt)}</td>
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
                <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((p) => Math.max(1, p - 1))}>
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

      <Modal
        open={dispatchOpen}
        title="Dispatch physical file"
        description="Provide either a Grievance ID or Legal Case ID along with destination section and purpose."
        onClose={() => setDispatchOpen(false)}
        size="lg"
      >
        <div className="grid gap-4 md:grid-cols-2">
          <Input
            label="Grievance ID"
            placeholder="GRV_... (optional if Legal Case ID set)"
            value={dispatchForm.grievanceId}
            onChange={(e) => setDispatchForm({ ...dispatchForm, grievanceId: e.target.value })}
          />
          <Input
            label="Legal case ID"
            placeholder="LGL_... (optional if Grievance ID set)"
            value={dispatchForm.legalCaseId}
            onChange={(e) => setDispatchForm({ ...dispatchForm, legalCaseId: e.target.value })}
          />
          <Input
            label="File reference (optional)"
            placeholder="Defaults to grievance/case reference"
            value={dispatchForm.fileReference}
            onChange={(e) => setDispatchForm({ ...dispatchForm, fileReference: e.target.value })}
          />
          <Input
            label="From section"
            placeholder="Origin section"
            value={dispatchForm.fromSection}
            onChange={(e) => setDispatchForm({ ...dispatchForm, fromSection: e.target.value })}
          />
          <Input
            label="To section"
            required
            placeholder="Destination section / desk"
            value={dispatchForm.toSection}
            onChange={(e) => setDispatchForm({ ...dispatchForm, toSection: e.target.value })}
          />
          <Select
            label="To jurisdiction"
            value={dispatchForm.toJurisdictionId}
            onChange={(e) => setDispatchForm({ ...dispatchForm, toJurisdictionId: e.target.value })}
          >
            <option value="">Same / unspecified jurisdiction</option>
            {(lookups.data?.jurisdictions ?? []).map((j: any) => (
              <option key={j.id} value={j.id}>
                {j.name}
              </option>
            ))}
          </Select>
        </div>
        <div className="mt-4 space-y-4">
          <Input
            label="Purpose"
            required
            placeholder="Minimum 5 characters (e.g. Hearing verification)"
            value={dispatchForm.purpose}
            onChange={(e) => setDispatchForm({ ...dispatchForm, purpose: e.target.value })}
          />
          <Textarea
            label="Remarks (optional)"
            value={dispatchForm.remarks}
            onChange={(e) => setDispatchForm({ ...dispatchForm, remarks: e.target.value })}
          />
        </div>
        {dispatchMutation.error && (
          <p className="mt-3 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
            {dispatchMutation.error instanceof Error ? dispatchMutation.error.message : 'Unable to dispatch file.'}
          </p>
        )}
        <div className="mt-5 flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={() => setDispatchOpen(false)}>
            Cancel
          </Button>
          <Button
            type="button"
            disabled={
              dispatchMutation.isPending ||
              (!dispatchForm.grievanceId.trim() && !dispatchForm.legalCaseId.trim()) ||
              dispatchForm.toSection.trim().length < 2 ||
              dispatchForm.purpose.trim().length < 5
            }
            onClick={() => dispatchMutation.mutate()}
          >
            <FolderSync size={16} />
            {dispatchMutation.isPending ? 'Dispatching...' : 'Dispatch file'}
          </Button>
        </div>
      </Modal>

      <Modal
        open={Boolean(detailId)}
        title={String(mv?.file_reference ?? mv?.fileReference ?? 'File movement details')}
        description="Custody status, receipt acknowledgment, return handling, and movement trail."
        onClose={() => setDetailId(null)}
        size="xl"
      >
        {detail.isLoading ? (
          <LoadingScreen />
        ) : detail.error ? (
          <ErrorState error={detail.error} retry={() => detail.refetch()} />
        ) : mv ? (
          <div className="space-y-5">
            <div className="flex flex-wrap items-start justify-between gap-3 rounded-[var(--radius)] bg-surface-muted p-4">
              <div>
                <p className="text-xs uppercase tracking-wide text-text-muted">Route &amp; purpose</p>
                <h3 className="mt-1 font-bold text-text">
                  {mv.from_section ?? mv.fromSection ?? 'Origin'} → {mv.to_section ?? mv.toSection}
                </h3>
                <p className="mt-1 text-sm text-text-muted">{mv.purpose}</p>
              </div>
              <StatusBadge status={mvStatus} />
            </div>

            {canManage && (mvStatus === 'DISPATCHED' || mvStatus === 'IN_TRANSIT') && (
              <Card>
                <h4 className="font-semibold text-text">Acknowledge receipt</h4>
                <div className="mt-3 flex flex-col gap-3 sm:flex-row">
                  <div className="flex-1">
                    <Input
                      placeholder="Optional receipt remarks"
                      value={receiveRemarks}
                      onChange={(e) => setReceiveRemarks(e.target.value)}
                    />
                  </div>
                  <Button
                    type="button"
                    onClick={() => receiveMutation.mutate(detailId!)}
                    disabled={receiveMutation.isPending}
                  >
                    {receiveMutation.isPending ? 'Recording...' : 'Mark received'}
                  </Button>
                </div>
                {receiveMutation.error && (
                  <p className="mt-2 text-xs text-danger">
                    {receiveMutation.error instanceof Error ? receiveMutation.error.message : 'Unable to mark received.'}
                  </p>
                )}
              </Card>
            )}

            {canManage && ['DISPATCHED', 'IN_TRANSIT', 'RECEIVED'].includes(mvStatus) && (
              <Card>
                <h4 className="font-semibold text-text">Return file</h4>
                <div className="mt-3 flex flex-col gap-3 sm:flex-row">
                  <div className="flex-1">
                    <Input
                      placeholder="Return remarks (minimum 5 characters)"
                      value={returnRemarks}
                      onChange={(e) => setReturnRemarks(e.target.value)}
                    />
                  </div>
                  <Button
                    type="button"
                    variant="secondary"
                    onClick={() => returnMutation.mutate(detailId!)}
                    disabled={returnMutation.isPending || returnRemarks.trim().length < 5}
                  >
                    <ArrowLeftRight size={16} />
                    {returnMutation.isPending ? 'Returning...' : 'Return file'}
                  </Button>
                </div>
                {returnMutation.error && (
                  <p className="mt-2 text-xs text-danger">
                    {returnMutation.error instanceof Error ? returnMutation.error.message : 'Unable to return file.'}
                  </p>
                )}
              </Card>
            )}

            <div>
              <h4 className="mb-3 font-semibold text-text">Movement trail</h4>
              <div className="space-y-2">
                {(detail.data?.trail ?? []).map((step) => (
                  <div key={step.id} className="rounded-[var(--radius)] border border-border p-3 text-sm">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <span className="font-medium text-text">
                        {step.fromSection || 'Origin'} → {step.toSection}
                      </span>
                      <StatusBadge status={step.status} />
                    </div>
                    <p className="mt-1 text-xs text-text-muted">{step.purpose}</p>
                    {step.remarks && <p className="mt-1 text-xs text-text">Remarks: {step.remarks}</p>}
                    <p className="mt-1 text-xs text-text-muted">
                      Holder: {step.currentHolderName || '—'} · Dispatched {formatDate(step.dispatchedAt)}
                      {step.receivedAt ? ` · Received ${formatDate(step.receivedAt)}` : ''}
                    </p>
                  </div>
                ))}
              </div>
            </div>
          </div>
        ) : null}
      </Modal>
    </>
  );
}
