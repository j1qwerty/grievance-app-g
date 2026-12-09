import { Card, PageHeader } from '../../components/ui';
const faqs = [
  [
    'How is responsibility selected?',
    'The system combines district, service category, priority, routing rules, designation, role, and available officers. It does not rely on a fixed department list.',
  ],
  ['Does transfer reset the deadline?', 'No. The citizen-facing deadline remains based on original submission. Internal records track each jurisdiction’s time separately.'],
  ['What happens after SLA breach?', 'The system marks the breach and applies the matching escalation rule. Public tracking shows a simple higher-authority update.'],
  ['What files can I upload?', 'PDF, JPG, JPEG, PNG, DOC, and DOCX files are supported. Files are quarantined and scanned before they become available.'],
  ['What can citizens not see?', 'Confidential remarks, internal discussions, officer IDs, routing logic, and internal documents remain restricted.'],
];
export function PublicHelpPage() {
  return (
    <>
      <PageHeader title="Help and frequently asked questions" description="Plain-language guidance for submitting and tracking grievances." />
      <div className="grid gap-4">
        {faqs.map(([q, a]) => (
          <Card key={q}>
            <h2 className="font-bold text-text">{q}</h2>
            <p className="mt-2 text-sm leading-6 text-text-muted">{a}</p>
          </Card>
        ))}
      </div>
    </>
  );
}
