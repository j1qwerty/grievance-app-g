import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation } from '@tanstack/react-query';
import { KeyRound, UserRoundCog } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { api } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, Input, PageHeader } from '../../components/ui';
const profileSchema = z.object({
  fullName: z.string().min(2),
  email: z.string().email().optional().or(z.literal('')),
  phone: z
    .string()
    .regex(/^\d{10}$/)
    .optional()
    .or(z.literal('')),
});
const passwordSchema = z
  .object({ currentPassword: z.string().min(8), newPassword: z.string().min(10), confirmPassword: z.string() })
  .refine((x) => x.newPassword === x.confirmPassword, { path: ['confirmPassword'], message: 'Passwords do not match.' });
export function ProfilePage() {
  const { session, refresh } = useAuth();
  const profile = useForm<z.infer<typeof profileSchema>>({
    resolver: zodResolver(profileSchema),
    values: { fullName: session?.user.fullName ?? '', email: session?.user.email ?? '', phone: session?.user.phone ?? '' },
  });
  const password = useForm<z.infer<typeof passwordSchema>>({ resolver: zodResolver(passwordSchema), defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' } });
  const update = useMutation({ mutationFn: (data: z.infer<typeof profileSchema>) => api.put(endpoints.profile, data), onSuccess: () => void refresh() });
  const change = useMutation({
    mutationFn: (data: z.infer<typeof passwordSchema>) => api.put(`${endpoints.profile}/password`, { currentPassword: data.currentPassword, newPassword: data.newPassword }),
    onSuccess: () => password.reset(),
  });
  return (
    <>
      <PageHeader title="My profile" description="Update contact information and maintain a strong password." />
      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <div className="flex items-center gap-2">
            <UserRoundCog className="text-primary" />
            <h2 className="text-lg font-bold text-text">Profile information</h2>
          </div>
          <form onSubmit={profile.handleSubmit((data) => update.mutate(data))} className="mt-5 space-y-4">
            <Input label="Full name" required {...profile.register('fullName')} error={profile.formState.errors.fullName?.message} />
            <Input label="Email" type="email" {...profile.register('email')} error={profile.formState.errors.email?.message} />
            <Input label="Phone" inputMode="numeric" maxLength={10} {...profile.register('phone')} error={profile.formState.errors.phone?.message} />
            <Input label="Jurisdiction" disabled value={session?.user.jurisdictionName ?? ''} />
            <Input label="Designation" disabled value={session?.user.designationName ?? ''} />
            {update.error && <p className="text-sm text-danger">{update.error instanceof Error ? update.error.message : 'Update failed.'}</p>}
            <Button type="submit" disabled={update.isPending}>
              {update.isPending ? 'Saving...' : 'Save profile'}
            </Button>
          </form>
        </Card>
        <Card>
          <div className="flex items-center gap-2">
            <KeyRound className="text-primary" />
            <h2 className="text-lg font-bold text-text">Change password</h2>
          </div>
          <form onSubmit={password.handleSubmit((data) => change.mutate(data))} className="mt-5 space-y-4">
            <Input label="Current password" type="password" required {...password.register('currentPassword')} error={password.formState.errors.currentPassword?.message} />
            <Input label="New password" type="password" required {...password.register('newPassword')} error={password.formState.errors.newPassword?.message} />
            <Input label="Confirm new password" type="password" required {...password.register('confirmPassword')} error={password.formState.errors.confirmPassword?.message} />
            {change.error && <p className="text-sm text-danger">{change.error instanceof Error ? change.error.message : 'Password change failed.'}</p>}
            <Button type="submit" disabled={change.isPending}>
              {change.isPending ? 'Changing...' : 'Change password'}
            </Button>
          </form>
        </Card>
      </div>
    </>
  );
}
