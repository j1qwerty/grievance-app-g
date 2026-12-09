import { zodResolver } from '@hookform/resolvers/zod';
import { KeyRound, LockKeyhole, ShieldCheck } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { LanguageToggle } from '../../components/LanguageToggle';
import { Button, Card, Input, Modal, PageHeader } from '../../components/ui';
const schema = z.object({
  username: z.string().min(2),
  password: z.string().min(8),
});
const DEV_ACCOUNT_GROUPS = [
  {
    label: 'State authorities',
    jurisdiction: 'Uttar Pradesh (State)',
    accounts: [
      {
        designation: 'State Administrator',
        username: 'admin',
        password: 'Admin@12345',
      },
      {
        designation: 'State Nodal Officer',
        username: 'state.nodal',
        password: 'Officer@12345',
      },
    ],
  },
  {
    label: 'Lucknow officers',
    jurisdiction: 'Lucknow (District)',
    accounts: [
      {
        designation: 'District Grievance Manager',
        username: 'lucknow.manager',
        password: 'Officer@12345',
      },
      {
        designation: 'Reviewing Officer',
        username: 'lucknow.reviewer',
        password: 'Officer@12345',
      },
      {
        designation: 'Grievance Officer',
        username: 'lucknow.officer',
        password: 'Officer@12345',
      },
      {
        designation: 'Helpdesk Operator',
        username: 'helpdesk',
        password: 'Officer@12345',
      },
      {
        designation: 'View-only Officer',
        username: 'lucknow.viewer',
        password: 'Officer@12345',
      },
    ],
  },
  {
    label: 'Kanpur Nagar officers',
    jurisdiction: 'Kanpur Nagar (District)',
    accounts: [
      {
        designation: 'District Grievance Manager',
        username: 'kanpur.manager',
        password: 'Officer@12345',
      },
      {
        designation: 'Reviewing Officer',
        username: 'kanpur.reviewer',
        password: 'Officer@12345',
      },
      {
        designation: 'Grievance Officer',
        username: 'kanpur.officer',
        password: 'Officer@12345',
      },
      {
        designation: 'Helpdesk Operator',
        username: 'kanpur.helpdesk',
        password: 'Officer@12345',
      },
      {
        designation: 'View-only Officer',
        username: 'kanpur.viewer',
        password: 'Officer@12345',
      },
    ],
  },
] as const;
export function InternalLoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [forgotOpen, setForgotOpen] = useState(false);
  const [forgotStep, setForgotStep] = useState<'request' | 'reset'>('request');
  const [usernameOrEmail, setUsernameOrEmail] = useState('');
  const [otp, setOtp] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [debugOtp, setDebugOtp] = useState<string | null>(null);
  const [forgotError, setForgotError] = useState<string | null>(null);
  const [resetNotice, setResetNotice] = useState<string | null>(null);
  const [forgotPending, setForgotPending] = useState(false);
  const form = useForm<z.infer<typeof schema>>({
    resolver: zodResolver(schema),
    defaultValues: { username: 'admin', password: 'Admin@12345' },
  });
  const submit = form.handleSubmit(async (data) => {
    try {
      await login(data.username, data.password);
      navigate('/department/dashboard', { replace: true });
    } catch (e) {
      form.setError('root', {
        message: e instanceof Error ? e.message : 'Login failed.',
      });
    }
  });
  const openForgot = () => {
    setUsernameOrEmail(form.getValues('username') || '');
    setOtp('');
    setNewPassword('');
    setDebugOtp(null);
    setForgotError(null);
    setForgotStep('request');
    setForgotOpen(true);
  };
  const requestResetOtp = async () => {
    setForgotError(null);
    setForgotPending(true);
    try {
      const res = unwrap(
        await api.post<ApiResponse<{ expiresInSeconds: number; debugOtp?: string }>>(endpoints.auth.forgotPassword, {
          usernameOrEmail: usernameOrEmail.trim(),
        }),
      );
      setDebugOtp(res.debugOtp ?? null);
      if (res.debugOtp) setOtp(res.debugOtp);
      setForgotStep('reset');
    } catch (e) {
      setForgotError(e instanceof Error ? e.message : 'Unable to request password reset OTP.');
    } finally {
      setForgotPending(false);
    }
  };
  const confirmResetPassword = async () => {
    setForgotError(null);
    setForgotPending(true);
    try {
      await api.post(endpoints.auth.resetPassword, {
        usernameOrEmail: usernameOrEmail.trim(),
        otp: otp.trim(),
        newPassword,
      });
      setForgotOpen(false);
      setResetNotice('Password updated successfully. Sign in with your new password.');
    } catch (e) {
      setForgotError(e instanceof Error ? e.message : 'Unable to reset password.');
    } finally {
      setForgotPending(false);
    }
  };
  return (
    <div className="relative mx-auto flex min-h-[80vh] max-w-4xl items-center">
      <div className="fixed right-4 top-4 z-50">
        <LanguageToggle />
      </div>
      <div className="w-full">
        <div className="mb-6 flex justify-center">
          <span className="rounded-[calc(var(--radius)*1.2)] bg-primary p-4 text-primary-foreground">
            <ShieldCheck size={34} />
          </span>
        </div>
        <PageHeader title="Government user login" description="Secure access for officers, managers, reviewers, helpdesk operators, and administrators." />
        <Card>
          <form onSubmit={submit} className="mx-auto max-w-md space-y-5">
            {resetNotice && (
              <p className="rounded-[var(--radius)] bg-success-soft p-3 text-sm font-medium text-success">
                {resetNotice}
              </p>
            )}
            <Input label="Username" required autoComplete="username" {...form.register('username')} error={form.formState.errors.username?.message} />
            <Input label="Password" required type="password" autoComplete="current-password" {...form.register('password')} error={form.formState.errors.password?.message} />
            {form.formState.errors.root && <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{form.formState.errors.root.message}</p>}
            <Button type="submit" className="w-full" disabled={form.formState.isSubmitting}>
              <LockKeyhole size={17} />
              {form.formState.isSubmitting ? 'Signing in...' : 'Sign in securely'}
            </Button>
            <div className="text-center">
              <button type="button" onClick={openForgot} className="text-sm font-semibold text-primary hover:underline">
                Forgot or reset password?
              </button>
            </div>
          </form>
          <details open className="mt-6 rounded-[var(--radius)] border border-dashed border-warning bg-warning-soft/30 p-4">
            <summary className="cursor-pointer text-sm font-semibold text-warning">Demo officer quick logins</summary>
            <div className="mt-4 space-y-5">
              {DEV_ACCOUNT_GROUPS.map((group) => (
                <section key={group.jurisdiction}>
                  <div className="mb-2">
                    <h2 className="text-sm font-bold text-text">{group.label}</h2>
                    <p className="text-xs text-text-muted">Jurisdiction: {group.jurisdiction}</p>
                  </div>
                  <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
                    {group.accounts.map((account) => (
                      <button
                        key={account.username}
                        type="button"
                        onClick={() => {
                          form.setValue('username', account.username);
                          form.setValue('password', account.password);
                          form.clearErrors();
                        }}
                        className="rounded-[var(--radius)] border border-border bg-surface px-3 py-3 text-left text-xs hover:bg-surface-muted"
                      >
                        <strong className="block text-text">{account.designation}</strong>
                        <span className="mt-1 block text-text-muted">Username: {account.username}</span>
                        <span className="block text-text-muted">Password: {account.password}</span>
                      </button>
                    ))}
                  </div>
                </section>
              ))}
            </div>
          </details>
        </Card>
        <p className="mt-4 text-center text-xs leading-5 text-text-muted">Accounts lock temporarily after repeated failed attempts. All access and workflow actions are audited.</p>
      </div>
      <Modal
        open={forgotOpen}
        title="Reset officer password"
        description={forgotStep === 'request' ? 'Enter your username or registered email to receive a reset OTP.' : 'Enter the 6-digit OTP and choose a new password (minimum 10 characters).'}
        onClose={() => setForgotOpen(false)}
      >
        <div className="space-y-4">
          {forgotStep === 'request' ? (
            <>
              <Input
                label="Username or email"
                required
                value={usernameOrEmail}
                onChange={(e) => setUsernameOrEmail(e.target.value)}
                placeholder="e.g. admin or officer@gov.in"
              />
              {forgotError && <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{forgotError}</p>}
              <div className="flex justify-end gap-2">
                <Button type="button" variant="secondary" onClick={() => setForgotOpen(false)}>
                  Cancel
                </Button>
                <Button type="button" onClick={requestResetOtp} disabled={forgotPending || usernameOrEmail.trim().length < 2}>
                  {forgotPending ? 'Sending...' : 'Request OTP'}
                </Button>
              </div>
            </>
          ) : (
            <>
              {debugOtp && (
                <div className="rounded-[var(--radius)] bg-info-soft p-3 text-sm text-info">
                  Development OTP: <strong>{debugOtp}</strong>
                </div>
              )}
              <Input
                label="6-digit OTP"
                required
                maxLength={6}
                value={otp}
                onChange={(e) => setOtp(e.target.value)}
                placeholder="000000"
              />
              <Input
                label="New password"
                type="password"
                required
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                placeholder="Minimum 10 characters"
              />
              {forgotError && <p className="rounded-[var(--radius)] bg-danger-soft p-3 text-sm text-danger">{forgotError}</p>}
              <div className="flex justify-between gap-2">
                <Button type="button" variant="secondary" onClick={() => setForgotStep('request')}>
                  Back
                </Button>
                <div className="flex gap-2">
                  <Button type="button" variant="secondary" onClick={() => setForgotOpen(false)}>
                    Cancel
                  </Button>
                  <Button
                    type="button"
                    onClick={confirmResetPassword}
                    disabled={forgotPending || otp.trim().length !== 6 || newPassword.length < 10}
                  >
                    <KeyRound size={16} />
                    {forgotPending ? 'Resetting...' : 'Reset password'}
                  </Button>
                </div>
              </div>
            </>
          )}
        </div>
      </Modal>
    </div>
  );
}
