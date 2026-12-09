import { useQuery } from '@tanstack/react-query';
import { api, unwrap } from '../api/client';
import { endpoints } from '../api/endpoints';
import type { ApiResponse } from '../api/types';
export function useLookups(scope: 'public' | 'internal' = 'internal') {
  return useQuery({
    queryKey: ['lookups', scope],
    queryFn: () => api.get<ApiResponse<any>>(scope === 'public' ? endpoints.lookups.public : endpoints.lookups.internal).then(unwrap),
    staleTime: 300000,
  });
}
