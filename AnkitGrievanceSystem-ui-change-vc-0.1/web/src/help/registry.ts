export const helpRegistry: Record<
  string,
  {
    title: string;
    body: string;
  }
> = {
  'public.submit': {
    title: 'Submitting a grievance',
    body: 'Choose the district where action is required and the most specific service category. The routing engine uses category, district, priority, designation, and workload to select the responsible officer.',
  },
  'case.sla': { title: 'Expected resolution time', body: 'The deadline is calculated from the selected priority or a matching routing-rule override. Transfers do not reset the public deadline.' },
  'case.transfer': {
    title: 'Transfer',
    body: 'Use transfer when the grievance belongs to another service category or geographic jurisdiction. The original and new responsibility, assignee, reason, and public update are permanently recorded.',
  },
  'case.escalation': { title: 'Escalation', body: 'Automatically move overdue grievances to a higher authority for faster resolution.' },
  'admin.designations': {
    title: 'Designation levels',
    body: 'Rank level defines reporting seniority. The Reports to designation selects the normal manager level. User manager choices show eligible active officers at that designation in the selected jurisdiction hierarchy; other higher authorities appear only when no configured reporting officer is available.',
  },
  'admin.routing': { title: 'Category routing', body: 'Automatically send grievances to the right officer based on category, district, and priority.' },
  'admin.permissions': { title: 'Permissions', body: 'Roles are labels; permissions control actions. The backend also checks jurisdiction and grievance-level access for every protected operation.' },
  'documents.scan': {
    title: 'Document security',
    body: 'Files are quarantined, validated, hashed, scanned, and only then made available. Production uploads fail closed when malware scanning is unavailable.',
  },
  'reports.filters': {
    title: 'Report filters',
    body: 'Filters apply to on-screen results and exported CSV, Excel, and PDF reports. Results are always restricted by the logged-in user\u2019s jurisdiction and permissions.',
  },
  'case.acknowledge': {
    title: 'Acknowledge citizen update',
    body: 'Acknowledging confirms that you (the officer) have checked the citizen\u2019s latest update on this grievance. Marking it as acknowledged notifies the citizen that the officer has reviewed and acknowledged their update, and clears this notice from your view.',
  },
};
