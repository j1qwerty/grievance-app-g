import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { FolderSync, Plus } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { api, queryString, unwrap } from '../api/client';
import { endpoints } from '../api/endpoints';
import type { ApiResponse, FileMovementItem, Paginated } from '../api/types';
import { useAuth } from '../auth/AuthProvider';
import { useLookups } from '../hooks/useLookups';
import { formatDate } from '../utils/format';
import { Button, Card, ErrorState, Input, LoadingScreen, Modal, Select, StatusBadge, Textarea } from './ui';

export function CaseFileMovementsPanel({ grievanceId, referenceNo }: { grievanceId: string; referenceNo?: string }) {
  const { can } = useAuth();
  const lookups = useLookups();
  const qc = useQueryClient();
  const canManage = can('FILE_MOVEMENT_MANAGE');

  const [dispatchOpen, setDispatchOpen] = useState(false);
  const [returnTarget, setReturnTarget] = useState<string | null>(null);
  const [returnRemarks, setReturnRemarks] = useState('');
  const [form, setForm] = useState({
    fromSection: '',
    toSection: '',
    toJurisdictionId: '',
    purpose: '',
    remarks: '',
  });

  const query = useQuery({
    queryKey: ['file-movements', 'grievance', grievanceId],
    queryFn: () =>
      api
        .get<ApiResponse<Paginated<FileMovementItem>>>(
          `${endpoints.fileMovements.list}${queryString({ grievanceId, pageSize: 50 })}`,
        )
        .then(unwrap),
  });

  const invalidate = () => {
    void qc.invalidateQueries({ queryKey: ['file-movements'] });
    void qc.invalidateQueries({ queryKey: ['case', grievanceId] });
  };

  const dispatchMutation = useMutation({
    mutationFn: () =>
      api.post(endpoints.fileMovements.dispatch, {
        grievanceId,
        fileReference: referenceNo || undefined,
        fromSection: form.fromSection.trim() || undefined,
        toSection: form.toSection.trim(),
        toJurisdictionId: form.toJurisdictionId || undefined,
        purpose: form.purpose.trim(),
        remarks: form.remarks.trim() || undefined,
      }),
    onSuccess: () => {
      setDispatchOpen(false);
      setForm({ fromSection: '', toSection: '', toJurisdictionId: '', purpose: '', remarks: '' });
      invalidate();
    },
  });

  const receiveMutation = useMutation({
    mutationFn: (id: string) => api.post(endpoints.fileMovements.receive(id), {}),
    onSuccess: invalidate,
  });

  const returnMutation = useMutation({
    mutationFn: (id: string) =>
      api.post(endpoints.fileMovements.returnFile(id), { remarks: returnRemarks.trim() }),
    onSuccess: () => {
      setReturnTarget(null);
      setReturnRemarks('');
      invalidate();
    },
  });

  if (query.isLoading) return <LoadingScreen />;
  if (query.error) return <ErrorState error={query.error} retry={() => query.refetch()} />;

  const items = query.data?.items ?? [];

  return (
    <Card>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <FolderSync className="text-primary" />
          <h2 className="text-lg font-bold text-text">Physical file movement</h2>
        </div>
        <div className="flex flex-wrap gap-2">
          <Link to="/department/file-movements" className="text-sm font-semibold text-primary hover:underline self-center">
            Open full register
          </Link>
          {canManage && (
            <Button onClick={() => setDispatchOpen(true)}>
              <Plus size={16} />
              Dispatch file
            </Button>
          )}
        </div>
      </div>

      <div className="mt-4 space-y-3">
        {items.length ? (
          items.map((mv) => (
            <div key={mv.id} className="rounded-[var(--radius)] border border-border bg-surface-muted p-4">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <strong className="text-sm text-text">{mv.fileReference}</strong>
                  <p className="mt-0.5 text-xs text-text-muted">
                    {mv.fromSection || 'Origin'} → {mv.toSection}
                    {mv.toJurisdictionName ? ` (${mv.toJurisdictionName})` : ''}
                  </p>
                </div>
                <StatusBadge status={mv.status} />
              </div>
              <p className="mt-2 text-sm text-text">{mv.purpose}</p>
              {mv.remarks && <p className="mt-1 text-xs text-text-muted">Remarks: {mv.remarks}</p>}
              <div className="mt-3 flex flex-wrap items-center justify-between gap-2 text-xs text-text-muted">
                <span>
                  Current holder: {mv.currentHolderName || '—'} · Dispatched {formatDate(mv.dispatchedAt || mv.createdAt)}
                </span>
                {canManage && (
                  <div className="flex gap-2">
                    {(mv.status === 'DISPATCHED' || mv.status === 'IN_TRANSIT') && (
                      <Button
                        variant="secondary"
                        disabled={receiveMutation.isPending}
                        onClick={() => receiveMutation.mutate(mv.id)}
                      >
                        Mark received
                      </Button>
                    )}
                    {['DISPATCHED', 'IN_TRANSIT', 'RECEIVED'].includes(mv.status) && (
                      <Button variant="secondary" onClick={() => setReturnTarget(mv.id)}>
                        Return
                      </Button>
                    )}
                  </div>
                )}
              </div>
            </div>
          ))
        ) : (
          <p className="text-sm text-text-muted">No physical file movement has been recorded for this grievance.</p>
        )}
      </div>

      <Modal
        open={dispatchOpen}
        title="Dispatch grievance file"
        description={`Record physical file dispatch for ${referenceNo || grievanceId}.`}
        onClose={() => setDispatchOpen(false)}
      >
        <div className="space-y-4">
          <Input
            label="From section"
            placeholder="Origin section"
            value={form.fromSection}
            onChange={(e) => setForm({ ...form, fromSection: e.target.value })}
          />
          <Input
            label="To section"
            required
            placeholder="Destination section"
            value={form.toSection}
            onChange={(e) => setForm({ ...form, toSection: e.target.value })}
          />
          <Select
            label="To jurisdiction"
            value={form.toJurisdictionId}
            onChange={(e) => setForm({ ...form, toJurisdictionId: e.target.value })}
          >
            <option value="">Same / unspecified</option>
            {(lookups.data?.jurisdictions ?? []).map((j: any) => (
              <option key={j.id} value={j.id}>
                {j.name}
              </option>
            ))}
          </Select>
          <Input
            label="Purpose"
            required
            placeholder="Minimum 5 characters"
            value={form.purpose}
            onChange={(e) => setForm({ ...form, purpose: e.target.value })}
          />
          <Textarea
            label="Remarks"
            value={form.remarks}
            onChange={(e) => setForm({ ...form, remarks: e.target.value })}
          />
          {dispatchMutation.error && (
            <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
              {dispatchMutation.error instanceof Error ? dispatchMutation.error.message : 'Unable to dispatch file.'}
            </p>
          )}
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setDispatchOpen(false)}>
              Cancel
            </Button>
            <Button
              type="button"
              disabled={dispatchMutation.isPending || form.toSection.trim().length < 2 || form.purpose.trim().length < 5}
              onClick={() => dispatchMutation.mutate()}
            >
              {dispatchMutation.isPending ? 'Dispatching...' : 'Dispatch file'}
            </Button>
          </div>
        </div>
      </Modal>

      <Modal
        open={Boolean(returnTarget)}
        title="Return physical file"
        description="Enter return remarks (minimum 5 characters)."
        onClose={() => setReturnTarget(null)}
      >
        <div className="space-y-4">
          <Textarea
            label="Return remarks"
            required
            value={returnRemarks}
            onChange={(e) => setReturnRemarks(e.target.value)}
          />
          {returnMutation.error && (
            <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
              {returnMutation.error instanceof Error ? returnMutation.error.message : 'Unable to return file.'}
            </p>
          )}
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setReturnTarget(null)}>
              Cancel
            </Button>
            <Button
              type="button"
              disabled={returnMutation.isPending || returnRemarks.trim().length < 5}
              onClick={() => returnTarget && returnMutation.mutate(returnTarget)}
            >
              {returnMutation.isPending ? 'Returning...' : 'Confirm return'}
            </Button>
          </div>
        </div>
      </Modal>
    </Card>
  );
}
