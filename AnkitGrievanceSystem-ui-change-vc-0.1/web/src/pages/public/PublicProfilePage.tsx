import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation } from '@tanstack/react-query';
import { CheckCircle2, MailCheck, ShieldCheck, UserRound } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, Input, Modal, PageHeader, Select, Textarea } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';
import { formatDate } from '../../utils/format';

const todayIso = () => new Date().toISOString().slice(0, 10);

const profileSchema = z.object({
  fullName: z.string().trim().min(2, 'Enter full name (minimum 2 characters).').max(150),
  email: z.string().trim().email('Enter a valid email address.').or(z.literal('')).optional(),
  gender: z.enum(['', 'MALE', 'FEMALE', 'OTHER', 'PREFER_NOT_TO_SAY']).optional(),
  dateOfBirth: z
    .string()
    .optional()
    .refine((value) => !value || (/^\d{4}-\d{2}-\d{2}$/.test(value) && value <= todayIso()), {
      message: 'Date of birth cannot be in the future.',
    }),
  districtId: z.string().optional(),
  address: z.string().max(500, 'Address cannot exceed 500 characters.').optional(),
});

type ProfileForm = z.infer<typeof profileSchema>;

export function PublicProfilePage() {
  const { session, refresh } = useAuth();
  const lookups = useLookups('public');
  const user = session?.user;
  const [savedMessage, setSavedMessage] = useState<string | null>(null);
  const [verifyOpen, setVerifyOpen] = useState(false);
  const [otp, setOtp] = useState('');
  const [debugOtp, setDebugOtp] = useState<string | null>(null);
  const [verifyMessage, setVerifyMessage] = useState<string | null>(null);

  const districts = useMemo(
    () => (lookups.data?.jurisdictions ?? []).filter((j: any) => j.unitType === 'DISTRICT'),
    [lookups.data],
  );

  const form = useForm<ProfileForm>({
    resolver: zodResolver(profileSchema),
    defaultValues: {
      fullName: user?.fullName ?? '',
      email: user?.email ?? '',
      gender: (user?.gender as ProfileForm['gender']) ?? '',
      dateOfBirth: user?.dateOfBirth ? String(user.dateOfBirth).slice(0, 10) : '',
      districtId: user?.districtId ?? '',
      address: user?.address ?? '',
    },
  });

  useEffect(() => {
    if (!user) return;
    form.reset({
      fullName: user.fullName ?? '',
      email: user.email ?? '',
      gender: (user.gender as ProfileForm['gender']) ?? '',
      dateOfBirth: user.dateOfBirth ? String(user.dateOfBirth).slice(0, 10) : '',
      districtId: user.districtId ?? '',
      address: user.address ?? '',
    });
  }, [user, form]);

  const updateMutation = useMutation({
    mutationFn: async (values: ProfileForm) => {
      await api.put(endpoints.publicProfile.update, {
        fullName: values.fullName.trim(),
        email: values.email?.trim() || undefined,
        gender: values.gender || undefined,
        dateOfBirth: values.dateOfBirth || undefined,
        districtId: values.districtId || undefined,
        address: values.address?.trim() || undefined,
      });
      await refresh();
    },
    onSuccess: () => {
      setSavedMessage('Citizen profile updated successfully.');
    },
  });

  const requestEmailOtpMutation = useMutation({
    mutationFn: async () =>
      unwrap(
        await api.post<ApiResponse<{ expiresInSeconds: number; debugOtp?: string }>>(
          endpoints.publicAuth.requestEmailVerification,
        ),
      ),
    onSuccess: (data) => {
      setDebugOtp(data.debugOtp ?? null);
      setOtp(data.debugOtp ?? '');
      setVerifyMessage(null);
      setVerifyOpen(true);
    },
  });

  const verifyEmailMutation = useMutation({
    mutationFn: async () => {
      await api.post(endpoints.publicAuth.verifyEmail, { otp: otp.trim() });
      await refresh();
    },
    onSuccess: () => {
      setVerifyOpen(false);
      setOtp('');
      setDebugOtp(null);
      setVerifyMessage('Email address verified successfully.');
    },
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setSavedMessage(null);
    await updateMutation.mutateAsync(values);
  });

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <PageHeader
        title="Citizen profile"
        description="Manage your registered contact details, district, and email verification status."
      />

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-4 border-b border-border pb-4">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-full bg-primary/10 text-primary">
              <UserRound size={20} />
            </div>
            <div>
              <h2 className="font-bold text-text">{user?.fullName || 'Citizen'}</h2>
              <p className="text-sm text-text-muted">Verified mobile: {user?.mobile || 'Not available'}</p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {user?.emailVerifiedAt ? (
              <span className="inline-flex items-center gap-1.5 rounded-full bg-success-soft px-3 py-1 text-xs font-semibold text-success">
                <ShieldCheck size={14} />
                Email verified ({formatDate(user.emailVerifiedAt)})
              </span>
            ) : (
              <span className="inline-flex items-center gap-1.5 rounded-full bg-warning-soft px-3 py-1 text-xs font-semibold text-warning">
                Email not verified
              </span>
            )}
            {user?.email && !user?.emailVerifiedAt && (
              <Button
                type="button"
                variant="secondary"
                onClick={() => requestEmailOtpMutation.mutate()}
                disabled={requestEmailOtpMutation.isPending}
              >
                <MailCheck size={16} />
                {requestEmailOtpMutation.isPending ? 'Sending OTP...' : 'Verify email'}
              </Button>
            )}
          </div>
        </div>

        {(savedMessage || verifyMessage) && (
          <div className="mt-4 flex items-center gap-2 rounded-[var(--radius)] bg-success-soft p-3 text-sm font-medium text-success">
            <CheckCircle2 size={16} />
            <span>{verifyMessage || savedMessage}</span>
          </div>
        )}

        {requestEmailOtpMutation.error && (
          <p className="mt-4 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
            {requestEmailOtpMutation.error instanceof Error
              ? requestEmailOtpMutation.error.message
              : 'Unable to send email verification OTP.'}
          </p>
        )}

        <form onSubmit={onSubmit} className="mt-5 grid gap-5 sm:grid-cols-2">
          <Input
            label="Full name"
            required
            {...form.register('fullName')}
            error={form.formState.errors.fullName?.message}
          />
          <Input
            label="Email address"
            type="email"
            placeholder="name@example.com"
            {...form.register('email')}
            error={form.formState.errors.email?.message}
          />
          <Select label="Gender" {...form.register('gender')} error={form.formState.errors.gender?.message}>
            <option value="">Select gender (optional)</option>
            <option value="MALE">Male</option>
            <option value="FEMALE">Female</option>
            <option value="OTHER">Other</option>
            <option value="PREFER_NOT_TO_SAY">Prefer not to say</option>
          </Select>
          <Input
            label="Date of birth"
            type="date"
            max={todayIso()}
            {...form.register('dateOfBirth')}
            error={form.formState.errors.dateOfBirth?.message}
          />
          <div className="sm:col-span-2">
            <Select label="District" {...form.register('districtId')} error={form.formState.errors.districtId?.message}>
              <option value="">Select district (optional)</option>
              {districts.map((d: any) => (
                <option key={d.id} value={d.id}>
                  {d.name}
                </option>
              ))}
            </Select>
          </div>
          <div className="sm:col-span-2">
            <Textarea
              label="Postal address"
              rows={3}
              placeholder="House/street, locality, city/village, PIN"
              {...form.register('address')}
              error={form.formState.errors.address?.message}
            />
          </div>

          {updateMutation.error && (
            <p className="sm:col-span-2 rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
              {updateMutation.error instanceof Error ? updateMutation.error.message : 'Unable to save profile.'}
            </p>
          )}

          <div className="sm:col-span-2 flex justify-end gap-3">
            <Button type="submit" disabled={updateMutation.isPending}>
              {updateMutation.isPending ? 'Saving...' : 'Save profile'}
            </Button>
          </div>
        </form>
      </Card>

      <Modal
        open={verifyOpen}
        title="Verify email address"
        description={`Enter the 6-digit verification code sent to ${user?.email || 'your email address'}.`}
        onClose={() => setVerifyOpen(false)}
      >
        <div className="space-y-4">
          {debugOtp && (
            <div className="rounded-[var(--radius)] bg-info-soft p-3 text-sm text-info">
              Demo OTP (DEV_RETURN_OTP): <strong>{debugOtp}</strong>
            </div>
          )}
          <Input
            label="6-digit OTP"
            value={otp}
            onChange={(e) => setOtp(e.target.value)}
            maxLength={6}
            placeholder="000000"
          />
          {verifyEmailMutation.error && (
            <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">
              {verifyEmailMutation.error instanceof Error
                ? verifyEmailMutation.error.message
                : 'Invalid or expired OTP.'}
            </p>
          )}
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setVerifyOpen(false)}>
              Cancel
            </Button>
            <Button
              type="button"
              onClick={() => verifyEmailMutation.mutate()}
              disabled={verifyEmailMutation.isPending || otp.trim().length !== 6}
            >
              {verifyEmailMutation.isPending ? 'Verifying...' : 'Confirm OTP'}
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
