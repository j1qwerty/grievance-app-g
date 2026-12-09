export type ActorType = 'internal' | 'public';
export interface CurrentUser {
  id: string;
  fullName: string;
  username?: string;
  mobile?: string;
  email?: string;
  address?: string | null;
  gender?: 'MALE' | 'FEMALE' | 'OTHER' | 'PREFER_NOT_TO_SAY' | string | null;
  dateOfBirth?: string | null;
  districtId?: string | null;
  districtName?: string | null;
  emailVerifiedAt?: string | null;
  phone?: string;
  jurisdictionId?: string;
  jurisdictionName?: string;
  designationId?: string;
  designationName?: string;
  managerId?: string;
}
export interface Session {
  actorType: ActorType;
  user: CurrentUser;
  roles: string[];
  permissions: string[];
  /**
   * True when the user holds a protected system role. Global master data (organization
   * directory, system settings, optional module flags) is served only to such users, so the
   * client hides navigation and routes that the API would refuse.
   */
  isProtected: boolean;
}
export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}
export interface Pagination {
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
}
export interface Paginated<T> {
  items: T[];
  pagination: Pagination;
}
export interface CursorPaginated<T> {
  items: T[];
  nextCursor: string | null;
}
export interface NoticeRecipient {
  id: string;
  recipientType: string;
  name: string;
  mobile?: string | null;
  email?: string | null;
  address?: string | null;
  status: 'PREPARED' | 'ISSUED' | 'SENT' | 'DELIVERED' | 'FAILED';
  issuedAt?: string | null;
  deliveredAt?: string | null;
  failureReason?: string | null;
}
export interface NoticeDelivery {
  id: string;
  recipientName: string;
  recipientMobile?: string | null;
  channel: 'MANUAL' | 'SMS' | 'EMAIL' | 'IN_APP';
  method: 'MANUAL' | 'SCRIPT';
  status: 'PREPARED' | 'SENT' | 'DELIVERED' | 'FAILED';
  sentAt?: string | null;
  deliveredAt?: string | null;
  failureReason?: string | null;
  createdAt: string;
}
export interface NoticeListItem {
  id: string;
  noticeNumber: string;
  noticeType: 'SUMMONS' | 'HEARING' | 'ADJOURNMENT' | 'COMPLIANCE' | 'REMINDER';
  subject: string;
  status: 'DRAFT' | 'GENERATED' | 'ISSUED' | 'CANCELLED';
  jurisdictionId: string;
  jurisdictionName: string;
  generatedAt?: string | null;
  issuedAt?: string | null;
  createdAt: string;
  updatedAt: string;
  caseNumber?: string | null;
  caseTitle?: string | null;
  grievanceReference?: string | null;
  hearingTitle?: string | null;
  hearingScheduledAt?: string | null;
  recipientCount: number;
}
export interface NoticeDetail {
  notice: Record<string, any>;
  recipients: NoticeRecipient[];
  deliveries: NoticeDelivery[];
  template?: Record<string, any> | null;
  generatedDocuments: Array<{ id: string; documentNumber: string; title: string; currentVersion: number; currentVersionId: string; createdAt: string }>;
}
export interface NoticeTemplate {
  id: string;
  code: string;
  name: string;
  noticeType: NoticeListItem['noticeType'];
  subjectTemplate: string;
  bodyTemplate: string;
  version: number;
  isActive: boolean | number;
  createdAt: string;
  updatedAt: string;
}
export interface LegalDocumentListItem {
  id: string;
  documentNumber: string;
  title: string;
  category: string;
  visibility: 'PUBLIC' | 'INTERNAL' | 'CONFIDENTIAL';
  status: 'ACTIVE' | 'ARCHIVED' | 'DELETED';
  currentVersion: number;
  createdAt: string;
  updatedAt: string;
  originalName: string;
  mimeType: string;
  sizeBytes: number;
  sha256: string;
  scanStatus: string;
  grievanceId?: string | null;
  grievanceReference?: string | null;
  legalCaseId?: string | null;
  caseNumber?: string | null;
  hearingId?: string | null;
  hearingTitle?: string | null;
  noticeId?: string | null;
  noticeNumber?: string | null;
  jurisdictionName: string;
}
export interface LegalDocumentDetail {
  document: Record<string, any>;
  versions: Array<{
    id: string;
    versionNumber: number;
    originalName: string;
    mimeType: string;
    sizeBytes: number;
    sha256: string;
    scanStatus: string;
    storageStatus: string;
    uploadedBy?: string | null;
    createdAt: string;
  }>;
}

export type LegalAdviserType = 'ADVOCATE' | 'LEGAL_ADVISER';
export type LegalAssignmentStatus = 'ACTIVE' | 'COMPLETED' | 'CLOSED' | 'CANCELLED';
export type LegalOpinionStatus = 'DRAFT' | 'SUBMITTED' | 'CLOSED';
export type LegalActionStatus = 'OPEN' | 'IN_PROGRESS' | 'COMPLETED' | 'CANCELLED';

export interface LegalAdviserListItem {
  id: string;
  adviserType: LegalAdviserType;
  name: string;
  enrollmentNumber?: string | null;
  barCouncil?: string | null;
  specialization?: string | null;
  mobile?: string | null;
  email?: string | null;
  address?: string | null;
  jurisdictionId: string;
  jurisdictionName: string;
  userId?: string | null;
  userName?: string | null;
  username?: string | null;
  isActive: boolean | number;
  notes?: string | null;
  activeAssignmentCount: number;
  assignmentCount: number;
}
export interface LegalAdviserDetail extends LegalAdviserListItem {
  assignments: Array<{
    id: string;
    legalCaseId: string;
    caseNumber: string;
    caseTitle: string;
    status: LegalAssignmentStatus;
    assignedAt: string;
    endedAt?: string | null;
    currentProgressPercentage: number;
    closureNote?: string | null;
    notes?: string | null;
  }>;
  opinions: Array<{ id: string; legalCaseId: string; caseNumber: string; subject: string; status: LegalOpinionStatus; submittedAt?: string | null; closedAt?: string | null; createdAt: string; updatedAt: string }>;
  actions: Array<{ id: string; legalCaseId: string; caseNumber: string; actionType: string; title: string; dueDate?: string | null; status: LegalActionStatus; progressPercentage: number; completedAt?: string | null }>;
}
export interface LegalDashboard {
  summary: { totalCases: number; activeCases: number; pendingActions: number; submittedOpinions: number; complianceActions: number };
  cases: Array<{ id: string; caseNumber: string; title: string; status: string; jurisdictionId: string; jurisdictionName: string; nextHearingAt?: string | null }>;
  upcomingHearings: Array<{ id: string; legalCaseId: string; caseNumber: string; caseTitle: string; title: string; scheduledAt: string; mode: string; venue?: string | null; meetingProvider: string }>;
  pendingActionsList: Array<{ id: string; legalCaseId: string; caseNumber: string; actionType: string; title: string; dueDate?: string | null; status: LegalActionStatus; progressPercentage: number; adviserName: string }>;
  complianceVisibility: { source: string; pending: number };
}
export interface LegalManagementCaseDetail extends LegalCaseDetail {
  legalAdvisers: Array<{
    id: string;
    legalAdviserId: string;
    adviserType: LegalAdviserType;
    name: string;
    enrollmentNumber?: string | null;
    specialization?: string | null;
    status: LegalAssignmentStatus;
    assignedAt: string;
    endedAt?: string | null;
    currentProgressPercentage: number;
    closureNote?: string | null;
    notes?: string | null;
  }>;
  legalOpinions: Array<{
    id: string;
    legalCaseId: string;
    legalAdviserId: string;
    adviserName: string;
    subject: string;
    opinionText: string;
    recommendation?: string | null;
    status: LegalOpinionStatus;
    submittedAt?: string | null;
    closedAt?: string | null;
    createdAt: string;
    updatedAt: string;
  }>;
  legalActions: Array<{
    id: string;
    legalCaseId: string;
    legalAdviserId: string;
    adviserName: string;
    hearingId?: string | null;
    actionType: string;
    title: string;
    description: string;
    dueDate?: string | null;
    status: LegalActionStatus;
    progressPercentage: number;
    completedAt?: string | null;
    createdAt: string;
    updatedAt: string;
  }>;
  legalProgress: Array<{ id: string; assignmentId: string; progressPercentage: number; note: string; createdBy?: string | null; createdAt: string }>;
  complianceVisibility: { source: string; pending: number };
}
export interface NotificationItem {
  id: string;
  eventCode: string;
  title: string;
  message: string;
  channel: 'IN_APP' | 'EMAIL' | 'SMS';
  deliveryStatus: 'PENDING' | 'SENT' | 'DELIVERED' | 'FAILED' | 'READ';
  readAt?: string | null;
  sentAt?: string | null;
  deliveredAt?: string | null;
  createdAt: string;
  grievanceId?: string | null;
}
export interface NotificationUnreadCount {
  count: number;
}
export interface LookupItem {
  id: string;
  name: string;
  code?: string;
  parentId?: string | null;
  level?: number;
  unitType?: string;
  rankLevel?: number;
  slaHours?: number;
  warningHours?: number;
}
export interface Lookups {
  organizations: LookupItem[];
  jurisdictions: LookupItem[];
  designations: LookupItem[];
  categories: LookupItem[];
  priorities: LookupItem[];
  roles: LookupItem[];
  statuses: string[];
}
export interface CaseListItem {
  id: string;
  referenceNo: string;
  title: string;
  requesterName?: string;
  requesterMobile?: string;
  status: string;
  slaDueAt: string;
  createdAt: string;
  jurisdictionName: string;
  categoryName: string;
  priorityName: string;
  assigneeName?: string;
  designationName?: string;
  escalationLevel?: number;
  hasUnreadCitizenUpdate?: boolean;
  hasPendingTransferRequest?: boolean;
  citizenUpdatedAt?: string | null;
}
export interface TimelineItem {
  id: string;
  eventType?: string;
  event_type?: string;
  message?: string;
  public_message?: string;
  internal_message?: string;
  new_status?: string;
  status?: string;
  createdAt?: string;
  created_at?: string;
}
export interface PublicHearingItem {
  id: string;
  caseNumber: string;
  title: string;
  scheduledAt: string;
  durationMinutes?: number;
  mode: 'PHYSICAL' | 'ONLINE' | string;
  venue?: string | null;
  meetingLink?: string | null;
  status: string;
}

export interface PublicFinalOrderItem {
  id: string;
  caseNumber: string;
  orderNumber?: string | null;
  orderType: string;
  orderDate: string;
  title: string;
  summary: string;
}

export interface CaseDetail extends Record<string, any> {
  id: string;
  referenceNo: string;
  reference_no: string;
  title: string;
  description: string;
  status: string;
  incident_date?: string | null;
  incidentDate?: string | null;
  location?: string | null;
  assignedOffice?: { jurisdictionName?: string | null; designationName?: string | null } | null;
  citizenUpdateAckAt?: string | null;
  hasUnreadCitizenUpdate?: boolean;
  history: TimelineItem[];
  remarks: any[];
  documents: any[];
  upcomingHearings?: PublicHearingItem[];
  finalOrders?: PublicFinalOrderItem[];
  transfers: any[];
  transferRequests?: any[];
  pendingTransferRequest?: any | null;
  escalations: any[];
}

export interface LegalCaseListItem {
  id: string;
  caseNumber: string;
  title: string;
  caseType: string;
  courtName?: string | null;
  filingDate?: string | null;
  petitioner?: string | null;
  respondent?: string | null;
  status: string;
  jurisdictionId: string;
  jurisdictionName: string;
  assigneeId?: string | null;
  assigneeName?: string | null;
  hearingCount: number;
  nextHearingAt?: string | null;
  createdAt: string;
  updatedAt: string;
}
export interface CaseHearing {
  id: string;
  legalCaseId: string;
  title: string;
  agenda?: string | null;
  scheduledAt: string;
  durationMinutes: number;
  mode: 'PHYSICAL' | 'ONLINE';
  venue?: string | null;
  meetingProvider: 'NONE' | 'WEBEX' | 'MANUAL';
  meetingId?: string | null;
  meetingNumber?: string | null;
  meetingLink?: string | null;
  meetingPassword?: string | null;
  status: 'SCHEDULED' | 'ADJOURNED' | 'COMPLETED' | 'CANCELLED';
  adjournedTo?: string | null;
  proceedingsSummary?: string | null;
  completedAt?: string | null;
  createdAt: string;
  updatedAt: string;
}
export interface CaseActivity {
  id: string;
  eventType: string;
  message: string;
  actorName?: string | null;
  createdAt: string;
}
export interface CaseProceeding {
  id: string;
  legalCaseId: string;
  hearingId?: string | null;
  note: string;
  createdByName?: string | null;
  createdAt: string;
}
export interface CaseOrder {
  id: string;
  legalCaseId: string;
  hearingId?: string | null;
  orderNumber?: string | null;
  orderType: string;
  orderDate: string;
  title: string;
  summary: string;
  createdByName?: string | null;
  createdAt: string;
}
export interface LegalCaseDetail extends LegalCaseListItem {
  case_number: string;
  created_at?: string;
  assignee_name?: string | null;
  case_type: string;
  court_name?: string | null;
  filing_date?: string | null;
  contact_mobile?: string | null;
  grievance_id?: string | null;
  jurisdiction_id: string;
  jurisdiction_name: string;
  description: string;
  webexConfigured?: boolean;
  hearings: CaseHearing[];
  activities: CaseActivity[];
  proceedings: CaseProceeding[];
  orders: CaseOrder[];
  hearingMessageLogs: Array<{
    id: string;
    hearingId: string;
    channel: 'WHATSAPP';
    method: 'MANUAL' | 'SCRIPT';
    recipientMobile: string;
    message?: string;
    status: 'PREPARED' | 'SENT' | 'FAILED';
    createdBy?: string;
    sentAt?: string | null;
    createdAt: string;
  }>;
}

export type ComplianceSourceType = 'COURT_ORDER' | 'COMMISSION_ORDER' | 'NOTICE' | 'DIRECTION' | 'OTHER';
export type CompliancePriority = 'NORMAL' | 'HIGH' | 'CRITICAL';
export type ComplianceStatus = 'OPEN' | 'IN_PROGRESS' | 'PARTIALLY_COMPLIED' | 'COMPLIED' | 'OVERDUE' | 'ESCALATED' | 'CLOSED' | 'CANCELLED';
export type ComplianceAtrResult = 'COMPLIED' | 'PARTIAL' | 'NOT_COMPLIED';
export type ComplianceAtrStatus = 'SUBMITTED' | 'ACCEPTED' | 'REJECTED' | 'NEEDS_MORE_INFO';
export type ContemptReviewStatus = 'NOT_FLAGGED' | 'FLAGGED' | 'UNDER_REVIEW' | 'CONFIRMED' | 'DISMISSED';
export interface ComplianceObligation {
  id: string;
  complianceNumber: string;
  legalCaseId: string;
  caseNumber: string;
  caseTitle: string;
  jurisdictionId: string;
  jurisdictionName: string;
  sourceType: ComplianceSourceType;
  sourceReference?: string | null;
  title: string;
  description: string;
  responsibleAuthority?: string | null;
  obligatedPartyName: string;
  obligatedPartyReference?: string | null;
  dueDate: string;
  priority: CompliancePriority;
  status: ComplianceStatus;
  escalationLevel: number;
  repeatDefaulterCount: number;
  isRepeatDefaulter: boolean | number;
  isCritical: boolean | number;
  contemptCandidate: boolean | number;
  contemptReviewStatus: ContemptReviewStatus;
  contemptReason?: string | null;
  closedAt?: string | null;
  closureNote?: string | null;
  createdAt: string;
  updatedAt: string;
}
export interface ComplianceAtr {
  id: string;
  reportNumber: string;
  reportText: string;
  complianceResult: ComplianceAtrResult;
  status: ComplianceAtrStatus;
  supportingDocumentId?: string | null;
  submittedBy: string;
  submittedByName?: string | null;
  submittedAt: string;
  reviewedBy?: string | null;
  reviewedByName?: string | null;
  reviewedAt?: string | null;
  reviewerNote?: string | null;
}
export interface ComplianceObligationDetail {
  obligation: ComplianceObligation;
  actionTakenReports: ComplianceAtr[];
  events: Array<{ id: string; eventType: string; message: string; actorName?: string | null; createdAt: string }>;
  reminders: Array<{ id: string; reminderType: string; reminderDay: string; recipientCount: number; queuedAt: string }>;
}
export interface ComplianceDashboard {
  summary: { total: number; active: number; dueSoon: number; overdue: number; escalated: number; repeatDefaulters: number; critical: number; contemptCandidates: number };
  risks: ComplianceObligation[];
  byStatus: Array<{ name: string; value: number }>;
  byPriority: Array<{ name: string; value: number }>;
}
export interface ComplianceRule {
  key: string;
  value: number;
  description: string;
  min: number;
  max: number;
  updatedAt?: string | null;
}

export interface MISReport {
  modules: { caseManagement: boolean; legalManagement: boolean; complianceManagement: boolean };
  generatedAt: string;
  period: 'day' | 'month' | 'year';
  dateFrom: string;
  dateTo: string;
  grievances: {
    summary: Record<string, number | null>;
    trend: Array<{ day?: string; month?: string; year?: string; created: number; disposed: number; escalated: number }>;
    byStatus: Array<{ name: string; total: number }>;
    byJurisdiction: Array<{ jurisdictionId: string; jurisdictionName: string; total: number; disposed: number; pending: number; slaBreached: number }>;
    byCategory: Array<{ categoryId: string; categoryName: string; total: number; disposed: number; pending: number }>;
    officerPerformance: Array<{ officerId: string; officerName: string; designation: string; assigned: number; disposed: number; pending: number; escalated: number }>;
  };
  legalCases: { total: number | null; active: number | null; disposed: number | null };
  hearings: {
    summary: { total: number | null; upcoming: number | null; completed: number | null; online: number | null };
    upcoming: Array<{ id: string; title: string; scheduledAt: string; mode: string; status: string; legalCaseId: string; caseNumber: string; caseTitle: string; jurisdictionName: string }>;
  };
  compliance: { total: number | null; active: number | null; overdue: number | null; escalated: number | null; contemptCandidates: number | null } | null;
}


export interface CauseListItem {
  id: string;
  legalCaseId: string;
  caseNumber: string;
  caseTitle: string;
  courtName?: string | null;
  petitioner?: string | null;
  respondent?: string | null;
  jurisdictionName?: string | null;
  assigneeName?: string | null;
  title: string;
  agenda?: string | null;
  scheduledAt: string;
  durationMinutes: number;
  mode: 'PHYSICAL' | 'ONLINE' | string;
  venue?: string | null;
  meetingProvider?: string | null;
  meetingLink?: string | null;
  status: 'SCHEDULED' | 'ADJOURNED' | 'COMPLETED' | 'CANCELLED' | string;
}

export interface FileMovementItem {
  id: string;
  fileReference: string;
  grievanceId?: string | null;
  grievanceReference?: string | null;
  legalCaseId?: string | null;
  caseNumber?: string | null;
  fromSection?: string | null;
  toSection: string;
  fromJurisdictionId?: string | null;
  fromJurisdictionName?: string | null;
  toJurisdictionId?: string | null;
  toJurisdictionName?: string | null;
  fromUserId?: string | null;
  fromUserName?: string | null;
  toUserId?: string | null;
  toUserName?: string | null;
  currentHolderUserId?: string | null;
  currentHolderName?: string | null;
  status: 'IN_TRANSIT' | 'RECEIVED' | 'RETURNED' | string;
  purpose: string;
  remarks?: string | null;
  dispatchedAt?: string | null;
  receivedAt?: string | null;
  createdAt?: string | null;
  updatedAt?: string | null;
}

export interface FileMovementTrailItem {
  id: string;
  fileReference: string;
  fromSection?: string | null;
  toSection: string;
  status: string;
  purpose: string;
  remarks?: string | null;
  dispatchedAt?: string | null;
  receivedAt?: string | null;
  dispatchedByName?: string | null;
  receivedByName?: string | null;
  currentHolderName?: string | null;
}

export interface FileMovementDetail {
  movement: Record<string, any>;
  trail: FileMovementTrailItem[];
}

export interface ReportSchedule {
  id: string;
  organizationId: string;
  name: string;
  reportType: 'CASES' | 'MIS' | string;
  format: 'CSV' | 'XLSX' | 'PDF' | string;
  frequency: 'DAILY' | 'WEEKLY' | 'MONTHLY' | string;
  filtersJson?: string | null;
  recipientEmails: string;
  isActive: number | boolean;
  lastRunAt?: string | null;
  nextRunAt?: string | null;
  createdByName?: string | null;
  createdAt?: string | null;
  updatedAt?: string | null;
}
