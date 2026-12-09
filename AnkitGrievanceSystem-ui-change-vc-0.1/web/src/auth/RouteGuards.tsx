import type { ReactNode } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from './AuthProvider';
import { LoadingScreen } from '../components/ui';
import { api, unwrap } from '../api/client';
import { endpoints } from '../api/endpoints';
import type { ApiResponse } from '../api/types';

export type OptionalModuleName = 'legalManagement' | 'complianceManagement';
export type OptionalModuleFlags = Record<OptionalModuleName, boolean>;

export function useOptionalModuleFlags() {
  return useQuery({
    queryKey: ['optional-modules'],
    queryFn: () => api.get<ApiResponse<OptionalModuleFlags>>(endpoints.system.modules).then(unwrap),
    staleTime: 30_000,
  });
}

export function OptionalModuleRoute({
  module,
  children,
  disabledRedirectTo = '/department/dashboard',
}: {
  module: OptionalModuleName;
  children: ReactNode;
  disabledRedirectTo?: string;
}) {
  const modules = useOptionalModuleFlags();
  if (modules.isLoading) return <LoadingScreen />;
  if (modules.isError || modules.data?.[module] !== true) {
    return <Navigate to={disabledRedirectTo} replace />;
  }
  return children;
}
export function ProtectedRoute({ actorType, permission, permissionsAny, protectedOnly, children }: { actorType: 'internal' | 'public'; permission?: string | undefined; permissionsAny?: string[] | undefined; protectedOnly?: boolean | undefined; children: ReactNode }) {
  const { session, loading } = useAuth();
  const location = useLocation();
  if (loading) return <LoadingScreen />;
  if (!session) return <Navigate to={actorType === 'public' ? '/public/login' : '/department/login'} state={{ from: location }} replace />;
  if (session.actorType !== actorType) return <Navigate to={session.actorType === 'public' ? '/public/dashboard' : '/department/dashboard'} replace />;
  if (permission && !session.permissions.includes(permission)) return <Navigate to="/forbidden" replace />;
  if (permissionsAny && !permissionsAny.some((item) => session.permissions.includes(item))) return <Navigate to="/forbidden" replace />;
  // Global master data is restricted server-side to a protected system administrator, so a
  // scoped administrator holding the permission still receives 403. Refuse here as well, or the
  // user reaches a page that can only ever fail.
  if (protectedOnly && !session.isProtected) return <Navigate to="/forbidden" replace />;
  return children;
}
export function Permission({ permission, children, fallback = null }: { permission: string; children: ReactNode; fallback?: ReactNode }) {
  const { can } = useAuth();
  return can(permission) ? children : fallback;
}
