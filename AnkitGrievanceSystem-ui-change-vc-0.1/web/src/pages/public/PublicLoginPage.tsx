import { zodResolver } from '@hookform/resolvers/zod';
import { KeyRound, Phone, ShieldCheck } from 'lucide-react';
import { useMemo, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useLocation, useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, Input, PageHeader, Select } from '../../components/ui';
import { useLookups } from '../../hooks/useLookups';

const todayIso = () => new Date().toISOString().slice(0, 10);

const mobileSchema = z.object({ mobile: z.string().regex(/^\d{10}$/, 'Enter a valid 10-digit mobile number.') });
const otpSchema = z.object({
  otp: z.string().length(6, 'Enter the 6-digit OTP.'),
  fullName: z.string().min(2, 'Enter your full name.').optional().or(z.literal('')),
  email: z.string().email('Enter a valid email.').optional().or(z.literal('')),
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
const DEV_MOBILE = import.meta.env.DEV ? '9876543210' : '';
export function PublicLoginPage() {
  const { requestOtp, verifyOtp } = useAuth();
  const lookups = useLookups('public');
  const districts = useMemo(
    () => (lookups.data?.jurisdictions ?? []).filter((j: any) => j.unitType === 'DISTRICT'),
    [lookups.data],
  );
  const navigate = useNavigate();
  const location = useLocation();
  const [step, setStep] = useState<'mobile' | 'otp'>('mobile');
  const [mobile, setMobile] = useState('');
  const [debugOtp, setDebugOtp] = useState<string>();
  const [message, setMessage] = useState('');
  const m = useForm<z.infer<typeof mobileSchema>>({ resolver: zodResolver(mobileSchema), defaultValues: { mobile: DEV_MOBILE } });
  const o = useForm<z.infer<typeof otpSchema>>({
    resolver: zodResolver(otpSchema),
    defaultValues: { otp: '', fullName: '', email: '', gender: '', dateOfBirth: '', districtId: '', address: '' },
  });
  const submitMobile = m.handleSubmit(async (data) => {
    try {
      const result = await requestOtp(data.mobile);
      setMobile(data.mobile);
      setDebugOtp(result.debugOtp);
      // Autofill whenever the server returns a demo OTP. Its presence means
      // the deployment opted into demo mode via DEV_RETURN_OTP (works in
      // production builds too, not just `vite dev`).
      if (result.debugOtp) {
        o.setValue('otp', result.debugOtp);
      }
      setStep('otp');
      setMessage('OTP sent. It expires in five minutes.');
    } catch (e) {
      m.setError('root', { message: e instanceof Error ? e.message : 'Unable to request OTP.' });
    }
  });
  const submitOtp = o.handleSubmit(async (data) => {
    try {
      await verifyOtp({
        mobile,
        otp: data.otp,
        fullName: data.fullName || undefined,
        email: data.email || undefined,
        gender: data.gender || undefined,
        dateOfBirth: data.dateOfBirth || undefined,
        districtId: data.districtId || undefined,
        address: data.address?.trim() || undefined,
      });
      navigate((location.state as any)?.from?.pathname ?? '/public/dashboard', { replace: true });
    } catch (e) {
      o.setError('root', { message: e instanceof Error ? e.message : 'OTP verification failed.' });
    }
  });
  return (
    <div className="mx-auto max-w-lg">
      <PageHeader title="Citizen login" description="Verify your mobile number to submit and manage your grievances." />
      <Card>
        {step === 'mobile' ? (
          <form onSubmit={submitMobile} className="space-y-5">
            <div className="rounded-[var(--radius)] bg-info-soft p-4 text-sm text-info">
              <Phone className="mb-2" />
              Your mobile number is used to protect access to your grievance history.
            </div>
            <Input label="Mobile number" required inputMode="numeric" maxLength={10} placeholder="10-digit mobile number" {...m.register('mobile')} error={m.formState.errors.mobile?.message} />
            {m.formState.errors.root && <p className="text-sm text-danger">{m.formState.errors.root.message}</p>}
            <Button type="submit" className="w-full" disabled={m.formState.isSubmitting}>
              {m.formState.isSubmitting ? 'Sending OTP...' : 'Request OTP'}
            </Button>
          </form>
        ) : (
          <form onSubmit={submitOtp} className="space-y-5">
            <div className="rounded-[var(--radius)] bg-success-soft p-4 text-sm text-success">
              <ShieldCheck className="mb-2" />
              {message} Mobile: {mobile}
            </div>
            {debugOtp && (
              <div className="rounded-[var(--radius)] border border-warning bg-warning-soft p-3 text-sm text-warning">
                Development OTP: <strong>{debugOtp}</strong>
              </div>
            )}
            <Input label="OTP" required inputMode="numeric" maxLength={6} placeholder="6-digit OTP" {...o.register('otp')} error={o.formState.errors.otp?.message} />
            <Input label="Full name" placeholder="Required only for first login" {...o.register('fullName')} error={o.formState.errors.fullName?.message} />
            <Input label="Email" type="email" placeholder="Optional" {...o.register('email')} error={o.formState.errors.email?.message} />
            <details className="rounded-[var(--radius)] border border-border bg-surface-muted/40 p-3">
              <summary className="cursor-pointer text-sm font-medium text-text">Optional citizen profile details</summary>
              <div className="mt-3 grid gap-3 sm:grid-cols-2">
                <Select label="Gender" {...o.register('gender')} error={o.formState.errors.gender?.message}>
                  <option value="">Prefer not to specify</option>
                  <option value="MALE">Male</option>
                  <option value="FEMALE">Female</option>
                  <option value="OTHER">Other</option>
                  <option value="PREFER_NOT_TO_SAY">Prefer not to say</option>
                </Select>
                <Input
                  label="Date of birth"
                  type="date"
                  max={todayIso()}
                  {...o.register('dateOfBirth')}
                  error={o.formState.errors.dateOfBirth?.message}
                />
                <div className="sm:col-span-2">
                  <Select label="District" {...o.register('districtId')} error={o.formState.errors.districtId?.message}>
                    <option value="">Select district (optional)</option>
                    {districts.map((d: any) => (
                      <option key={d.id} value={d.id}>
                        {d.name}
                      </option>
                    ))}
                  </Select>
                </div>
                <div className="sm:col-span-2">
                  <Input
                    label="Postal address"
                    placeholder="House/street, city/village"
                    {...o.register('address')}
                    error={o.formState.errors.address?.message}
                  />
                </div>
              </div>
            </details>
            {o.formState.errors.root && <p className="text-sm text-danger">{o.formState.errors.root.message}</p>}
            <div className="flex gap-3">
              <Button type="button" variant="secondary" onClick={() => setStep('mobile')}>
                Change number
              </Button>
              <Button type="submit" className="flex-1" disabled={o.formState.isSubmitting}>
                <KeyRound size={17} />
                {o.formState.isSubmitting ? 'Verifying...' : 'Verify and continue'}
              </Button>
            </div>
          </form>
        )}
      </Card>
    </div>
  );
}
