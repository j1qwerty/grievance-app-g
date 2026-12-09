import {
  AlertTriangle,
  Bell,
  BookOpenCheck,
  Boxes,
  CalendarDays,
  ChevronLeft,
  ChevronRight,
  ClipboardList,
  FileBarChart,
  FolderSync,
  LayoutDashboard,
  LogOut,
  Menu,
  Network,
  Route,
  Settings,
  ShieldCheck,
  Siren,
  Tags,
  Users,
  UserRoundCog,
  X,
  ClockAlert,
  Gavel,
  MessagesSquare,
  FileArchive,
  Scale,
} from 'lucide-react';
import { useMemo, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthProvider';
import { Button } from '../components/ui';
import { NotificationBell } from '../components/NotificationBell';
import { ThemeToggle } from '../components/ThemeToggle';
import { LanguageToggle } from '../components/LanguageToggle';
import { useLanguage } from '../i18n/LanguageProvider';
import { useOptionalModuleFlags, type OptionalModuleName } from '../auth/RouteGuards';
type NavItem = {
  to: string;
  label: string;
  icon: any;
  permission?: string;
  permissionsAny?: string[];
  adminOnly?: boolean;
  optionalModule?: OptionalModuleName;
  /** Global master data; the API serves it only to a protected system administrator. */
  protectedOnly?: boolean;
};
const operations: NavItem[] = [
  { to: '/department/dashboard', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/department/cases', label: 'All accessible cases', icon: ClipboardList },
  { to: '/department/cases/assigned', label: 'Assigned to me', icon: UserRoundCog },
  { to: '/department/cases/jurisdiction', label: 'Jurisdiction cases', icon: Network, permission: 'DASHBOARD_VIEW_JURISDICTION' },
  { to: '/department/cases/escalated', label: 'Escalated cases', icon: Siren },
  { to: '/department/cases/sla-warning', label: 'SLA warning', icon: AlertTriangle },
  { to: '/department/cases/sla-breached', label: 'SLA breached', icon: ClockAlert },
  { to: '/department/helpdesk/new-grievance', label: 'Helpdesk submission', icon: MessagesSquare, permission: 'CASE_CREATE_HELPDESK' },
  { to: '/department/case-management', label: 'Case management', icon: Gavel, permissionsAny: ['CASEMGMT_VIEW_ASSIGNED', 'CASEMGMT_VIEW_JURISDICTION', 'CASEMGMT_VIEW_STATE'] },
  { to: '/department/hearings', label: 'Cause list', icon: CalendarDays, permissionsAny: ['HEARING_VIEW', 'CASEMGMT_VIEW_ASSIGNED', 'CASEMGMT_VIEW_JURISDICTION', 'CASEMGMT_VIEW_STATE'] },
  { to: '/department/notices', label: 'Notices & summons', icon: FileArchive, permissionsAny: ['NOTICE_VIEW_ASSIGNED', 'NOTICE_VIEW_JURISDICTION', 'NOTICE_VIEW_STATE'] },
  { to: '/department/file-movements', label: 'File movements', icon: FolderSync, permission: 'FILE_MOVEMENT_VIEW' },
  { to: '/department/documents', label: 'Document repository', icon: FileArchive, permissionsAny: ['DOC_REPO_VIEW_ASSIGNED', 'DOC_REPO_VIEW_JURISDICTION', 'DOC_REPO_VIEW_STATE', 'LEGAL_DOCUMENT_VIEW'] },
  { to: '/department/legal-management', label: 'Legal management', icon: Scale, permissionsAny: ['LEGAL_VIEW_ASSIGNED', 'LEGAL_VIEW_JURISDICTION', 'LEGAL_VIEW_STATE'], optionalModule: 'legalManagement' },
  { to: '/department/compliance', label: 'Compliance & contempt', icon: Siren, permissionsAny: ['COMPLIANCE_VIEW_ASSIGNED', 'COMPLIANCE_VIEW_JURISDICTION', 'COMPLIANCE_VIEW_STATE'], optionalModule: 'complianceManagement' },
  { to: '/department/reports', label: 'Reports', icon: FileBarChart, permission: 'REPORT_VIEW' },
  { to: '/department/reports/mis', label: 'MIS analytics', icon: FileBarChart, permission: 'REPORT_VIEW' },
  { to: '/department/notifications', label: 'Notifications', icon: Bell },
  { to: '/department/profile', label: 'My profile', icon: UserRoundCog },
];
function canSeeNavItem(item: NavItem, permissions?: string[], moduleFlags?: Partial<Record<OptionalModuleName, boolean>>, isProtected = false) {
  return (!item.optionalModule || moduleFlags?.[item.optionalModule] === true) &&
    (!item.permission || Boolean(permissions?.includes(item.permission))) &&
    (!item.permissionsAny || item.permissionsAny.some((permission) => permissions?.includes(permission))) &&
    (!item.protectedOnly || isProtected);
}

const admin: NavItem[] = [
  { to: '/admin/dashboard', label: 'Admin dashboard', icon: LayoutDashboard, permission: 'DASHBOARD_VIEW_STATE' },
  { to: '/admin/institutes', label: 'Organisation', icon: Settings, permission: 'SETTINGS_MANAGE', protectedOnly: true },
  { to: '/admin/users', label: 'Users and hierarchy', icon: Users, permission: 'USER_VIEW' },
  { to: '/admin/roles', label: 'Roles and permissions', icon: ShieldCheck, permission: 'ROLE_VIEW' },
  { to: '/admin/jurisdictions', label: 'Jurisdictions', icon: Network, permission: 'JURISDICTION_MANAGE' },
  { to: '/admin/designations', label: 'Designations', icon: Boxes, permission: 'DESIGNATION_MANAGE' },
  { to: '/admin/categories', label: 'Service categories', icon: Tags, permission: 'CATEGORY_MANAGE' },
  { to: '/admin/priorities', label: 'Priority and SLA', icon: ClockAlert, permission: 'PRIORITY_MANAGE' },
  { to: '/admin/routing-rules', label: 'Routing rules', icon: Route, permission: 'ROUTING_RULE_MANAGE' },
  { to: '/admin/escalation-rules', label: 'Escalation rules', icon: Siren, permission: 'ESCALATION_RULE_MANAGE' },
  { to: '/admin/notification-templates', label: 'Notification templates', icon: Bell, permission: 'NOTIFICATION_TEMPLATE_MANAGE' },
  { to: '/admin/notice-templates', label: 'Notice templates', icon: FileArchive, permission: 'NOTICE_TEMPLATE_MANAGE' },
  { to: '/admin/legal-advisers', label: 'Advocates & legal advisers', icon: Scale, permissionsAny: ['LEGAL_MASTER_VIEW', 'LEGAL_MASTER_MANAGE'], optionalModule: 'legalManagement' },
  { to: '/admin/compliance-rules', label: 'Compliance rules', icon: Siren, permission: 'COMPLIANCE_RULE_MANAGE', optionalModule: 'complianceManagement' },
  { to: '/admin/audit-logs', label: 'Audit logs', icon: BookOpenCheck, permission: 'AUDIT_LOG_VIEW' },
  { to: '/admin/reports', label: 'State reports', icon: FileBarChart, permission: 'REPORT_VIEW' },
  { to: '/admin/reports/mis', label: 'MIS analytics', icon: FileBarChart, permission: 'REPORT_VIEW' },
  { to: '/admin/settings', label: 'System settings', icon: Settings, permission: 'SETTINGS_MANAGE', protectedOnly: true },
];
export function InternalLayout() {
  const { session, logout } = useAuth();
  const optionalModules = useOptionalModuleFlags();
  const { translate } = useLanguage();
  const navigate = useNavigate();
  const location = useLocation();
  const [open, setOpen] = useState(false);
  const [collapsed, setCollapsed] = useState(false);
  const isAdmin = location.pathname.startsWith('/admin');
  const menu = isAdmin ? admin : operations;
  const permittedAdminItems = useMemo(() => admin.filter((item) => canSeeNavItem(item, session?.permissions, optionalModules.data, session?.isProtected === true)), [session, optionalModules.data]);
  const items = useMemo(() => menu.filter((item) => canSeeNavItem(item, session?.permissions, optionalModules.data, session?.isProtected === true)), [menu, session, optionalModules.data]);
  const adminLandingPath = permittedAdminItems[0]?.to;
  const currentTitle = useMemo(() => {
    const match = [...menu].filter((x) => location.pathname === x.to || location.pathname.startsWith(`${x.to}/`)).sort((a, b) => b.to.length - a.to.length)[0];
    return translate(match?.label ?? (isAdmin ? 'Administration' : 'Grievance Operations'));
  }, [menu, location.pathname, isAdmin, translate]);
  const nav = (
    <>
      <div className="flex h-16 items-center justify-between border-b border-border px-4">
        <Link to={isAdmin ? (adminLandingPath ?? '/department/dashboard') : '/department/dashboard'} className="flex min-w-0 items-center gap-3">
          <span className="shrink-0 rounded-[var(--radius)] bg-primary p-2 text-primary-foreground">
            <ShieldCheck size={21} />
          </span>
          {!collapsed && (
            <span className="min-w-0">
              <strong className="block truncate text-sm text-text">Grievance Platform</strong>
              <span className="block truncate text-xs text-text-muted">{isAdmin ? 'Administration' : 'Operations'}</span>
            </span>
          )}
        </Link>
        <button className="hidden rounded-full p-2 text-text-muted hover:bg-surface-muted lg:block" onClick={() => setCollapsed((v) => !v)} title={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}>
          {collapsed ? <ChevronRight size={19} /> : <ChevronLeft size={19} />}
        </button>
        <button className="rounded-full p-2 text-text-muted hover:bg-surface-muted lg:hidden" onClick={() => setOpen(false)}>
          <X size={18} />
        </button>
      </div>
      <nav className="scrollbar-thin flex-1 space-y-1 overflow-y-auto p-3">
        {items.map(({ to, label, icon: Icon }) => (
          <NavLink
            key={to}
            to={to}
            end
            className={({ isActive }) =>
              `flex items-center gap-3 rounded-[var(--radius)] px-3 py-2.5 text-sm font-medium ${isActive ? 'bg-secondary text-secondary-foreground' : 'text-text-muted hover:bg-surface-muted hover:text-text'}`
            }
            title={collapsed ? label : undefined}
          >
            <Icon size={18} className="shrink-0" />
            {!collapsed && <span>{label}</span>}
          </NavLink>
        ))}
      </nav>
      <div className="border-t border-border p-3">
        <button
          onClick={async () => {
            await logout();
            navigate('/department/login');
          }}
          className="flex w-full items-center gap-3 rounded-[var(--radius)] px-3 py-2.5 text-sm text-text-muted hover:bg-danger-soft hover:text-danger"
        >
          <LogOut size={18} />
          {!collapsed && 'Logout'}
        </button>
      </div>
    </>
  );
  return (
    <div className="min-h-screen">
      <aside
        className={`fixed inset-y-0 left-0 z-50 flex flex-col border-r border-border bg-surface transition-all lg:translate-x-0 ${open ? 'translate-x-0' : '-translate-x-full'} ${collapsed ? 'w-20' : 'w-72'}`}
      >
        {nav}
      </aside>
      {open && <button aria-label="Close navigation" className="fixed inset-0 z-40 bg-text/20 lg:hidden" onClick={() => setOpen(false)} />}
      <div className={`transition-all ${collapsed ? 'lg:pl-20' : 'lg:pl-72'}`}>
        <header className="sticky top-0 z-30 flex h-16 items-center justify-between border-b border-border bg-surface/95 px-4 backdrop-blur sm:px-6">
          <div className="flex items-center gap-2">
            <button className="rounded-full p-2 text-text-muted hover:bg-surface-muted lg:hidden" onClick={() => setOpen(true)}>
              <Menu size={20} />
            </button>
            {collapsed && (
              <button
                type="button"
                aria-label="Expand sidebar"
                title="Expand sidebar"
                onClick={() => setCollapsed(false)}
                className="hidden rounded-full p-2 text-text-muted hover:bg-surface-muted lg:block"
              >
                <ChevronRight size={20} />
              </button>
            )}
            <span className="text-sm font-semibold text-text">{currentTitle}</span>
          </div>
          <div className="flex items-center gap-2">
            <LanguageToggle compact />
            <ThemeToggle />
            <NotificationBell to="/department/notifications" />
            <div className="hidden text-right sm:block">
              <strong className="block text-sm text-text">{session?.user.fullName}</strong>
              <span className="text-xs text-text-muted">{session?.user.designationName ?? session?.roles[0]}</span>
            </div>
            {!isAdmin && adminLandingPath && (
              <Button variant="secondary" onClick={() => navigate(adminLandingPath)}>
                Admin
              </Button>
            )}
            {isAdmin && (
              <Button variant="secondary" onClick={() => navigate('/department/dashboard')}>
                Operations
              </Button>
            )}
          </div>
        </header>
        <main className="min-h-[calc(100vh-4rem)] p-4 sm:p-6 lg:p-8">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
