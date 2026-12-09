import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { Session } from '../../api/types';
import { AuthProvider, useAuth } from '../AuthProvider';

const mocks = vi.hoisted(() => ({
  get: vi.fn(),
  post: vi.fn(),
}));

vi.mock('../../api/client', () => ({
  api: { get: mocks.get, post: mocks.post },
  unwrap: <T,>(response: { data: T }) => response.data,
}));

const internalSession: Session = {
  actorType: 'internal',
  user: { id: 'USR_ADMIN', fullName: 'System Administrator', username: 'admin' },
  roles: ['SYSTEM_ADMIN'],
  permissions: ['USER_VIEW', 'CASE_VIEW_STATE'],
  isProtected: true,
};

function Harness() {
  const auth = useAuth();
  if (auth.loading) return <div>Loading</div>;
  return (
    <div>
      <span>{auth.session?.user.fullName ?? 'Signed out'}</span>
      <span>{auth.can('USER_VIEW') ? 'Can view users' : 'Cannot view users'}</span>
      <button onClick={() => void auth.login('admin', 'secret')}>Login</button>
      <button
        onClick={() =>
          void auth.verifyOtp({
            mobile: '9876543210',
            otp: '123456',
            fullName: 'Citizen User',
            gender: 'FEMALE',
            dateOfBirth: '1995-04-12',
            districtId: 'JUR_DIST_1',
          })
        }
      >
        Verify OTP
      </button>
      <button onClick={() => void auth.logout()}>Logout</button>
    </div>
  );
}

function renderProvider() {
  return render(
    <AuthProvider>
      <Harness />
    </AuthProvider>,
  );
}

// AuthProvider only calls /auth/me when the sessionStorage `loggedIn` hint is
// set, so cookie-session tests must opt in explicitly.
function markLoggedIn() {
  sessionStorage.setItem('loggedIn', 'true');
}

describe('AuthProvider', () => {
  beforeEach(() => {
    mocks.get.mockReset();
    mocks.post.mockReset();
    sessionStorage.clear();
  });

  it('restores an existing cookie session and exposes permissions', async () => {
    markLoggedIn();
    mocks.get.mockResolvedValueOnce({ success: true, data: internalSession });
    renderProvider();
    expect(await screen.findByText('System Administrator')).toBeInTheDocument();
    expect(screen.getByText('Can view users')).toBeInTheDocument();
  });

  it('does not request a session when there is no logged-in hint', async () => {
    mocks.get.mockResolvedValue({ success: true, data: internalSession });
    renderProvider();
    expect(await screen.findByText('Signed out')).toBeInTheDocument();
    expect(mocks.get).not.toHaveBeenCalled();
  });

  it('settles as signed out when session restoration fails', async () => {
    markLoggedIn();
    mocks.get.mockRejectedValueOnce(new Error('Unauthorized'));
    renderProvider();
    expect(await screen.findByText('Signed out')).toBeInTheDocument();
    expect(screen.getByText('Cannot view users')).toBeInTheDocument();
  });

  it('loads the session after login and clears it after logout', async () => {
    mocks.get.mockResolvedValue({ success: true, data: internalSession });
    mocks.post.mockResolvedValue({ success: true, data: null });
    renderProvider();
    expect(await screen.findByText('Signed out')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Login' }));
    expect(await screen.findByText('System Administrator')).toBeInTheDocument();
    expect(screen.getByText('Can view users')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Logout' }));
    await waitFor(() => expect(screen.getByText('Signed out')).toBeInTheDocument());
    expect(mocks.post).toHaveBeenCalledTimes(2);
    expect(sessionStorage.getItem('loggedIn')).toBeNull();
  });

  it('forwards optional citizen profile fields on OTP verification', async () => {
    mocks.post.mockResolvedValueOnce({ success: true, data: null });
    mocks.get.mockResolvedValueOnce({
      success: true,
      data: {
        actorType: 'public',
        user: { id: 'PUB_1', fullName: 'Citizen User', mobile: '9876543210' },
        roles: [],
        permissions: [],
        isProtected: false,
      },
    });
    renderProvider();
    expect(await screen.findByText('Signed out')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Verify OTP' }));
    expect(await screen.findByText('Citizen User')).toBeInTheDocument();
    expect(mocks.post).toHaveBeenCalledWith('/public/auth/verify-otp', {
      mobile: '9876543210',
      otp: '123456',
      fullName: 'Citizen User',
      gender: 'FEMALE',
      dateOfBirth: '1995-04-12',
      districtId: 'JUR_DIST_1',
    });
  });
});
