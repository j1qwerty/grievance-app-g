import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import type { Session } from '../../api/types';
import { OptionalModuleRoute, ProtectedRoute } from '../RouteGuards';

const moduleMocks = vi.hoisted(() => ({
  get: vi.fn(),
}));

vi.mock('../../api/client', () => ({
  api: { get: moduleMocks.get },
  unwrap: <T,>(response: { data: T }) => response.data,
}));

const state = vi.hoisted(() => ({
  session: null as Session | null,
  loading: false,
}));

vi.mock('../AuthProvider', () => ({
  useAuth: () => ({
    session: state.session,
    loading: state.loading,
    can: (permission: string) => state.session?.permissions.includes(permission) ?? false,
  }),
}));

function renderGuard(actorType: 'internal' | 'public', permission?: string, permissionsAny?: string[], protectedOnly?: boolean) {
  return render(
    <MemoryRouter initialEntries={['/secure']}>
      <Routes>
        <Route
          path="/secure"
          element={
            <ProtectedRoute actorType={actorType} permission={permission} permissionsAny={permissionsAny} protectedOnly={protectedOnly}>
              <div>Protected content</div>
            </ProtectedRoute>
          }
        />
        <Route path="/public/login" element={<div>Public login</div>} />
        <Route path="/department/login" element={<div>Internal login</div>} />
        <Route path="/public/dashboard" element={<div>Public cases</div>} />
        <Route path="/department/dashboard" element={<div>Internal dashboard</div>} />
        <Route path="/forbidden" element={<div>Forbidden</div>} />
      </Routes>
    </MemoryRouter>,
  );
}

function renderOptionalModuleGuard(module: 'legalManagement' | 'complianceManagement') {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={['/secure']}>
        <Routes>
          <Route
            path="/secure"
            element={
              <OptionalModuleRoute module={module}>
                <div>Optional module content</div>
              </OptionalModuleRoute>
            }
          />
          <Route path="/department/dashboard" element={<div>Internal dashboard</div>} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('ProtectedRoute', () => {
  beforeEach(() => {
    state.session = null;
    state.loading = false;
    moduleMocks.get.mockReset();
  });

  it('redirects an unauthenticated internal user to the internal login', () => {
    renderGuard('internal');
    expect(screen.getByText('Internal login')).toBeInTheDocument();
  });

  it('redirects an unauthenticated citizen to the public login', () => {
    renderGuard('public');
    expect(screen.getByText('Public login')).toBeInTheDocument();
  });

  it('prevents an actor type from opening the other portal', () => {
    state.session = {
      actorType: 'public',
      user: { id: 'PUB_1', fullName: 'Citizen' },
      roles: [],
      permissions: [],
      isProtected: false,
    };
    renderGuard('internal');
    expect(screen.getByText('Public cases')).toBeInTheDocument();
  });

  it('redirects to forbidden when the required permission is missing', () => {
    state.session = {
      actorType: 'internal',
      user: { id: 'USR_1', fullName: 'Officer' },
      roles: ['OFFICER'],
      permissions: ['CASE_VIEW_ASSIGNED'],
      isProtected: false,
    };
    renderGuard('internal', 'CASE_TRANSFER');
    expect(screen.getByText('Forbidden')).toBeInTheDocument();
  });

  it('renders content when actor type and permission match', () => {
    state.session = {
      actorType: 'internal',
      user: { id: 'USR_1', fullName: 'Manager' },
      roles: ['MANAGER'],
      permissions: ['CASE_TRANSFER'],
      isProtected: false,
    };
    renderGuard('internal', 'CASE_TRANSFER');
    expect(screen.getByText('Protected content')).toBeInTheDocument();
  });

  it('renders content when the session holds any one of the listed permissions', () => {
    state.session = {
      actorType: 'internal',
      user: { id: 'USR_1', fullName: 'Officer' },
      roles: ['GRIEVANCE_OFFICER'],
      permissions: ['CASEMGMT_VIEW_ASSIGNED'],
      isProtected: false,
    };
    renderGuard('internal', undefined, ['CASEMGMT_VIEW_ASSIGNED', 'CASEMGMT_VIEW_JURISDICTION', 'CASEMGMT_VIEW_STATE']);
    expect(screen.getByText('Protected content')).toBeInTheDocument();
  });

  it('redirects to forbidden when the session holds none of the listed permissions', () => {
    state.session = {
      actorType: 'internal',
      user: { id: 'USR_1', fullName: 'Reviewer' },
      roles: ['REVIEWER'],
      permissions: ['CASEMGMT_VIEW_JURISDICTION'],
      isProtected: false,
    };
    renderGuard('internal', undefined, ['CASEMGMT_VIEW_ASSIGNED', 'CASEMGMT_VIEW_STATE']);
    expect(screen.getByText('Forbidden')).toBeInTheDocument();
  });

  it('does not let a held permission bypass the single-permission guard', () => {
    state.session = {
      actorType: 'internal',
      user: { id: 'USR_1', fullName: 'Officer' },
      roles: ['GRIEVANCE_OFFICER'],
      permissions: ['CASEMGMT_VIEW_ASSIGNED'],
      isProtected: false,
    };
    renderGuard('internal', 'CASE_TRANSFER', ['CASEMGMT_VIEW_ASSIGNED']);
    expect(screen.getByText('Forbidden')).toBeInTheDocument();
  });

  it('redirects a scoped administrator away from global master data even when it holds the permission', () => {
    // SETTINGS_MANAGE reaches the organization directory and system settings only for a protected
    // system administrator. A scoped administrator holding the permission still receives 403, so the
    // route must refuse rather than render a page that can only fail.
    state.session = {
      actorType: 'internal',
      user: { id: 'USR_1', fullName: 'Scoped Administrator' },
      roles: ['SCOPED_ADMIN'],
      permissions: ['SETTINGS_MANAGE'],
      isProtected: false,
    };
    renderGuard('internal', 'SETTINGS_MANAGE', undefined, true);
    expect(screen.getByText('Forbidden')).toBeInTheDocument();
  });

  it('renders global master data for a protected system administrator', () => {
    state.session = {
      actorType: 'internal',
      user: { id: 'USR_2', fullName: 'System Administrator' },
      roles: ['ADMIN'],
      permissions: ['SETTINGS_MANAGE'],
      isProtected: true,
    };
    renderGuard('internal', 'SETTINGS_MANAGE', undefined, true);
    expect(screen.getByText('Protected content')).toBeInTheDocument();
  });
});

describe('OptionalModuleRoute', () => {
  beforeEach(() => {
    moduleMocks.get.mockReset();
  });

  it('redirects when an optional module is disabled', async () => {
    moduleMocks.get.mockResolvedValue({
      success: true,
      data: { legalManagement: false, complianceManagement: false },
    });
    renderOptionalModuleGuard('legalManagement');
    expect(await screen.findByText('Internal dashboard')).toBeInTheDocument();
    expect(screen.queryByText('Optional module content')).not.toBeInTheDocument();
  });

  it('renders the module only when the server flag is enabled', async () => {
    moduleMocks.get.mockResolvedValue({
      success: true,
      data: { legalManagement: true, complianceManagement: false },
    });
    renderOptionalModuleGuard('legalManagement');
    expect(await screen.findByText('Optional module content')).toBeInTheDocument();
  });

  it('fails closed when module availability cannot be loaded', async () => {
    moduleMocks.get.mockRejectedValue(new Error('Availability endpoint unavailable'));
    renderOptionalModuleGuard('complianceManagement');
    expect(await screen.findByText('Internal dashboard')).toBeInTheDocument();
    expect(screen.queryByText('Optional module content')).not.toBeInTheDocument();
  });
});
