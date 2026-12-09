import { useState } from 'react';
import { ChevronDown, Filter } from 'lucide-react';
import { SearchInput, Select, Button } from './ui';
import type { LookupItem } from '../api/types';
export interface CaseFiltersValue {
  search: string;
  status: string;
  priorityId: string;
  categoryId: string;
  jurisdictionId: string;
  slaStatus: string;
  dateFrom: string;
  dateTo: string;
}
export const emptyCaseFilters: CaseFiltersValue = { search: '', status: '', priorityId: '', categoryId: '', jurisdictionId: '', slaStatus: '', dateFrom: '', dateTo: '' };
export function CaseFilters({
  value,
  onChange,
  lookups,
  showJurisdiction = true,
}: {
  value: CaseFiltersValue;
  onChange: (next: CaseFiltersValue) => void;
  lookups?: {
    statuses?: string[];
    priorities?: LookupItem[];
    categories?: LookupItem[];
    jurisdictions?: LookupItem[];
  };
  showJurisdiction?: boolean;
}) {
  const set = (key: keyof CaseFiltersValue, next: string) => onChange({ ...value, [key]: next });
  const [open, setOpen] = useState(false);
  const activeCount = Object.entries(value).filter(([, v]) => v !== '').length;
  return (
    <div>
      <div className="md:hidden">
        <Button variant="secondary" onClick={() => setOpen(!open)} className="w-full">
          <Filter size={16} />
          <span>Filters</span>
          {activeCount > 0 && <span className="ml-auto rounded-full bg-primary px-2 py-0.5 text-xs text-white">{activeCount}</span>}
          <ChevronDown size={16} className={`transition-transform ${open ? 'rotate-180' : ''}`} />
        </Button>
      </div>
      <div className={`mt-3 md:mt-0 ${open ? 'block' : 'hidden'} md:block`}>
        <div className="grid gap-3 rounded-[var(--radius)] border border-border bg-surface p-4 md:grid-cols-2 xl:grid-cols-4">
      <SearchInput value={value.search} onChange={(v) => set('search', v)} placeholder="Reference, title, citizen, mobile" />
      <Select value={value.status} onChange={(e) => set('status', e.target.value)} aria-label="Status">
        <option value="">All statuses</option>
        {lookups?.statuses?.map((x) => (
          <option key={x} value={x}>
            {x.replaceAll('_', ' ')}
          </option>
        ))}
      </Select>
      <Select value={value.priorityId} onChange={(e) => set('priorityId', e.target.value)} aria-label="Priority">
        <option value="">All priorities</option>
        {lookups?.priorities?.map((x) => (
          <option key={x.id} value={x.id}>
            {x.name}
          </option>
        ))}
      </Select>
      <Select value={value.categoryId} onChange={(e) => set('categoryId', e.target.value)} aria-label="Category">
        <option value="">All categories</option>
        {lookups?.categories?.map((x) => (
          <option key={x.id} value={x.id}>
            {'— '.repeat(Math.max(0, (x.level ?? 1) - 1))}
            {x.name}
          </option>
        ))}
      </Select>
      {showJurisdiction && (
        <Select value={value.jurisdictionId} onChange={(e) => set('jurisdictionId', e.target.value)} aria-label="Jurisdiction">
          <option value="">All jurisdictions</option>
          {lookups?.jurisdictions
            ?.filter((x) => x.unitType !== 'STATE')
            .map((x) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
        </Select>
      )}
      <Select value={value.slaStatus} onChange={(e) => set('slaStatus', e.target.value)} aria-label="SLA status">
        <option value="">All SLA states</option>
        <option value="WARNING">Near breach (SLA warning)</option>
        <option value="BREACHED">SLA breached</option>
      </Select>
      <label className="text-xs font-medium text-text-muted">
        From date
        <input
          type="date"
          className="mt-1 w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2 text-sm text-text"
          value={value.dateFrom}
          onChange={(e) => set('dateFrom', e.target.value)}
        />
      </label>
      <label className="text-xs font-medium text-text-muted">
        To date
        <input
          type="date"
          className="mt-1 w-full rounded-[var(--radius)] border border-border bg-surface px-3 py-2 text-sm text-text"
          value={value.dateTo}
          onChange={(e) => set('dateTo', e.target.value)}
        />
      </label>
      <Button variant="ghost" onClick={() => onChange(emptyCaseFilters)}>
        Clear filters
      </Button>
      </div>
    </div>
    </div>
  );
}
