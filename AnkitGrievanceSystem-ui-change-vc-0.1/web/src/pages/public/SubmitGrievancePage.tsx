import { zodResolver } from '@hookform/resolvers/zod';
import { FileCheck2, Send, Trash2, Upload } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, CaseDetail } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, Input, PageHeader, Select, Textarea } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
const todayIso = () => new Date().toISOString().slice(0, 10);

const schema = z.object({
  requesterName: z.string().min(2),
  requesterMobile: z.string().regex(/^\d{10}$/),
  requesterEmail: z.string().email().optional().or(z.literal('')),
  requesterAddress: z.string().max(500).optional(),
  jurisdictionId: z.string().min(1, 'Select a district.'),
  categoryId: z.string().min(1, 'Select a category.'),
  priorityId: z.string().min(1, 'Select a priority.'),
  title: z.string().min(5).max(200),
  description: z.string().min(20, 'Provide at least 20 characters.').max(5000),
  incidentDate: z
    .string()
    .optional()
    .refine((value) => !value || (/^\d{4}-\d{2}-\d{2}$/.test(value) && value <= todayIso()), {
      message: 'Incident date cannot be in the future.',
    }),
  location: z.string().max(500, 'Incident location cannot exceed 500 characters.').optional(),
});
type Form = z.infer<typeof schema>;
export function SubmitGrievancePage() {
  const { session } = useAuth();
  const lookups = useLookups('public');
  const navigate = useNavigate();
  const [files, setFiles] = useState<File[]>([]);
  const [dragging, setDragging] = useState(false);
  const [declaredTruthful, setDeclaredTruthful] = useState(false);
  const [declaredNoPending, setDeclaredNoPending] = useState(false);
  const [declaredConsent, setDeclaredConsent] = useState(false);
  const MAX_TOTAL_SIZE = (Number(import.meta.env.VITE_MAX_UPLOAD_SIZE) || 50) * 1024 * 1024;
  const MAX_TOTAL_SIZE_MB = Math.round(MAX_TOTAL_SIZE / 1024 / 1024);
  const addFiles = (newFiles: FileList | null) => {
    if (!newFiles) return;
    const incoming = Array.from(newFiles);
    const combined = [...files, ...incoming];
    const total = combined.reduce((s, f) => s + f.size, 0);
    if (total > MAX_TOTAL_SIZE) {
      form.setError('root', {
        message: `Total file size exceeds the ${MAX_TOTAL_SIZE_MB} MB limit (current: ${(total / 1024 / 1024).toFixed(1)} MB).`,
      });
      return;
    }
    form.clearErrors('root');
    setFiles(combined);
  };
  const removeFile = (index: number) => {
    setFiles((f) => {
      const next = f.filter((_, i) => i !== index);
      form.clearErrors('root');
      return next;
    });
  };
  const form = useForm<Form>({
    resolver: zodResolver(schema),
    defaultValues: {
      requesterName: session?.user.fullName ?? '',
      requesterMobile: session?.user.mobile ?? '',
      requesterEmail: session?.user.email ?? '',
      requesterAddress: session?.user.address ?? '',
      jurisdictionId: session?.user.districtId ?? '',
      categoryId: '',
      priorityId: 'PRI_MEDIUM',
      title: '',
      description: '',
      incidentDate: '',
      location: '',
    },
  });
  const submit = form.handleSubmit(async (data) => {
    try {
      const result = unwrap(
        await api.post<ApiResponse<CaseDetail>>(endpoints.publicCases.create, {
          ...data,
          incidentDate: data.incidentDate || undefined,
          location: data.location?.trim() || undefined,
        }),
      );
      for (const f of files) {
        const fd = new FormData();
        fd.append('documentType', 'SUPPORTING');
        fd.append('file', f);
        await api.post(endpoints.publicCases.documents(result.id), fd);
      }
      navigate(`/public/grievances/${result.id}`, {
        state: { submitted: true },
      });
    } catch (e) {
      form.setError('root', {
        message: e instanceof Error ? e.message : 'Submission failed.',
      });
    }
  });
  return (
    <>
      <PageHeader
        title="Submit a grievance"
        description="Choose the district and most specific service category so the routing engine can find the correct responsible designation."
        helpKey="public.submit"
      />
      <form onSubmit={submit} className="grid gap-6 lg:grid-cols-[1fr_340px]">
        <div className="space-y-6">
          <Card>
            <h2 className="text-lg font-bold text-text">Citizen details</h2>
            <p className="mt-1 text-sm text-text-muted">The verified mobile number cannot be changed for this submission.</p>
            <div className="mt-5 grid gap-4 md:grid-cols-2">
              <Input label="Full name" required {...form.register('requesterName')} error={form.formState.errors.requesterName?.message} />
              <Input label="Verified mobile" required disabled {...form.register('requesterMobile')} error={form.formState.errors.requesterMobile?.message} />
              <Input label="Email" type="email" {...form.register('requesterEmail')} error={form.formState.errors.requesterEmail?.message} />
              <Input label="Address or locality" {...form.register('requesterAddress')} error={form.formState.errors.requesterAddress?.message} />
            </div>
          </Card>
          <Card>
            <h2 className="text-lg font-bold text-text">Routing information</h2>
            <div className="mt-5 grid gap-4 md:grid-cols-2">
              <Select label="District" required {...form.register('jurisdictionId')} error={form.formState.errors.jurisdictionId?.message}>
                <option value="">Select district</option>
                {lookups.data?.jurisdictions
                  ?.filter((x: any) => x.unitType === 'DISTRICT')
                  .map((x: any) => (
                    <option key={x.id} value={x.id}>
                      {x.name}
                    </option>
                  ))}
              </Select>
              <Select label="Service category" required helpKey="public.submit" {...form.register('categoryId')} error={form.formState.errors.categoryId?.message}>
                <option value="">Select most specific category</option>
                {lookups.data?.categories?.map((x: any) => (
                  <option key={x.id} value={x.id}>
                    {'— '.repeat(Math.max(0, (x.level ?? 1) - 1))}
                    {x.name}
                  </option>
                ))}
              </Select>
              <Select label="Priority" required helpKey="case.sla" {...form.register('priorityId')} error={form.formState.errors.priorityId?.message}>
                <option value="">Select priority</option>
                {lookups.data?.priorities?.map((x: any) => (
                  <option key={x.id} value={x.id}>
                    {x.name} - {x.slaHours} hours
                  </option>
                ))}
              </Select>
            </div>
          </Card>
          <Card>
            <h2 className="text-lg font-bold text-text">Grievance details</h2>
            <div className="mt-5 space-y-4">
              <Input label="Short title" required placeholder="Describe the issue in one line" {...form.register('title')} error={form.formState.errors.title?.message} />
              <div className="grid gap-4 md:grid-cols-2">
                <Input
                  label="Incident date"
                  type="date"
                  max={todayIso()}
                  {...form.register('incidentDate')}
                  error={form.formState.errors.incidentDate?.message}
                />
                <Input
                  label="Incident location"
                  placeholder="Specific office, landmark, or area (optional)"
                  {...form.register('location')}
                  error={form.formState.errors.location?.message}
                />
              </div>
              <Textarea
                label="Detailed description"
                required
                placeholder="What happened, where, since when, and what action is expected?"
                {...form.register('description')}
                error={form.formState.errors.description?.message}
              />
            </div>
          </Card>
        </div>
        <aside className="space-y-5">
          <Card>
            <div className="flex items-center gap-2">
              <FileCheck2 className="text-primary" />
              <h2 className="font-bold text-text">Supporting documents</h2>
            </div>
            <p className="mt-2 text-sm leading-6 text-text-muted">
              Optional.Total size must be under ${MAX_TOTAL_SIZE_MB}
              MB. Files are scanned before acceptance.
            </p>
            {files.length > 0 && (
              <ul className="mt-4 space-y-2">
                {files.map((f, i) => (
                  <li key={i} className="flex items-center justify-between gap-3 rounded-[var(--radius)] bg-surface-muted px-3 py-2 text-sm">
                    <span className="truncate text-text">{f.name}</span>
                    <span className="shrink-0 text-xs text-text-muted">{(f.size / 1024 / 1024).toFixed(1)} MB</span>
                    <button type="button" onClick={() => removeFile(i)} className="shrink-0 text-danger hover:text-danger/80">
                      <Trash2 size={15} />
                    </button>
                  </li>
                ))}
              </ul>
            )}
            <label
              onDragOver={(e) => {
                e.preventDefault();
                setDragging(true);
              }}
              onDragLeave={() => setDragging(false)}
              onDrop={(e) => {
                e.preventDefault();
                setDragging(false);
                addFiles(e.dataTransfer.files);
              }}
              className={`mt-4 flex cursor-pointer flex-col items-center gap-2 rounded-[var(--radius)] border-2 border-dashed p-6 text-center transition ${dragging ? 'border-primary bg-primary/5' : 'border-border-strong hover:border-primary/50'}`}
            >
              <Upload className="text-text-muted" size={28} />
              <span className="text-sm font-medium text-text">Drop files here or click to browse</span>
              <span className="text-xs text-text-muted">PDF, DOC, DOCX, PPT, PPTX, XLS, XLSX, CSV, TXT, Images, Audio or Video</span>
              <input
                type="file"
                multiple
                accept="image/*,audio/*,video/*,.pdf,.doc,.docx,.ppt,.pptx,.xls,.xlsx,.csv,.txt,.rtf"
                className="hidden"
                onChange={(e) => {
                  addFiles(e.target.files);
                  e.target.value = '';
                }}
              />
            </label>
            <div className="mt-3 flex items-center justify-between text-xs text-text-muted">
              <span>
                {files.length} file{files.length !== 1 ? 's' : ''} selected
              </span>
              <span>
                {(files.reduce((s, f) => s + f.size, 0) / 1024 / 1024).toFixed(1)} / ${MAX_TOTAL_SIZE_MB} MB
              </span>
            </div>
          </Card>
          {form.formState.errors.root && <Card className="border-danger text-sm text-danger">{form.formState.errors.root.message}</Card>}
          <div className="space-y-3">
            <label className="flex cursor-pointer items-start gap-3 rounded-[var(--radius)] border border-border bg-surface-muted p-4">
              <input type="checkbox" checked={declaredTruthful} onChange={(e) => setDeclaredTruthful(e.target.checked)} className="mt-0.5 h-4 w-4 shrink-0 accent-primary" />
              <span className="text-xs leading-5 text-text-muted">
                I hereby declare that the information provided above is true and correct to the best of my knowledge and belief. I understand that submitting false or misleading information may
                result in legal consequences under applicable laws.
              </span>
            </label>
            <label className="flex cursor-pointer items-start gap-3 rounded-[var(--radius)] border border-border bg-surface-muted p-4">
              <input type="checkbox" checked={declaredNoPending} onChange={(e) => setDeclaredNoPending(e.target.checked)} className="mt-0.5 h-4 w-4 shrink-0 accent-primary" />
              <span className="text-xs leading-5 text-text-muted">
                I declare that no complaint or proceeding regarding the same subject matter is pending before any other department, tribunal, or court of law.
              </span>
            </label>
            <label className="flex cursor-pointer items-start gap-3 rounded-[var(--radius)] border border-border bg-surface-muted p-4">
              <input type="checkbox" checked={declaredConsent} onChange={(e) => setDeclaredConsent(e.target.checked)} className="mt-0.5 h-4 w-4 shrink-0 accent-primary" />
              <span className="text-xs leading-5 text-text-muted">
                I consent to the verification of the information provided herein and agree to cooperate with any inquiry or investigation initiated pursuant to this grievance.
              </span>
            </label>
          </div>
          <Button type="submit" className="w-full" disabled={form.formState.isSubmitting || !declaredTruthful || !declaredNoPending || !declaredConsent}>
            <Send size={17} />
            {form.formState.isSubmitting ? 'Submitting...' : 'Submit grievance'}
          </Button>
          <p className="text-xs leading-5 text-text-muted">After submission, you will receive a unique reference number and a complete public timeline.</p>
        </aside>
      </form>
    </>
  );
}
