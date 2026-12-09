import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Headphones, Send } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseDetail } from '../../api/types';
import { Button, Card, Input, PageHeader, Select, Textarea } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
const todayIso = () => new Date().toISOString().slice(0, 10);

const schema = z.object({
  requesterName: z.string().min(2),
  requesterMobile: z.string().regex(/^\d{10}$/),
  requesterEmail: z.string().email().optional().or(z.literal('')),
  requesterAddress: z.string().optional(),
  jurisdictionId: z.string().min(1),
  categoryId: z.string().min(1),
  priorityId: z.string().min(1),
  title: z.string().min(5),
  description: z.string().min(20),
  incidentDate: z
    .string()
    .optional()
    .refine((value) => !value || (/^\d{4}-\d{2}-\d{2}$/.test(value) && value <= todayIso()), {
      message: 'Incident date cannot be in the future.',
    }),
  location: z.string().max(500, 'Location cannot exceed 500 characters.').optional(),
});
type Form = z.infer<typeof schema>;
export function HelpdeskSubmissionPage() {
  const lookups = useLookups();
  const nav = useNavigate();
  const qc = useQueryClient();
  const form = useForm<Form>({
    resolver: zodResolver(schema),
    defaultValues: { requesterName: '', requesterMobile: '', requesterEmail: '', requesterAddress: '', jurisdictionId: '', categoryId: '', priorityId: 'PRI_MEDIUM', title: '', description: '', incidentDate: '', location: '' },
  });
  const mutation = useMutation({
    mutationFn: (data: Form) =>
      api
        .post<ApiResponse<CaseDetail>>(endpoints.cases.helpdesk, {
          ...data,
          incidentDate: data.incidentDate || undefined,
          location: data.location?.trim() || undefined,
        })
        .then(unwrap),
    onSuccess: (data) => {
      void qc.invalidateQueries({ queryKey: ['cases'] });
      nav(`/department/cases/${data.id}`);
    },
  });
  return (
    <>
      <PageHeader title="Register grievance at helpdesk" description="Create a citizen profile when needed, submit the grievance, and provide the generated reference number to the citizen." />
      <form onSubmit={form.handleSubmit((data) => mutation.mutate(data))} className="grid gap-6 lg:grid-cols-2">
        <Card>
          <div className="flex items-center gap-2">
            <Headphones className="text-primary" />
            <h2 className="text-lg font-bold text-text">Citizen information</h2>
          </div>
          <div className="mt-5 space-y-4">
            <Input label="Citizen full name" required {...form.register('requesterName')} error={form.formState.errors.requesterName?.message} />
            <Input label="Mobile number" required inputMode="numeric" maxLength={10} {...form.register('requesterMobile')} error={form.formState.errors.requesterMobile?.message} />
            <Input label="Email" type="email" {...form.register('requesterEmail')} error={form.formState.errors.requesterEmail?.message} />
            <Input label="Address or locality" {...form.register('requesterAddress')} />
          </div>
        </Card>
        <Card>
          <h2 className="text-lg font-bold text-text">Routing and grievance details</h2>
          <div className="mt-5 space-y-4">
            <Select label="District" required {...form.register('jurisdictionId')} error={form.formState.errors.jurisdictionId?.message}>
              <option value="">Select district</option>
              {lookups.data?.jurisdictions
                .filter((x: any) => x.unitType === 'DISTRICT')
                .map((x: any) => (
                  <option key={x.id} value={x.id}>
                    {x.name}
                  </option>
                ))}
            </Select>
            <Select label="Service category" required {...form.register('categoryId')} error={form.formState.errors.categoryId?.message}>
              <option value="">Select category</option>
              {lookups.data?.categories.map((x: any) => (
                <option key={x.id} value={x.id}>
                  {'— '.repeat(Math.max(0, (x.level ?? 1) - 1))}
                  {x.name}
                </option>
              ))}
            </Select>
            <Select label="Priority" required {...form.register('priorityId')} error={form.formState.errors.priorityId?.message}>
              <option value="">Select priority</option>
              {lookups.data?.priorities.map((x: any) => (
                <option key={x.id} value={x.id}>
                  {x.name} - {x.slaHours} hours
                </option>
              ))}
            </Select>
            <Input label="Short title" required {...form.register('title')} error={form.formState.errors.title?.message} />
            <div className="grid gap-4 sm:grid-cols-2">
              <Input label="Incident date" type="date" max={todayIso()} {...form.register('incidentDate')} error={form.formState.errors.incidentDate?.message} />
              <Input label="Incident location" placeholder="Optional" {...form.register('location')} error={form.formState.errors.location?.message} />
            </div>
            <Textarea label="Detailed description" required {...form.register('description')} error={form.formState.errors.description?.message} />
          </div>
        </Card>
        {mutation.error && <Card className="border-danger text-danger lg:col-span-2">{mutation.error instanceof Error ? mutation.error.message : 'Submission failed.'}</Card>}
        <div className="flex justify-end lg:col-span-2">
          <Button type="submit" disabled={mutation.isPending}>
            <Send size={17} />
            {mutation.isPending ? 'Registering...' : 'Register grievance'}
          </Button>
        </div>
      </form>
    </>
  );
}
