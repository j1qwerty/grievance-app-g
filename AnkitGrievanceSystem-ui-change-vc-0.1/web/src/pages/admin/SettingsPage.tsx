import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Save } from 'lucide-react';
import { useEffect, useState } from 'react';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse } from '../../api/types';
import { Button, Card, ErrorState, LoadingScreen, PageHeader, Textarea } from '../../components/ui';

const OPTIONAL_MODULES = [
  {
    key: 'modules.legalManagement',
    title: 'Advocate / Legal Adviser Management',
    description: 'Adviser records, assignments, legal opinions, actions and adviser-specific dashboards.',
  },
  {
    key: 'modules.complianceManagement',
    title: 'Compliance & Contempt Management',
    description: 'Compliance obligations, Action Taken Reports, reminders, escalation and contempt-candidate review.',
  },
] as const;

function settingEnabled(valueJson?: string) {
  try {
    return JSON.parse(valueJson ?? '{}').enabled === true;
  } catch {
    return false;
  }
}
export function SettingsPage() {
  const qc = useQueryClient();
  const query = useQuery({ queryKey: ['settings'], queryFn: () => api.get<ApiResponse<any[]>>(endpoints.admin.settings).then(unwrap) });
  const [values, setValues] = useState<Record<string, string>>({});
  useEffect(() => {
    if (query.data) setValues(Object.fromEntries(query.data.map((x) => [x.key, JSON.stringify(JSON.parse(x.valueJson), null, 2)])));
  }, [query.data]);
  const optionalModuleSave = useMutation({
    mutationFn: ({ key, enabled }: { key: string; enabled: boolean }) =>
      api.put(`${endpoints.admin.settings}/${encodeURIComponent(key)}`, { value: { enabled } }),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: ['settings'] }),
        qc.invalidateQueries({ queryKey: ['optional-modules'] }),
      ]);
    },
  });
  const moduleEnabled = (key: string) => settingEnabled(query.data?.find((setting) => setting.key === key)?.valueJson);

  const save = useMutation({
    mutationFn: async (key: string) => {
      let value;
      try {
        value = JSON.parse(values[key]!);
      } catch {
        throw new Error('Setting value must be valid JSON.');
      }
      return api.put(`${endpoints.admin.settings}/${encodeURIComponent(key)}`, { value });
    },
    onSuccess: () => void qc.invalidateQueries({ queryKey: ['settings'] }),
  });
  return (
    <>
      <PageHeader title="System settings" description="Advanced JSON-backed settings. Changes are audited and should be reviewed before production use." />
      {query.isLoading ? (
        <LoadingScreen />
      ) : query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <div className="space-y-4">
          <Card>
            <div className="space-y-1">
              <h2 className="text-base font-bold text-text">Optional modules</h2>
              <p className="text-sm text-text-muted">
                These modules are disabled by default. Enabling a module exposes its pages and API; the case/hearing,
                notices and shared document repository workflows remain available independently.
              </p>
            </div>
            <div className="mt-4 space-y-3">
              {OPTIONAL_MODULES.map((module) => (
                <label key={module.key} className="flex cursor-pointer items-start gap-3 rounded-[var(--radius)] border border-border p-4">
                  <input
                    type="checkbox"
                    className="mt-1 size-4 accent-primary"
                    checked={moduleEnabled(module.key)}
                    disabled={optionalModuleSave.isPending}
                    onChange={(event) => optionalModuleSave.mutate({ key: module.key, enabled: event.target.checked })}
                    aria-label={`Enable ${module.title}`}
                  />
                  <span className="min-w-0 flex-1">
                    <span className="block font-semibold text-text">{module.title}</span>
                    <span className="mt-1 block text-sm text-text-muted">{module.description}</span>
                    <span className="mt-2 block text-xs text-text-muted">
                      {moduleEnabled(module.key) ? 'Enabled' : 'Disabled by default'}
                    </span>
                  </span>
                </label>
              ))}
            </div>
            {optionalModuleSave.error && (
              <p className="mt-3 text-sm text-danger">
                {optionalModuleSave.error instanceof Error ? optionalModuleSave.error.message : 'Module setting could not be saved.'}
              </p>
            )}
          </Card>
          {query.data?.filter((setting) => !OPTIONAL_MODULES.some((module) => module.key === setting.key)).map((s) => (
            <Card key={s.key}>
              <div className="flex flex-col gap-4 lg:flex-row lg:items-start">
                <div className="lg:w-72">
                  <h2 className="font-bold text-text">{s.key}</h2>
                  <p className="mt-1 text-xs text-text-muted">Last updated {new Date(s.updatedAt).toLocaleString('en-IN')}</p>
                </div>
                <div className="flex-1">
                  <Textarea value={values[s.key] ?? ''} onChange={(e) => setValues({ ...values, [s.key]: e.target.value })} />
                </div>
                <Button onClick={() => save.mutate(s.key)} disabled={save.isPending}>
                  <Save size={16} />
                  Save
                </Button>
              </div>
              {save.error && <p className="mt-3 text-sm text-danger">{save.error instanceof Error ? save.error.message : 'Save failed.'}</p>}
            </Card>
          ))}
        </div>
      )}
    </>
  );
}
