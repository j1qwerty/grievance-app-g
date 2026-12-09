package com.example.data.model

enum class ActorType { PUBLIC, INTERNAL }

data class UserProfile(
  val id: String,
  val fullName: String,
  val username: String? = null,
  val mobile: String? = null,
  val email: String? = null,
  val phone: String? = null,
  val address: String? = null,
  val gender: String? = null,
  val dateOfBirth: String? = null,
  val districtId: String? = null,
  val districtName: String? = null,
  val emailVerifiedAt: String? = null,
  val jurisdictionId: String? = null,
  val jurisdictionName: String? = null,
  val designationId: String? = null,
  val designationName: String? = null,
  val managerId: String? = null,
)

data class ModuleFlags(
  val legalManagement: Boolean = false,
  val complianceManagement: Boolean = false,
)

data class SessionState(
  val actorType: ActorType,
  val user: UserProfile,
  val roles: List<String> = emptyList(),
  val permissions: Set<String> = emptySet(),
  val modules: ModuleFlags = ModuleFlags(),
  val accessToken: String = "",
  val refreshToken: String = "",
) {
  fun hasPermission(code: String): Boolean = permissions.contains(code)
  fun hasAnyPermission(vararg codes: String): Boolean = codes.any { permissions.contains(it) }
}

data class LookupItem(
  val id: String,
  val name: String,
  val code: String? = null,
  val parentId: String? = null,
  val level: Int = 1,
  val unitType: String? = null,
  val rankLevel: Int? = null,
  val slaHours: Int? = null,
  val warningHours: Int? = null,
)

data class AppLookups(
  val jurisdictions: List<LookupItem> = emptyList(),
  val categories: List<LookupItem> = emptyList(),
  val priorities: List<LookupItem> = emptyList(),
  val designations: List<LookupItem> = emptyList(),
  val statuses: List<String> = emptyList(),
)

data class CaseSummary(
  val id: String,
  val referenceNo: String,
  val title: String,
  val status: String,
  val requesterName: String? = null,
  val requesterMobile: String? = null,
  val jurisdictionName: String = "",
  val categoryName: String = "",
  val priorityName: String = "",
  val assigneeName: String? = null,
  val designationName: String? = null,
  val slaDueAt: String? = null,
  val slaBreachedAt: String? = null,
  val escalationLevel: Int = 0,
  val hasUnreadCitizenUpdate: Boolean = false,
  val hasPendingTransferRequest: Boolean = false,
  val createdAt: String? = null,
)

data class TimelineEntry(
  val id: String = "",
  val eventType: String = "",
  val message: String = "",
  val status: String? = null,
  val createdAt: String? = null,
)

data class RemarkEntry(
  val id: String = "",
  val remarkType: String = "PUBLIC",
  val message: String = "",
  val createdByName: String? = null,
  val createdAt: String? = null,
)

data class DocumentEntry(
  val id: String,
  val originalName: String,
  val documentType: String = "SUPPORTING",
  val visibility: String = "PUBLIC",
  val mimeType: String = "application/octet-stream",
  val sizeBytes: Long = 0,
  val scanStatus: String = "CLEAN",
  val createdAt: String? = null,
)

data class TransferRequestEntry(
  val id: String,
  val status: String,
  val requestedByName: String? = null,
  val approverId: String? = null,
  val approverName: String? = null,
  val requestedToJurisdictionName: String? = null,
  val requestedToCategoryName: String? = null,
  val requestedTargetDesignationName: String? = null,
  val requestReason: String = "",
  val decisionReason: String? = null,
  val createdAt: String? = null,
)

data class TransferRecord(
  val id: String,
  val fromJurisdictionName: String? = null,
  val toJurisdictionName: String? = null,
  val fromCategoryName: String? = null,
  val toCategoryName: String? = null,
  val reason: String = "",
  val createdAt: String? = null,
)

data class EscalationRecord(
  val id: String,
  val escalationType: String = "MANUAL",
  val newLevel: Int = 1,
  val reason: String = "",
  val createdAt: String? = null,
)

data class PublicHearingEntry(
  val id: String,
  val caseNumber: String = "",
  val title: String = "",
  val scheduledAt: String = "",
  val mode: String = "PHYSICAL",
  val venue: String? = null,
  val meetingLink: String? = null,
  val status: String = "SCHEDULED",
)

data class PublicOrderEntry(
  val id: String,
  val caseNumber: String = "",
  val orderNumber: String? = null,
  val orderType: String = "",
  val orderDate: String = "",
  val title: String = "",
  val summary: String = "",
)

data class CaseDetailModel(
  val id: String,
  val referenceNo: String,
  val title: String,
  val description: String,
  val status: String,
  val requesterName: String? = null,
  val requesterMobile: String? = null,
  val requesterEmail: String? = null,
  val requesterAddress: String? = null,
  val jurisdictionId: String? = null,
  val jurisdictionName: String = "",
  val categoryId: String? = null,
  val categoryName: String = "",
  val priorityId: String? = null,
  val priorityName: String = "",
  val currentAssigneeId: String? = null,
  val assigneeName: String? = null,
  val designationName: String? = null,
  val assignedOfficeLabel: String? = null,
  val incidentDate: String? = null,
  val location: String? = null,
  val slaDueAt: String? = null,
  val createdAt: String? = null,
  val updatedAt: String? = null,
  val resolutionSummary: String? = null,
  val closureSummary: String? = null,
  val escalationLevel: Int = 0,
  val hasUnreadCitizenUpdate: Boolean = false,
  val citizenUpdateAckAt: String? = null,
  val history: List<TimelineEntry> = emptyList(),
  val remarks: List<RemarkEntry> = emptyList(),
  val documents: List<DocumentEntry> = emptyList(),
  val transfers: List<TransferRecord> = emptyList(),
  val pendingTransferRequest: TransferRequestEntry? = null,
  val escalations: List<EscalationRecord> = emptyList(),
  val upcomingHearings: List<PublicHearingEntry> = emptyList(),
  val finalOrders: List<PublicOrderEntry> = emptyList(),
)

data class EligibleAssignee(
  val id: String,
  val fullName: String,
  val designationName: String = "",
  val openWorkload: Int = 0,
)

data class NotificationModel(
  val id: String,
  val eventCode: String = "",
  val title: String,
  val message: String,
  val channel: String = "IN_APP",
  val deliveryStatus: String = "SENT",
  val readAt: String? = null,
  val createdAt: String? = null,
  val grievanceId: String? = null,
) {
  val isUnread: Boolean get() = readAt.isNullOrBlank() && deliveryStatus != "READ"
}

data class NamedMetric(val name: String, val value: Int, val secondary: Int = 0)

data class PublicDashboardModel(
  val total: Int = 0,
  val pending: Int = 0,
  val resolved: Int = 0,
  val closed: Int = 0,
  val reopened: Int = 0,
  val recent: List<CaseSummary> = emptyList(),
)

data class InternalDashboardModel(
  val total: Int = 0,
  val open: Int = 0,
  val assigned: Int = 0,
  val inProgress: Int = 0,
  val resolved: Int = 0,
  val closed: Int = 0,
  val transferred: Int = 0,
  val escalated: Int = 0,
  val slaBreached: Int = 0,
  val nearBreach: Int = 0,
  val byStatus: List<NamedMetric> = emptyList(),
  val byCategory: List<NamedMetric> = emptyList(),
  val byPriority: List<NamedMetric> = emptyList(),
  val districts: List<NamedMetric> = emptyList(),
  val officerPerformance: List<NamedMetric> = emptyList(),
  val recent: List<CaseSummary> = emptyList(),
  val legalTotal: Int? = null,
  val legalActive: Int? = null,
  val hearingUpcoming: Int? = null,
  val hearingCompleted: Int? = null,
  val complianceActive: Int? = null,
  val complianceOverdue: Int? = null,
  val complianceContempt: Int? = null,
)

// Operations Models
data class CauseListHearing(
  val id: String,
  val legalCaseId: String,
  val caseNumber: String,
  val caseTitle: String,
  val title: String,
  val agenda: String? = null,
  val scheduledAt: String,
  val durationMinutes: Int = 60,
  val mode: String = "PHYSICAL",
  val venue: String? = null,
  val meetingProvider: String = "NONE",
  val meetingLink: String? = null,
  val status: String = "SCHEDULED",
  val jurisdictionName: String? = null,
)

data class LegalCaseSummary(
  val id: String,
  val caseNumber: String,
  val title: String,
  val caseType: String,
  val courtName: String? = null,
  val petitioner: String? = null,
  val respondent: String? = null,
  val status: String = "OPEN",
  val jurisdictionId: String = "",
  val jurisdictionName: String = "",
  val assigneeName: String? = null,
  val hearingCount: Int = 0,
  val nextHearingAt: String? = null,
)

data class CaseProceedingModel(
  val id: String,
  val hearingId: String? = null,
  val note: String,
  val createdByName: String? = null,
  val createdAt: String? = null,
)

data class CaseOrderModel(
  val id: String,
  val orderNumber: String? = null,
  val orderType: String,
  val orderDate: String,
  val title: String,
  val summary: String,
  val createdByName: String? = null,
)

data class LegalCaseDetailModel(
  val id: String,
  val caseNumber: String,
  val title: String,
  val caseType: String,
  val courtName: String? = null,
  val filingDate: String? = null,
  val petitioner: String? = null,
  val respondent: String? = null,
  val contactMobile: String? = null,
  val description: String = "",
  val status: String = "OPEN",
  val jurisdictionId: String = "",
  val jurisdictionName: String = "",
  val hearings: List<CauseListHearing> = emptyList(),
  val proceedings: List<CaseProceedingModel> = emptyList(),
  val orders: List<CaseOrderModel> = emptyList(),
)

data class NoticeSummary(
  val id: String,
  val noticeNumber: String,
  val noticeType: String,
  val subject: String,
  val status: String,
  val jurisdictionName: String = "",
  val caseNumber: String? = null,
  val grievanceReference: String? = null,
  val recipientCount: Int = 0,
  val createdAt: String? = null,
)

data class NoticeTemplateItem(
  val id: String,
  val code: String,
  val name: String,
  val noticeType: String,
  val subjectTemplate: String,
  val bodyTemplate: String,
)

data class NoticeRecipientModel(
  val id: String,
  val recipientType: String,
  val name: String,
  val mobile: String? = null,
  val email: String? = null,
  val status: String = "PREPARED",
)

data class NoticeDetailModel(
  val id: String,
  val noticeNumber: String,
  val noticeType: String,
  val subject: String,
  val body: String,
  val status: String,
  val jurisdictionName: String = "",
  val recipients: List<NoticeRecipientModel> = emptyList(),
  val deliveryCount: Int = 0,
)

data class FileMovementSummary(
  val id: String,
  val fileReference: String,
  val grievanceReference: String? = null,
  val caseNumber: String? = null,
  val fromSection: String? = null,
  val toSection: String,
  val currentHolderName: String? = null,
  val status: String,
  val purpose: String,
  val remarks: String? = null,
  val dispatchedAt: String? = null,
  val receivedAt: String? = null,
)

data class FileMovementDetailModel(
  val movement: FileMovementSummary,
  val trail: List<FileMovementSummary> = emptyList(),
)

data class RepoDocumentSummary(
  val id: String,
  val documentNumber: String,
  val title: String,
  val category: String,
  val visibility: String,
  val currentVersion: Int = 1,
  val originalName: String,
  val mimeType: String,
  val sizeBytes: Long = 0,
  val scanStatus: String = "CLEAN",
  val jurisdictionName: String = "",
  val createdAt: String? = null,
)

data class RepoDocumentVersion(
  val id: String,
  val versionNumber: Int,
  val originalName: String,
  val sizeBytes: Long,
  val scanStatus: String,
  val createdAt: String? = null,
)

data class RepoDocumentDetailModel(
  val doc: RepoDocumentSummary,
  val versions: List<RepoDocumentVersion> = emptyList(),
)

data class LegalAdviserModel(
  val id: String,
  val adviserType: String,
  val name: String,
  val enrollmentNumber: String? = null,
  val specialization: String? = null,
  val mobile: String? = null,
  val email: String? = null,
  val jurisdictionName: String = "",
  val activeAssignmentCount: Int = 0,
)

data class LegalActionModel(
  val id: String,
  val legalCaseId: String,
  val caseNumber: String = "",
  val actionType: String = "",
  val title: String,
  val description: String = "",
  val dueDate: String? = null,
  val status: String = "OPEN",
  val progressPercentage: Int = 0,
  val adviserName: String = "",
)

data class LegalOpinionModel(
  val id: String,
  val adviserName: String = "",
  val subject: String,
  val opinionText: String = "",
  val recommendation: String? = null,
  val status: String = "DRAFT",
)

data class LegalAssignmentModel(
  val id: String,
  val adviserName: String,
  val adviserType: String,
  val status: String,
  val progressPercentage: Int = 0,
)

data class LegalDashboardModel(
  val totalCases: Int = 0,
  val activeCases: Int = 0,
  val pendingActions: Int = 0,
  val submittedOpinions: Int = 0,
  val cases: List<LegalCaseSummary> = emptyList(),
  val pendingActionsList: List<LegalActionModel> = emptyList(),
)

data class LegalManagementCaseDetailModel(
  val id: String,
  val caseNumber: String,
  val title: String,
  val status: String,
  val assignments: List<LegalAssignmentModel> = emptyList(),
  val opinions: List<LegalOpinionModel> = emptyList(),
  val actions: List<LegalActionModel> = emptyList(),
)

data class ComplianceObligationModel(
  val id: String,
  val complianceNumber: String,
  val legalCaseId: String,
  val caseNumber: String,
  val caseTitle: String,
  val jurisdictionName: String,
  val sourceType: String,
  val title: String,
  val description: String,
  val obligatedPartyName: String,
  val dueDate: String,
  val priority: String,
  val status: String,
  val escalationLevel: Int = 0,
  val contemptCandidate: Boolean = false,
  val contemptReviewStatus: String = "NOT_FLAGGED",
)

data class ComplianceAtrModel(
  val id: String,
  val reportNumber: String,
  val reportText: String,
  val complianceResult: String,
  val status: String,
  val submittedByName: String? = null,
  val submittedAt: String? = null,
  val reviewerNote: String? = null,
)

data class ComplianceDashboardModel(
  val total: Int = 0,
  val active: Int = 0,
  val dueSoon: Int = 0,
  val overdue: Int = 0,
  val escalated: Int = 0,
  val contemptCandidates: Int = 0,
  val risks: List<ComplianceObligationModel> = emptyList(),
)

data class ComplianceDetailModel(
  val obligation: ComplianceObligationModel,
  val atrs: List<ComplianceAtrModel> = emptyList(),
  val events: List<TimelineEntry> = emptyList(),
)

data class ReportSummaryModel(
  val total: Int = 0,
  val resolved: Int = 0,
  val breached: Int = 0,
  val resolutionRate: Double = 0.0,
  val byJurisdiction: List<NamedMetric> = emptyList(),
  val byCategory: List<NamedMetric> = emptyList(),
)

data class MisReportModel(
  val period: String = "month",
  val dateFrom: String = "",
  val dateTo: String = "",
  val totalGrievances: Int = 0,
  val disposedGrievances: Int = 0,
  val pendingGrievances: Int = 0,
  val slaBreached: Int = 0,
  val byStatus: List<NamedMetric> = emptyList(),
  val byJurisdiction: List<NamedMetric> = emptyList(),
  val byCategory: List<NamedMetric> = emptyList(),
  val legalCasesTotal: Int? = null,
  val hearingsUpcoming: Int? = null,
  val complianceOverdue: Int? = null,
)

data class ReportScheduleModel(
  val id: String,
  val name: String,
  val reportType: String,
  val format: String,
  val frequency: String,
  val recipientEmails: String,
  val isActive: Boolean = true,
  val nextRunAt: String? = null,
)

data class OfflineDraftModel(
  val id: Long = 0,
  val requesterName: String,
  val requesterMobile: String,
  val requesterEmail: String,
  val requesterAddress: String,
  val jurisdictionId: String,
  val jurisdictionName: String,
  val categoryId: String,
  val categoryName: String,
  val priorityId: String,
  val priorityName: String,
  val title: String,
  val description: String,
  val incidentDate: String,
  val location: String,
  val createdAt: Long = System.currentTimeMillis(),
)

data class SelectedFile(
  val name: String,
  val mimeType: String,
  val bytes: ByteArray,
)

fun formatStatusLabel(status: String): String = when (status.uppercase()) {
  "OPEN" -> "Received"
  "ASSIGNED" -> "Assigned"
  "IN_PROGRESS" -> "In Progress"
  "MORE_INFO_REQUIRED" -> "More Info Needed"
  "TRANSFERRED" -> "Transferred"
  "ESCALATED" -> "Escalated"
  "RESOLVED" -> "Resolved"
  "UNDER_REVIEW" -> "Under Review"
  "CLOSED" -> "Closed"
  "REOPENED" -> "Reopened"
  "REJECTED" -> "Rejected"
  "SCHEDULED" -> "Scheduled"
  "ADJOURNED" -> "Adjourned"
  "COMPLETED" -> "Completed"
  "CANCELLED" -> "Cancelled"
  "IN_TRANSIT" -> "In Transit"
  "RECEIVED" -> "Received"
  "RETURNED" -> "Returned"
  "DRAFT" -> "Draft"
  "GENERATED" -> "Generated"
  "ISSUED" -> "Issued"
  "OVERDUE" -> "Overdue"
  "COMPLIED" -> "Complied"
  "PARTIALLY_COMPLIED" -> "Partially Complied"
  else -> status.replace('_', ' ').lowercase().replaceFirstChar { it.uppercase() }
}

fun formatShortDate(raw: String?): String {
  if (raw.isNullOrBlank()) return "—"
  return raw.take(16).replace('T', ' ')
}
