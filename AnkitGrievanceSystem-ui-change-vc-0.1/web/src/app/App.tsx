import type { ReactNode } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { Providers } from './providers';
import { OptionalModuleRoute, ProtectedRoute } from '../auth/RouteGuards';
import { PublicLayout } from '../layouts/PublicLayout';
import { InternalLayout } from '../layouts/InternalLayout';
import { PublicHomePage } from '../pages/public/PublicHomePage';
import { LandingPage } from '../pages/LandingPage';
import { PublicLoginPage } from '../pages/public/PublicLoginPage';
import { PublicDashboardPage } from '../pages/public/PublicDashboardPage';
import { SubmitGrievancePage } from '../pages/public/SubmitGrievancePage';
import { MyGrievancesPage } from '../pages/public/MyGrievancesPage';
import { TrackGrievancePage } from '../pages/public/TrackGrievancePage';
import { PublicCaseDetailPage } from '../pages/public/PublicCaseDetailPage';
import { PublicProfilePage } from '../pages/public/PublicProfilePage';
import { PublicHelpPage } from '../pages/public/PublicHelpPage';
import { InternalLoginPage } from '../pages/internal/InternalLoginPage';
import { InternalDashboardPage } from '../pages/internal/InternalDashboardPage';
import { CaseListPage } from '../pages/internal/CaseListPage';
import { CaseDetailPage } from '../pages/internal/CaseDetailPage';
import { CaseManagementPage } from '../pages/internal/CaseManagementPage';
import { CaseManagementDetailPage } from '../pages/internal/CaseManagementDetailPage';
import { CauseListPage } from '../pages/internal/CauseListPage';
import { FileMovementsPage } from '../pages/internal/FileMovementsPage';
import { NoticeManagementPage } from '../pages/internal/NoticeManagementPage';
import { DocumentRepositoryPage } from '../pages/internal/DocumentRepositoryPage';
import { NoticeTemplatesPage } from '../pages/admin/NoticeTemplatesPage';
import { LegalManagementPage } from '../pages/internal/LegalManagementPage';
import { LegalManagementCasePage } from '../pages/internal/LegalManagementCasePage';
import { LegalAdvisersPage } from '../pages/admin/LegalAdvisersPage';
import { ComplianceManagementPage } from '../pages/internal/ComplianceManagementPage';
import { ComplianceObligationPage } from '../pages/internal/ComplianceObligationPage';
import { ComplianceRulesPage } from '../pages/admin/ComplianceRulesPage';
import { HelpdeskSubmissionPage } from '../pages/internal/HelpdeskSubmissionPage';
import { ReportsPage } from '../pages/internal/ReportsPage';
import { MISReportPage } from '../pages/internal/MISReportPage';
import { NotificationsPage } from '../pages/internal/NotificationsPage';
import { ProfilePage } from '../pages/internal/ProfilePage';
import { AdminResourcePage } from '../pages/admin/AdminResourcePage';
import { UsersPage } from '../pages/admin/UsersPage';
import { RolesPage } from '../pages/admin/RolesPage';
import { AuditLogsPage } from '../pages/admin/AuditLogsPage';
import { SettingsPage } from '../pages/admin/SettingsPage';
import { ForbiddenPage } from '../pages/common/ForbiddenPage';
import { NotFoundPage } from '../pages/common/NotFoundPage';
const protectInternal = (element: ReactNode, permission?: string) => (
  <ProtectedRoute actorType="internal" permission={permission}>
    {element}
  </ProtectedRoute>
);
const protectInternalProtected = (element: ReactNode, permission?: string) => (
  <ProtectedRoute actorType="internal" permission={permission} protectedOnly>
    {element}
  </ProtectedRoute>
);
const protectInternalAny = (element: ReactNode, permissionsAny: string[]) => (
  <ProtectedRoute actorType="internal" permissionsAny={permissionsAny}>
    {element}
  </ProtectedRoute>
);
const protectPublic = (element: ReactNode) => <ProtectedRoute actorType="public">{element}</ProtectedRoute>;
export function App() {
  return (
    <Providers>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<Navigate to="/public" replace />} />
          <Route path="/landing" element={<LandingPage />} />
          <Route path="/public" element={<PublicLayout />}>
            <Route index element={<PublicHomePage />} />
            <Route path="login" element={<PublicLoginPage />} />
            <Route path="verify-otp" element={<Navigate to="/public/login" replace />} />
            <Route path="dashboard" element={protectPublic(<PublicDashboardPage />)} />
            <Route path="submit-grievance" element={protectPublic(<SubmitGrievancePage />)} />
            <Route path="my-grievances" element={protectPublic(<MyGrievancesPage />)} />
            <Route path="track" element={<TrackGrievancePage />} />
            <Route path="grievances/:caseReferenceId" element={protectPublic(<PublicCaseDetailPage />)} />
            <Route path="grievances/:caseReferenceId/timeline" element={protectPublic(<PublicCaseDetailPage />)} />
            <Route path="grievances/:caseReferenceId/reopen" element={protectPublic(<PublicCaseDetailPage />)} />
            <Route path="notifications" element={protectPublic(<NotificationsPage audience="public" />)} />
            <Route path="profile" element={protectPublic(<PublicProfilePage />)} />
            <Route path="help" element={<PublicHelpPage />} />
            <Route path="faq" element={<PublicHelpPage />} />
          </Route>

          <Route path="/department/login" element={<InternalLoginPage />} />
          <Route path="/department" element={protectInternal(<InternalLayout />)}>
            <Route index element={<Navigate to="dashboard" replace />} />
            <Route path="dashboard" element={<InternalDashboardPage />} />
            <Route path="cases" element={<CaseListPage />} />
            <Route path="cases/assigned" element={<CaseListPage />} />
            <Route path="cases/jurisdiction" element={protectInternal(<CaseListPage />, 'DASHBOARD_VIEW_JURISDICTION')} />
            <Route path="cases/section" element={<Navigate to="/department/cases/jurisdiction" replace />} />
            <Route path="cases/escalated" element={<CaseListPage />} />
            <Route path="cases/sla-warning" element={<CaseListPage />} />
            <Route path="cases/sla-breached" element={<CaseListPage />} />
            <Route path="cases/:caseReferenceId" element={<CaseDetailPage />} />
            <Route path="cases/:caseReferenceId/history" element={<CaseDetailPage />} />
            <Route path="cases/:caseReferenceId/documents" element={<CaseDetailPage />} />
            <Route path="case-management" element={protectInternalAny(<CaseManagementPage />, ['CASEMGMT_VIEW_ASSIGNED', 'CASEMGMT_VIEW_JURISDICTION', 'CASEMGMT_VIEW_STATE'])} />
            <Route path="case-management/:id" element={protectInternalAny(<CaseManagementDetailPage />, ['CASEMGMT_VIEW_ASSIGNED', 'CASEMGMT_VIEW_JURISDICTION', 'CASEMGMT_VIEW_STATE'])} />
            <Route path="hearings" element={protectInternalAny(<CauseListPage />, ['HEARING_VIEW', 'CASEMGMT_VIEW_ASSIGNED', 'CASEMGMT_VIEW_JURISDICTION', 'CASEMGMT_VIEW_STATE'])} />
            <Route path="notices" element={protectInternalAny(<NoticeManagementPage />, ['NOTICE_VIEW_ASSIGNED', 'NOTICE_VIEW_JURISDICTION', 'NOTICE_VIEW_STATE'])} />
            <Route path="file-movements" element={protectInternal(<FileMovementsPage />, 'FILE_MOVEMENT_VIEW')} />
            <Route path="documents" element={protectInternalAny(<DocumentRepositoryPage />, ['DOC_REPO_VIEW_ASSIGNED', 'DOC_REPO_VIEW_JURISDICTION', 'DOC_REPO_VIEW_STATE', 'LEGAL_DOCUMENT_VIEW'])} />
            <Route path="legal-management" element={<OptionalModuleRoute module="legalManagement"><>{protectInternalAny(<LegalManagementPage />, ['LEGAL_VIEW_ASSIGNED', 'LEGAL_VIEW_JURISDICTION', 'LEGAL_VIEW_STATE'])}</></OptionalModuleRoute>} />
            <Route path="legal-management/cases/:id" element={<OptionalModuleRoute module="legalManagement"><>{protectInternalAny(<LegalManagementCasePage />, ['LEGAL_VIEW_ASSIGNED', 'LEGAL_VIEW_JURISDICTION', 'LEGAL_VIEW_STATE'])}</></OptionalModuleRoute>} />
            <Route path="compliance" element={<OptionalModuleRoute module="complianceManagement"><>{protectInternalAny(<ComplianceManagementPage />, ['COMPLIANCE_VIEW_ASSIGNED', 'COMPLIANCE_VIEW_JURISDICTION', 'COMPLIANCE_VIEW_STATE'])}</></OptionalModuleRoute>} />
            <Route path="compliance/:id" element={<OptionalModuleRoute module="complianceManagement"><>{protectInternalAny(<ComplianceObligationPage />, ['COMPLIANCE_VIEW_ASSIGNED', 'COMPLIANCE_VIEW_JURISDICTION', 'COMPLIANCE_VIEW_STATE'])}</></OptionalModuleRoute>} />
            <Route path="helpdesk/new-grievance" element={protectInternal(<HelpdeskSubmissionPage />, 'CASE_CREATE_HELPDESK')} />
            <Route path="reports" element={protectInternal(<ReportsPage />, 'REPORT_VIEW')} />
            <Route path="reports/mis" element={protectInternal(<MISReportPage />, 'REPORT_VIEW')} />
            <Route path="notifications" element={<NotificationsPage audience="internal" />} />
            <Route path="profile" element={<ProfilePage />} />
          </Route>

          <Route path="/admin/login" element={<Navigate to="/department/login" replace />} />
          <Route path="/admin" element={protectInternal(<InternalLayout />)}>
            <Route index element={<Navigate to="dashboard" replace />} />
            <Route path="dashboard" element={protectInternal(<InternalDashboardPage admin />, 'DASHBOARD_VIEW_STATE')} />
            <Route path="institutes" element={protectInternalProtected(<AdminResourcePage resource="organizations" />, 'SETTINGS_MANAGE')} />
            <Route path="sections" element={<Navigate to="/admin/jurisdictions" replace />} />
            <Route path="jurisdictions" element={protectInternal(<AdminResourcePage resource="jurisdictions" />, 'JURISDICTION_MANAGE')} />
            <Route path="designations" element={protectInternal(<AdminResourcePage resource="designations" />, 'DESIGNATION_MANAGE')} />
            <Route path="users" element={protectInternal(<UsersPage />, 'USER_VIEW')} />
            <Route path="users/:id" element={protectInternal(<UsersPage />, 'USER_VIEW')} />
            <Route path="reporting-hierarchy" element={protectInternal(<UsersPage />, 'USER_VIEW')} />
            <Route path="roles" element={protectInternal(<RolesPage />, 'ROLE_VIEW')} />
            <Route path="permissions" element={protectInternal(<RolesPage />, 'ROLE_VIEW')} />
            <Route path="role-permissions" element={protectInternal(<RolesPage />, 'ROLE_VIEW')} />
            <Route path="categories" element={protectInternal(<AdminResourcePage resource="categories" />, 'CATEGORY_MANAGE')} />
            <Route path="sla" element={protectInternal(<AdminResourcePage resource="priorities" />, 'PRIORITY_MANAGE')} />
            <Route path="priorities" element={protectInternal(<AdminResourcePage resource="priorities" />, 'PRIORITY_MANAGE')} />
            <Route path="assignment-rules" element={protectInternal(<AdminResourcePage resource="routingRules" />, 'ROUTING_RULE_MANAGE')} />
            <Route path="routing-rules" element={protectInternal(<AdminResourcePage resource="routingRules" />, 'ROUTING_RULE_MANAGE')} />
            <Route path="escalation-rules" element={protectInternal(<AdminResourcePage resource="escalationRules" />, 'ESCALATION_RULE_MANAGE')} />
            <Route path="notification-templates" element={protectInternal(<AdminResourcePage resource="notificationTemplates" />, 'NOTIFICATION_TEMPLATE_MANAGE')} />
            <Route path="notice-templates" element={protectInternal(<NoticeTemplatesPage />, 'NOTICE_TEMPLATE_MANAGE')} />
            <Route path="legal-advisers" element={<OptionalModuleRoute module="legalManagement" disabledRedirectTo="/admin/dashboard"><>{protectInternalAny(<LegalAdvisersPage />, ['LEGAL_MASTER_VIEW', 'LEGAL_MASTER_MANAGE'])}</></OptionalModuleRoute>} />
            <Route path="compliance-rules" element={<OptionalModuleRoute module="complianceManagement" disabledRedirectTo="/admin/dashboard"><>{protectInternal(<ComplianceRulesPage />, 'COMPLIANCE_RULE_MANAGE')}</></OptionalModuleRoute>} />
            <Route path="audit-logs" element={protectInternal(<AuditLogsPage />, 'AUDIT_LOG_VIEW')} />
            <Route path="reports" element={protectInternal(<ReportsPage />, 'REPORT_VIEW')} />
            <Route path="reports/mis" element={protectInternal(<MISReportPage />, 'REPORT_VIEW')} />
            <Route path="settings" element={protectInternalProtected(<SettingsPage />, 'SETTINGS_MANAGE')} />
          </Route>

          <Route path="/forbidden" element={<ForbiddenPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Routes>
      </BrowserRouter>
    </Providers>
  );
}
