import { zodResolver } from '@hookform/resolvers/zod';
import { Search } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useSearchParams } from 'react-router-dom';
import { z } from 'zod';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseDetail } from '../../api/types';
import { Timeline } from '../../components/Timeline';
import { Button, Card, Input, LoadingScreen, PageHeader, StatusBadge } from '../../components/ui';
import { formatDate, text } from '../../utils/format';

const schema = z.object({
  referenceNo: z.string().min(8, 'Enter a valid reference number.'),
  mobile: z.string().regex(/^\d{10}$/, 'Enter the 10-digit mobile number used during submission.'),
});

type TrackForm = z.infer<typeof schema>;

export function TrackGrievancePage() {
  const [result, setResult] = useState<CaseDetail | null>(null);
  const [searching, setSearching] = useState(false);
  const [searchParams] = useSearchParams();
  const form = useForm<TrackForm>({
    resolver: zodResolver(schema),
    defaultValues: { referenceNo: searchParams.get('reference') ?? '', mobile: searchParams.get('mobile') ?? '' },
  });

  const submit = form.handleSubmit(async (data) => {
    try {
      setSearching(true);
      setResult(unwrap(await api.get<ApiResponse<CaseDetail>>(endpoints.publicCases.track(data.referenceNo.trim(), data.mobile))));
    } catch (error) {
      setResult(null);
      form.setError('root', {
        message: error instanceof Error ? error.message : 'No matching grievance was found.',
      });
    } finally {
      setSearching(false);
    }
  });

  useEffect(() => {
    const ref = searchParams.get('reference');
    const mob = searchParams.get('mobile');
    if (ref && mob) {
      submit();
    }
  }, []);

  return (
    <div className="mx-auto max-w-screen-2xl">
      <PageHeader title="Track a grievance" description="Enter the reference number and the mobile number used during submission. Login is not required." />
      <Card>
        <form onSubmit={submit} className="grid gap-4 sm:grid-cols-[1fr_1fr_auto]">
          <Input label="Reference number" required placeholder="UPGR-2026-..." {...form.register('referenceNo')} error={form.formState.errors.referenceNo?.message} />
          <Input label="Mobile number" required inputMode="numeric" maxLength={10} {...form.register('mobile')} error={form.formState.errors.mobile?.message} />
          <div className="self-end">
            <Button type="submit" disabled={form.formState.isSubmitting || searching}>
              <Search size={17} />
              {form.formState.isSubmitting || searching ? 'Searching...' : 'Track'}
            </Button>
          </div>
        </form>
        {form.formState.errors.root && <p className="mt-4 text-sm text-danger">{form.formState.errors.root.message}</p>}
      </Card>

      {searching && <LoadingScreen label="Looking up grievance..." />}

      {result && (
        <div className="mt-5 grid gap-5 lg:grid-cols-[1fr_1.3fr]">
          <div className="space-y-5">
            <Card>
              <div className="flex flex-wrap items-start justify-between gap-4">
                <div>
                  <p className="text-sm text-text-muted">{result.referenceNo ?? result.reference_no}</p>
                  <h2 className="mt-1 text-xl font-bold text-text">{result.title}</h2>
                </div>
                <StatusBadge status={result.status} />
              </div>
              <p className="mt-4 whitespace-pre-wrap text-sm leading-7 text-text-muted">{result.description}</p>
            </Card>
            <Card>
              <h2 className="font-bold text-text">Current information</h2>
              <dl className="mt-4 space-y-4 text-sm">
                {[
                  ['Status', result.status],
                  ['District', result.jurisdiction_name],
                  ['Service category', result.category_name],
                  ['Priority', result.priority_name],
                  ['Submitted', formatDate(result.created_at)],
                  ['Expected resolution', formatDate(result.sla_due_at)],
                  ['Resolved', formatDate(result.resolved_at)],
                  ['Closed', formatDate(result.closed_at)],
                ].map(([label, value]) => (
                  <div key={label}>
                    <dt className="text-xs uppercase tracking-wide text-text-muted">{label}</dt>
                    <dd className="mt-1 font-medium text-text">{text(value)}</dd>
                  </div>
                ))}
              </dl>
            </Card>
            {result.remarks?.length > 0 && (
              <Card>
                <h2 className="text-lg font-bold text-text">Public remarks and resolution</h2>
                <div className="mt-4 space-y-3">
                  {result.remarks.map((remark: any) => (
                    <div key={remark.id} className="rounded-[var(--radius)] bg-surface-muted p-4">
                      <StatusBadge status={remark.remark_type} />
                      <p className="mt-2 text-sm leading-6 text-text">{remark.message}</p>
                      <time className="mt-2 block text-xs text-text-muted">{formatDate(remark.created_at)}</time>
                    </div>
                  ))}
                </div>
              </Card>
            )}
          </div>
          <div className="space-y-5">
            <Card>
              <h2 className="text-lg font-bold text-text">Public timeline</h2>
              <p className="mt-1 text-sm text-text-muted">Only citizen-visible updates are shown here. Internal remarks and officer details remain private.</p>
              <div className="mt-5">
                <Timeline items={result.history ?? []} />
              </div>
            </Card>
          </div>
        </div>
      )}
    </div>
  );
}
