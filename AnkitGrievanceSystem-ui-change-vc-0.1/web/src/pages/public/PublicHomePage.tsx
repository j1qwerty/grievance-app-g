import {
  Activity,
  ArrowRight,
  Building2,
  CheckCircle2,
  Clock,
  Clock3,
  Download,
  FilePlus2,
  FileText,
  Images,
  Landmark,
  LifeBuoy,
  Megaphone,
  Phone,
  Search,
  ShieldCheck,
  UserRound,
} from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Button, Card, Input } from '../../components/ui';

type Tone = 'blue' | 'green' | 'amber';

function FeatureStat({ icon: Icon, label, value, hint, tone }: { icon: typeof Activity; label: string; value: string; hint: string; tone: Tone }) {
  const tones: Record<Tone, string> = {
    blue: 'bg-secondary text-secondary-foreground',
    green: 'bg-success-soft text-success',
    amber: 'bg-warning-soft text-warning',
  };
  return (
    <Card>
      <div className="flex items-center gap-4">
        <div className={`grid h-12 w-12 place-items-center rounded-2xl ${tones[tone]}`}>
          <Icon size={22} />
        </div>
        <div>
          <p className="text-xs font-semibold uppercase tracking-wide text-text-muted">{label}</p>
          <p className="text-2xl font-extrabold text-text">{value}</p>
        </div>
      </div>
      <p className="mt-4 text-sm leading-6 text-text-muted">{hint}</p>
    </Card>
  );
}


const PUBLIC_IMAGES = {
  ambedkar: 'https://www.upscst.com/images/PHOTO_B.png',
  gandhi: 'https://www.upscst.com/images/PHOTO_G.png',
  chiefMinister: 'https://www.upscst.com/images/cm.JPG',
  portraitFallback: 'https://placehold.co/420x520/e2e8f0/334155?text=Portrait',
  heroFallback: 'https://placehold.co/1600x700/0f766e/ffffff?text=Citizen+Grievance+Portal',
};

const latestNotices = [
  { title: 'Guidelines for submitting a complete public grievance', date: '22 Jul 2026', type: 'PDF' },
  { title: 'District nodal officer and citizen helpdesk directory', date: '18 Jul 2026', type: 'PDF' },
  { title: 'Scheduled portal maintenance and service advisory', date: '15 Jul 2026', type: 'Notice' },
] as const;

const importantLinks = [
  { to: '/public/submit-grievance', label: 'Submit Grievance', icon: FilePlus2 },
  { to: '/public/track', label: 'Track Grievance', icon: Search },
  { to: '/public/dashboard', label: 'My Grievances', icon: UserRound },
  { to: '/public/faq', label: 'Frequently Asked Questions', icon: FileText },
  { to: '/public/help', label: 'Citizen Help Guide', icon: LifeBuoy },
  { to: '/department/login', label: 'Officer Login', icon: Download },
] as const;

const galleryItems = [
  { src: 'https://placehold.co/720x460/e2e8f0/334155?text=District+Review+Meeting', alt: 'District grievance review meeting placeholder' },
  { src: 'https://placehold.co/720x460/dbeafe/1e3a8a?text=Citizen+Helpdesk', alt: 'Citizen helpdesk placeholder' },
  { src: 'https://placehold.co/720x460/fef3c7/78350f?text=Department+Coordination', alt: 'Department coordination placeholder' },
  { src: 'https://placehold.co/720x460/dcfce7/14532d?text=Public+Awareness+Programme', alt: 'Public awareness programme placeholder' },
] as const;

function PortraitCard({ src, alt, title, subtitle }: { src: string; alt: string; title: string; subtitle: string }) {
  return (
    <aside className="hidden self-center overflow-hidden rounded-[var(--radius)] border border-border bg-surface shadow-sm xl:block">
      <div className="aspect-[4/5] overflow-hidden bg-surface-muted p-1.5">
        <img
          src={src}
          alt={alt}
          className="h-full w-full object-cover"
          onError={(event) => {
            event.currentTarget.src = PUBLIC_IMAGES.portraitFallback;
          }}
        />
      </div>
      <div className="border-t border-border px-3 py-2 text-center">
        <p className="text-sm font-bold text-text">{title}</p>
        <p className="mt-0.5 text-[11px] leading-4 text-text-muted">{subtitle}</p>
      </div>
    </aside>
  );
}

export function PublicHomePage() {
  const [reference, setReference] = useState('UPGR-2026-000001');
  const [mobile, setMobile] = useState('9876543210');
  const navigate = useNavigate();

  const steps = [
    ['Verify mobile', 'Use OTP-based citizen login to protect grievance access.', Phone],
    ['Submit grievance', 'Select district, department, category, priority, and attach evidence.', FilePlus2],
    ['Department action', 'The grievance is assigned, processed, transferred, or escalated as required.', Building2],
    ['Track resolution', 'View public timeline updates, resolution messages, and approved documents.', Search],
  ] as const;
  const canSee = [
    'Current status and responsible jurisdiction',
    'Expected resolution time and SLA progress',
    'Transfer and escalation updates in clear language',
    'Resolution, closure, and eligible reopen action',
  ];
  return (
    <>
      <section>
        

        <section className="mt-6 grid gap-4 xl:grid-cols-[170px_minmax(0,1fr)_170px]">
          <PortraitCard
            src={PUBLIC_IMAGES.ambedkar}
            alt="Dr. B. R. Ambedkar"
            title="Dr. B. R. Ambedkar"
            subtitle="Architect of the Constitution of India"
          />

          <section className="mt-6 overflow-hidden rounded-[calc(var(--radius)*1.4)] hero-showcase shadow-md">
            <div className="grid gap-8 p-7 sm:p-10 lg:grid-cols-[1.15fr_.85fr] lg:p-14">
              <div>
                <span className="inline-flex items-center gap-2 rounded-full bg-secondary px-3 py-1 text-xs font-semibold text-secondary-foreground">
                  <ShieldCheck size={14} />
                  Government grievance workflow
                </span>
                <h1 className="mt-5 max-w-3xl text-4xl font-bold leading-tight text-text sm:text-5xl">
                  Submit a grievance and follow every public update from registration
                  to closure.
                </h1>
                {/* <p className="mt-5 max-w-2xl text-base leading-7 text-text-muted">
                  Responsibility is determined by district, service category,
                  priority, officer designation, and routing rules - not by a fixed
                  department list.
                </p> */}
                <div className="mt-7 flex flex-wrap gap-3">
                  <Link to="/public/submit-grievance">
                    <Button>
                      Submit grievance <ArrowRight size={40} />
                    </Button>
                  </Link>
                </div>
              </div>
              <Card className="bg-surface-muted">
                <div className="flex items-center gap-3">
                  <div className="grid h-12 w-12 place-items-center rounded-2xl bg-secondary text-primary">
                    <Search size={22} />
                  </div>
                  <div>
                    <h2 className="text-xl font-bold text-text">
                      Track an existing grievance
                    </h2>
                    {/* <p className="text-sm text-text-muted">
                      Demo data is prefilled for a quick walkthrough.
                    </p> */}
                  </div>
                </div>
                <div className="mt-6 space-y-4">
                  <Input
                    label="Grievance Reference Number"
                    value={reference}
                    onChange={(event) => setReference(event.target.value)}
                  />
                  <Input
                    label="Registered Mobile Number"
                    value={mobile}
                    onChange={(event) => setMobile(event.target.value)}
                  />
                  <Button
                    className="w-full"
                    onClick={() =>
                      navigate(
                        `/public/track?reference=${encodeURIComponent(reference)}&mobile=${encodeURIComponent(mobile)}`,
                      )
                    }
                  >
                    Track Status
                  </Button>
                </div>
                <div className="mt-5 rounded-[var(--radius)] bg-info-soft p-4 my-4 text-xs leading-5 text-info">
                   Enter the Grievance Number
                  and Your Registered mobile number to track the case.
                </div>
              </Card>
            </div>
          </section>

          <PortraitCard src={PUBLIC_IMAGES.gandhi} alt="Mahatma Gandhi" title="Mahatma Gandhi" subtitle="Truth, service, and public welfare" />
        </section>

       
      </section>

      <section className="mt-7 grid gap-5 lg:grid-cols-[260px_minmax(0,1fr)_360px]">
        <Card className="overflow-hidden p-0">
          <div className="aspect-[5/4] overflow-hidden bg-surface-muted">
            <img
              src={PUBLIC_IMAGES.chiefMinister}
              alt="Chief Minister of Uttar Pradesh"
              className="h-full w-full object-cover object-top"
              onError={(event) => {
                event.currentTarget.src = PUBLIC_IMAGES.portraitFallback;
              }}
            />
          </div>
          <div className="bg-orange-600 px-4 py-3 text-center text-white">
            <p className="font-bold">माननीय मुख्यमंत्री</p>
            <p className="mt-0.5 text-xs text-orange-50">उत्तर प्रदेश</p>
          </div>
        </Card>

        <Card>
          <div className="flex items-start gap-4">
            <div className="grid h-12 w-12 shrink-0 place-items-center rounded-2xl bg-secondary text-primary">
              <Landmark size={23} />
            </div>
            <div>
              <p className="text-xs font-bold uppercase tracking-[.18em] text-primary">Citizen Service Portal</p>
  <h2 className="mt-2 text-2xl font-bold text-text">
    उत्तर प्रदेश अनुसूचित जाति और अनुसूचित जनजाति आयोग लखनऊ में आपका स्वागत है
  </h2>
            </div>
          </div>
         <p className="mt-5 text-sm leading-7 text-text-muted">
  भारत का संविधान" के अनुच्छेद 200 के अधीन उत्तर प्रदेश में अधिनियम संख्या: 16/1995 के अन्तर्गत उत्तर प्रदेश अनुसूचित जाति और अनुसूचित जनजाति आयोग का गठन किया गया था। इस आयोग की स्थापना दिनांक: 08 अगस्त 1994 से मानी गयी तथा यह आयोग जून 1995 से कार्यरत है।
</p>
<p className="mt-3 text-sm leading-7 text-text-muted">
  संविधान के अधीन या तत्समय प्रवृत्त किसी अन्य विधि के अधीन या राज्य सरकार के किसी आदेश के अधीन अनुसूचित जातियों और अनुसूचित जनजातियों के लिए उपबंधित रक्षोपायों से संबंधित सभी मामलों का अन्वेषण और अनुश्रवण करना और ऐसे रक्षोपायों की कार्य प्रणाली का मूल्यांकन करना।
</p>
<p className="mt-5 text-sm leading-7 text-text-muted">
  यह पोर्टल नागरिकों को शिकायत दर्ज करने, संबंधित विभाग तक शिकायत पहुंचाने, समय-सीमा की जानकारी देखने, स्थानांतरण और उच्च अधिकारी को प्रेषित किए जाने की स्थिति समझने तथा अंतिम समाधान का विवरण प्राप्त करने की सुविधा देता है। 
  
  </p> 
  <p className='mt-5 text-sm leading-7 text-text-muted'>The portal is designed around permission-based access, district and departmental jurisdiction, officer hierarchy, case history, SLA monitoring, and public-safe timeline updates.
</p>
          <div className="mt-6 flex flex-wrap gap-3">
            <Link to="/public/submit-grievance">
              <Button>Register a grievance</Button>
            </Link>
            <Link to="/public/help">
              <Button variant="secondary">Read citizen guide</Button>
            </Link>
          </div>
        </Card>

        <Card className="overflow-hidden p-0">
          <div className="flex items-center justify-between bg-orange-600 px-4 py-3 text-white">
            <div className="flex items-center gap-2">
              <Megaphone size={18} />
              <h2 className="font-bold">Latest Notices</h2>
            </div>
            <span className="text-xs text-orange-100">Updates</span>
          </div>
          <div className="divide-y divide-border">
            {latestNotices.map((notice) => (
              <article key={notice.title} className="px-4 py-4">
                <p className="text-sm font-semibold leading-5 text-text">{notice.title}</p>
                <div className="mt-2 flex items-center justify-between text-xs text-text-muted">
                  <span>{notice.date}</span>
                  <span className="rounded bg-surface-muted px-2 py-1 font-semibold">{notice.type}</span>
                </div>
              </article>
            ))}
          </div>
          <Link to="/public/help" className="block border-t border-border px-4 py-3 text-center text-sm font-semibold text-primary hover:bg-surface-muted">
            View all notices
          </Link>
        </Card>
      </section>

      <section className="relative mt-12 overflow-hidden rounded-[calc(var(--radius)*1.5)] border border-border bg-surface-muted px-5 py-12 text-text shadow-sm sm:px-8">
        <div className="text-center">
          <p className="text-xs font-bold uppercase tracking-[.22em] text-primary">Important links</p>
          <h2 className="mt-2 text-3xl font-bold text-text">Quick access to citizen services</h2>
        </div>
        <div className="mx-auto mt-9 grid max-w-6xl gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6">
          {importantLinks.map(({ to, label, icon: Icon }) => (
            <Link
              key={to}
              to={to}
              className="group flex min-h-32 flex-col items-center justify-center rounded-xl border border-border bg-surface p-4 text-center text-text shadow-sm transition hover:-translate-y-1 hover:bg-surface-muted"
            >
              <div className="grid h-12 w-12 place-items-center rounded-xl bg-secondary text-secondary-foreground shadow-sm transition group-hover:bg-primary group-hover:text-primary-foreground">
                <Icon size={23} />
              </div>
              <p className="mt-4 text-sm font-bold leading-5">{label}</p>
            </Link>
          ))}
        </div>
      </section>

      <section className="mt-12">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 text-primary">
              <Images size={20} />
              <p className="text-xs font-bold uppercase tracking-[.2em]">Photo gallery</p>
            </div>
            <h2 className="mt-2 text-3xl font-bold text-text">Public service and review activities</h2>
          </div>
          <p className="max-w-xl text-sm leading-6 text-text-muted">Placeholder images are included so that departmental photographs can be added without changing the layout.</p>
        </div>
        <div className="mt-7 grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {galleryItems.map((image) => (
            <figure key={image.alt} className="group overflow-hidden rounded-[var(--radius)] border border-border bg-surface shadow-sm">
              <div className="aspect-[4/3] overflow-hidden bg-surface-muted">
                <img src={image.src} alt={image.alt} className="h-full w-full object-cover transition duration-300 group-hover:scale-105" />
              </div>
            </figure>
          ))}
        </div>
      </section>


      <section className="mt-8">
        <div className="grid gap-4 md:grid-cols-3">
          <FeatureStat icon={FileText} label="Easy Submission" value="2 min" hint="Guided district, department, category, and document form" tone="blue" />
          <FeatureStat icon={Activity} label="Transparent Tracking" value="Live" hint="Public-safe timeline and status updates" tone="green" />
          <FeatureStat icon={Clock} label="Time-bound Resolution" value="SLA" hint="Near-breach warnings and escalation support" tone="amber" />
        </div>
      </section>

      <section className="mt-12 border-y border-border bg-surface-muted">
        <div className="mx-auto max-w-7xl px-6 py-16">
          <div className="max-w-2xl">
            <p className="text-xs font-bold uppercase tracking-[.2em] text-primary">How it works</p>
            <h2 className="mt-3 text-3xl font-bold text-text">One clear process from submission to closure</h2>
          </div>
          <div className="mt-10 grid gap-6 md:grid-cols-2 lg:grid-cols-4">
            {steps.map(([title, description], index) => (
              <div key={title} className="relative rounded-2xl border border-border bg-surface p-5">
                <div className="grid h-10 w-10 place-items-center rounded-xl bg-primary font-bold text-primary-foreground">{index + 1}</div>
                <h3 className="mt-5 font-bold text-text">{title}</h3>
                <p className="mt-2 text-sm leading-6 text-text-muted">{description}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      <section className="mt-12">
        <div className="grid gap-6 lg:grid-cols-3">
          <Card>
            <div className="flex items-start gap-4">
              <div className="rounded-2xl bg-secondary p-3 text-primary">
                <FileText size={22} />
              </div>
              <div>
                <h3 className="text-lg font-bold text-text">Before submitting</h3>
                <ul className="mt-3 space-y-2 text-sm leading-6 text-text-muted">
                  <li>Keep the exact location or landmark ready.</li>
                  <li>Select the most relevant department and category.</li>
                  <li>Attach clear evidence such as photographs or PDFs where available.</li>
                  <li>Do not include passwords, banking PINs, or unrelated sensitive information.</li>
                </ul>
              </div>
            </div>
          </Card>
          <Card>
            <div className="flex items-start gap-4">
              <div className="rounded-2xl bg-success-soft p-3 text-success">
                <LifeBuoy size={22} />
              </div>
              <div>
                <h3 className="text-lg font-bold text-text">Need help?</h3>
                <p className="mt-3 text-sm leading-6 text-text-muted">
                  Citizens who cannot submit online may use the departmental helpdesk. The helpdesk creates the grievance against the citizen's mobile number, so it remains trackable.
                </p>
                <div className="mt-4 flex gap-3">
                  <Link to="/public/help">
                    <Button variant="secondary">View Help Guide</Button>
                  </Link>
                  <Link to="/public/faq">
                    <Button variant="ghost">Read FAQ</Button>
                  </Link>
                </div>
              </div>
            </div>
          </Card>
          <Card>
            <h3 className="text-lg font-bold text-text">What you can see</h3>
            <ul className="mt-4 space-y-3">
              {canSee.map((x) => (
                <li key={x} className="flex gap-3 text-sm leading-6 text-text-muted">
                  <CheckCircle2 className="mt-1 shrink-0 text-success" size={17} />
                  {x}
                </li>
              ))}
            </ul>
            <div className="mt-5 rounded-[var(--radius)] bg-info-soft p-4 text-sm text-info">
              <Clock3 className="mb-2" size={18} />
              Internal remarks, officer discussions, and confidential documents are never exposed on the citizen portal.
            </div>
          </Card>
        </div>
      </section>
    </>
  );
}