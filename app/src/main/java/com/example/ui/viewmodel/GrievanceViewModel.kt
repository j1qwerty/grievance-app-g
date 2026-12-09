package com.example.ui.viewmodel

import android.app.Application
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import com.example.data.local.GrievanceDatabase
import com.example.data.local.SessionPreferences
import com.example.data.model.*
import com.example.data.network.GrievanceApiClient
import com.example.data.network.NetworkMonitor
import com.example.data.repository.GrievanceRepository
import java.io.File
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch

sealed interface AppScreen {
  data object Home : AppScreen
  data object CitizenCases : AppScreen
  data object SubmitGrievance : AppScreen
  data object TrackGrievance : AppScreen
  data object Help : AppScreen
  data object OfficerDashboard : AppScreen
  data object OfficerQueue : AppScreen
  data object OfficerOperations : AppScreen
  data class OperationWorkspace(val moduleId: String) : AppScreen
  data class LegalCaseDetail(val id: String) : AppScreen
  data class NoticeDetail(val id: String) : AppScreen
  data class FileMovementDetail(val id: String) : AppScreen
  data class RepoDocumentDetail(val id: String) : AppScreen
  data class LegalMgmtCaseDetail(val id: String) : AppScreen
  data class ComplianceDetail(val id: String) : AppScreen
  data object HelpdeskIntake : AppScreen
  data class CaseDetail(val id: String, val isInternal: Boolean) : AppScreen
  data object Notifications : AppScreen
  data object Profile : AppScreen
}

data class GrievanceUiState(
  val initialized: Boolean = false,
  val session: SessionState? = null,
  val isOnline: Boolean = true,
  val showingCachedData: Boolean = false,
  val busy: Boolean = false,
  val showAuthSheet: Boolean = false,
  val authDefaultStaff: Boolean = false,
  val backStack: List<AppScreen> = listOf(AppScreen.Home),
  val lookups: AppLookups = AppLookups(),
  val publicDashboard: PublicDashboardModel = PublicDashboardModel(),
  val internalDashboard: InternalDashboardModel = InternalDashboardModel(),
  val cases: List<CaseSummary> = emptyList(),
  val casesNextCursor: String? = null,
  val officerQueueKind: String = "assigned",
  val selectedCase: CaseDetailModel? = null,
  val eligibleAssignees: List<EligibleAssignee> = emptyList(),
  val transferDesignations: List<LookupItem> = emptyList(),
  val transferEligibleAssignees: List<EligibleAssignee> = emptyList(),
  // Operations data
  val causeList: List<CauseListHearing> = emptyList(),
  val legalCases: List<LegalCaseSummary> = emptyList(),
  val selectedLegalCase: LegalCaseDetailModel? = null,
  val notices: List<NoticeSummary> = emptyList(),
  val noticeTemplates: List<NoticeTemplateItem> = emptyList(),
  val selectedNotice: NoticeDetailModel? = null,
  val fileMovements: List<FileMovementSummary> = emptyList(),
  val selectedFileMovement: FileMovementDetailModel? = null,
  val repoDocuments: List<RepoDocumentSummary> = emptyList(),
  val selectedRepoDoc: RepoDocumentDetailModel? = null,
  val legalDashboard: LegalDashboardModel = LegalDashboardModel(),
  val legalAdvisers: List<LegalAdviserModel> = emptyList(),
  val selectedLegalMgmtCase: LegalManagementCaseDetailModel? = null,
  val complianceDashboard: ComplianceDashboardModel = ComplianceDashboardModel(),
  val complianceObligations: List<ComplianceObligationModel> = emptyList(),
  val selectedCompliance: ComplianceDetailModel? = null,
  val reportSummary: ReportSummaryModel = ReportSummaryModel(),
  val misReport: MisReportModel = MisReportModel(),
  val misPeriod: String = "month",
  val reportSchedules: List<ReportScheduleModel> = emptyList(),
  // Draft editing
  val activeDraft: OfflineDraftModel? = null,
) {
  val currentScreen: AppScreen get() = backStack.lastOrNull() ?: AppScreen.Home
  val isInternal: Boolean get() = session?.actorType == ActorType.INTERNAL
  val isPublic: Boolean get() = session?.actorType == ActorType.PUBLIC
}

sealed interface UiEvent {
  data class Message(val text: String) : UiEvent
  data class OpenDownloadedFile(val file: File) : UiEvent
  data class ShareText(val text: String, val title: String = "Share") : UiEvent
}

class GrievanceViewModel(application: Application) : AndroidViewModel(application) {
  private val prefs = SessionPreferences(application)
  private val db = GrievanceDatabase.getInstance(application)
  private val api = GrievanceApiClient(application, prefs)
  private val repo = GrievanceRepository(api, db.dao(), prefs)
  private val networkMonitor = NetworkMonitor(application)

  private val _uiState = MutableStateFlow(GrievanceUiState())
  val uiState: StateFlow<GrievanceUiState> = _uiState.asStateFlow()

  private val _events = MutableSharedFlow<UiEvent>(extraBufferCapacity = 8)
  val events = _events.asSharedFlow()

  val baseUrl: StateFlow<String> = repo.baseUrlFlow.stateIn(
    viewModelScope, SharingStarted.WhileSubscribed(5000), SessionPreferences.DEFAULT_API_BASE_URL
  )
  val themeMode: StateFlow<String> = repo.themeModeFlow.stateIn(
    viewModelScope, SharingStarted.WhileSubscribed(5000), SessionPreferences.THEME_LIGHT
  )
  val lastSyncMs: StateFlow<Long> = repo.lastSyncFlow.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), 0L)
  val cachedCaseCount: StateFlow<Int> = repo.cachedCaseCountFlow.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), 0)
  val cachedPayloadCount: StateFlow<Int> = repo.cachedPayloadCountFlow.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), 0)
  val notifications: StateFlow<List<NotificationModel>> = repo.notificationsFlow.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), emptyList())
  val unreadNotifications: StateFlow<Int> = repo.unreadNotificationCountFlow.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), 0)
  val offlineDrafts: StateFlow<List<OfflineDraftModel>> = repo.offlineDraftsFlow.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), emptyList())

  fun setThemeMode(mode: String) {
    viewModelScope.launch { repo.setThemeMode(mode) }
  }

  fun toggleTheme(currentlyDark: Boolean) {
    setThemeMode(if (currentlyDark) SessionPreferences.THEME_LIGHT else SessionPreferences.THEME_DARK)
  }

  private var wasOffline = false

  init {
    viewModelScope.launch {
      networkMonitor.isOnline.collectLatest { online ->
        _uiState.update { it.copy(isOnline = online) }
        if (online && wasOffline && _uiState.value.initialized) {
          syncAllData(silent = true)
        }
        wasOffline = !online
      }
    }

    viewModelScope.launch {
      val savedSession = repo.initialize()
      val startScreen = if (savedSession?.actorType == ActorType.INTERNAL) AppScreen.OfficerDashboard else AppScreen.Home
      _uiState.update {
        it.copy(
          initialized = true,
          session = savedSession,
          backStack = listOf(startScreen),
        )
      }
      loadLookups(savedSession?.actorType == ActorType.INTERNAL)
      if (savedSession != null) {
        if (networkMonitor.isOnline.value) {
          runCatching { repo.refreshMe(savedSession) }.onSuccess { fresh ->
            _uiState.update { it.copy(session = fresh) }
          }
        }
        syncAllData(silent = true)
      }
    }
  }

  override fun onCleared() {
    networkMonitor.unregister()
    super.onCleared()
  }

  private fun notify(msg: String) {
    _events.tryEmit(UiEvent.Message(msg))
  }

  // ---- NAVIGATION ----
  fun navigateTo(screen: AppScreen, replaceTop: Boolean = false) {
    _uiState.update { state ->
      val nextStack = if (replaceTop && state.backStack.isNotEmpty()) {
        state.backStack.dropLast(1) + screen
      } else {
        state.backStack + screen
      }
      state.copy(backStack = nextStack)
    }
    onScreenEntered(screen)
  }

  fun switchRootTab(screen: AppScreen) {
    _uiState.update { it.copy(backStack = listOf(screen), activeDraft = null) }
    onScreenEntered(screen)
  }

  fun navigateBack(): Boolean {
    val stack = _uiState.value.backStack
    if (stack.size <= 1) return false
    _uiState.update { it.copy(backStack = stack.dropLast(1)) }
    return true
  }

  private fun onScreenEntered(screen: AppScreen) {
    val session = _uiState.value.session
    when (screen) {
      AppScreen.Home -> if (session?.actorType == ActorType.PUBLIC) {
        loadPublicDashboard()
        loadCitizenCases()
      }
      AppScreen.CitizenCases -> if (session?.actorType == ActorType.PUBLIC) loadCitizenCases()
      AppScreen.OfficerDashboard -> if (session?.actorType == ActorType.INTERNAL) loadInternalDashboard()
      AppScreen.OfficerQueue -> if (session?.actorType == ActorType.INTERNAL) loadOfficerCases()
      AppScreen.Notifications -> if (session != null) refreshNotifications()
      is AppScreen.CaseDetail -> loadCaseDetail(screen.id, screen.isInternal)
      is AppScreen.OperationWorkspace -> loadOperationWorkspace(screen.moduleId)
      is AppScreen.LegalCaseDetail -> loadLegalCaseDetail(screen.id)
      is AppScreen.NoticeDetail -> loadNoticeDetail(screen.id)
      is AppScreen.FileMovementDetail -> loadFileMovementDetail(screen.id)
      is AppScreen.RepoDocumentDetail -> loadRepoDocumentDetail(screen.id)
      is AppScreen.LegalMgmtCaseDetail -> loadLegalMgmtCaseDetail(screen.id)
      is AppScreen.ComplianceDetail -> loadComplianceDetail(screen.id)
      else -> Unit
    }
  }

  // ---- AUTH ----
  fun openAuthSheet(staffDefault: Boolean = false) {
    _uiState.update { it.copy(showAuthSheet = true, authDefaultStaff = staffDefault) }
  }

  fun closeAuthSheet() {
    _uiState.update { it.copy(showAuthSheet = false) }
  }

  fun updateServerUrl(url: String) {
    viewModelScope.launch {
      repo.updateBaseUrl(url)
      notify("Server URL updated.")
      loadLookups(_uiState.value.isInternal)
    }
  }

  suspend fun requestCitizenOtp(mobile: String): Result<String?> = runCatching {
    repo.requestCitizenOtp(mobile)
  }

  fun verifyCitizenOtp(mobile: String, otp: String, fullName: String?, email: String?, districtId: String?) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.verifyCitizenOtp(mobile, otp, fullName, email, districtId) }
        .onSuccess { session ->
          _uiState.update {
            it.copy(
              busy = false,
              session = session,
              showAuthSheet = false,
              backStack = listOf(AppScreen.Home),
            )
          }
          notify("Signed in as ${session.user.fullName}")
          syncAllData(silent = true)
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "OTP verification failed.")
        }
    }
  }

  fun loginOfficer(username: String, password: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loginOfficer(username, password) }
        .onSuccess { session ->
          _uiState.update {
            it.copy(
              busy = false,
              session = session,
              showAuthSheet = false,
              backStack = listOf(AppScreen.OfficerDashboard),
            )
          }
          notify("Welcome, ${session.user.fullName}")
          syncAllData(silent = true)
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Officer sign-in failed.")
        }
    }
  }

  suspend fun forgotPassword(usernameOrEmail: String): Result<String?> = runCatching {
    repo.forgotPassword(usernameOrEmail)
  }

  suspend fun resetPassword(usernameOrEmail: String, otp: String, newPassword: String): Result<String> = runCatching {
    repo.resetPassword(usernameOrEmail, otp, newPassword)
  }

  fun logout() {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      repo.logout()
      _uiState.update {
        GrievanceUiState(
          initialized = true,
          isOnline = it.isOnline,
          lookups = it.lookups,
          backStack = listOf(AppScreen.Home),
        )
      }
      loadLookups(false)
      notify("Signed out safely.")
    }
  }

  // ---- SYNC & LOOKUPS ----
  fun syncAllData(silent: Boolean = false) {
    val session = _uiState.value.session
    viewModelScope.launch {
      if (!silent) _uiState.update { it.copy(busy = true) }
      loadLookups(session?.actorType == ActorType.INTERNAL)
      if (session?.actorType == ActorType.PUBLIC) {
        loadPublicDashboard()
        loadCitizenCases()
        refreshNotifications()
      } else if (session?.actorType == ActorType.INTERNAL) {
        loadInternalDashboard()
        loadOfficerCases()
        refreshNotifications()
      }
      if (!silent) {
        _uiState.update { it.copy(busy = false) }
        notify(if (_uiState.value.isOnline) "Data synced with server." else "Offline — showing locally cached data.")
      }
    }
  }

  fun loadLookups(isInternal: Boolean) {
    viewModelScope.launch {
      runCatching { repo.loadLookups(isInternal) }
        .onSuccess { res ->
          _uiState.update { it.copy(lookups = res.data, showingCachedData = it.showingCachedData || res.fromCache) }
        }
        .onFailure {
          if (isInternal) {
            runCatching { repo.loadLookups(false) }.onSuccess { res ->
              _uiState.update { it.copy(lookups = res.data) }
            }
          }
        }
    }
  }

  // ---- CITIZEN DASHBOARD, CASES & TRACKING ----
  fun loadPublicDashboard() {
    viewModelScope.launch {
      runCatching { repo.loadPublicDashboard() }
        .onSuccess { res ->
          _uiState.update { it.copy(publicDashboard = res.data, showingCachedData = res.fromCache) }
        }
    }
  }

  fun loadCitizenCases(search: String = "") {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadCitizenCases(search) }
        .onSuccess { res ->
          _uiState.update {
            it.copy(busy = false, cases = res.items, casesNextCursor = null, showingCachedData = res.fromCache)
          }
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Unable to load grievances.")
        }
    }
  }

  fun trackPublicGrievance(referenceNo: String, mobile: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.trackPublicGrievance(referenceNo, mobile) }
        .onSuccess { res ->
          _uiState.update {
            it.copy(
              busy = false,
              selectedCase = res.data,
              showingCachedData = res.fromCache,
              backStack = it.backStack + AppScreen.CaseDetail(res.data.id, isInternal = false),
            )
          }
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "No matching grievance found.")
        }
    }
  }

  fun openSubmitWithDraft(draft: OfflineDraftModel?) {
    _uiState.update { it.copy(activeDraft = draft) }
    navigateTo(AppScreen.SubmitGrievance)
  }

  fun saveOfflineDraft(draft: OfflineDraftModel) {
    viewModelScope.launch {
      repo.saveOfflineDraft(draft)
      notify("Draft saved offline. You can submit it once connected.")
      navigateBack()
    }
  }

  fun deleteOfflineDraft(id: Long) {
    viewModelScope.launch {
      repo.deleteOfflineDraft(id)
      notify("Draft removed.")
    }
  }

  fun submitDraftDirectly(draft: OfflineDraftModel) {
    submitCitizenGrievance(
      requesterName = draft.requesterName,
      requesterMobile = draft.requesterMobile,
      requesterEmail = draft.requesterEmail,
      requesterAddress = draft.requesterAddress,
      jurisdictionId = draft.jurisdictionId,
      categoryId = draft.categoryId,
      priorityId = draft.priorityId,
      title = draft.title,
      description = draft.description,
      incidentDate = draft.incidentDate,
      location = draft.location,
      attachments = emptyList(),
      draftIdToDelete = draft.id,
    )
  }

  fun submitCitizenGrievance(
    requesterName: String,
    requesterMobile: String,
    requesterEmail: String,
    requesterAddress: String,
    jurisdictionId: String,
    categoryId: String,
    priorityId: String,
    title: String,
    description: String,
    incidentDate: String,
    location: String,
    attachments: List<SelectedFile>,
    draftIdToDelete: Long? = null,
  ) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching {
        repo.submitCitizenGrievance(
          requesterName, requesterMobile, requesterEmail, requesterAddress,
          jurisdictionId, categoryId, priorityId, title, description, incidentDate, location, attachments,
        )
      }.onSuccess { (detail, uploadFailed) ->
        if (draftIdToDelete != null && draftIdToDelete > 0L) {
          repo.deleteOfflineDraft(draftIdToDelete)
        }
        _uiState.update {
          it.copy(
            busy = false,
            selectedCase = detail,
            activeDraft = null,
            backStack = it.backStack.dropLast(1) + AppScreen.CaseDetail(detail.id, isInternal = false),
          )
        }
        loadCitizenCases()
        loadPublicDashboard()
        notify(
          if (uploadFailed) "Submitted (${detail.referenceNo}), but an attachment could not be uploaded."
          else "Grievance submitted: ${detail.referenceNo}"
        )
      }.onFailure { e ->
        _uiState.update { it.copy(busy = false) }
        notify(e.message ?: "Could not submit grievance. You can save it as an offline draft.")
      }
    }
  }

  fun updateCitizenGrievance(id: String, title: String, description: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.updateCitizenGrievance(id, title, description) }
        .onSuccess { updated ->
          _uiState.update { it.copy(busy = false, selectedCase = updated) }
          notify("Grievance details updated.")
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Update failed.")
        }
    }
  }

  fun acknowledgeCitizenCase(id: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.acknowledgeCitizenCase(id) }
        .onSuccess { updated ->
          _uiState.update { it.copy(busy = false, selectedCase = updated) }
          notify("Latest update acknowledged.")
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Could not acknowledge update.")
        }
    }
  }

  fun reopenCitizenGrievance(id: String, reason: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.reopenCitizenGrievance(id, reason) }
        .onSuccess { updated ->
          _uiState.update { it.copy(busy = false, selectedCase = updated) }
          loadCitizenCases()
          notify("Grievance reopened.")
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Could not reopen grievance.")
        }
    }
  }

  fun uploadCitizenDocument(id: String, file: SelectedFile) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.uploadCitizenDocument(id, "SUPPORTING", file) }
        .onSuccess { updated ->
          _uiState.update { it.copy(busy = false, selectedCase = updated) }
          notify("Supporting document uploaded and scanned.")
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Document upload failed.")
        }
    }
  }

  fun downloadCaseDocument(caseId: String, docId: String, fileName: String, isInternal: Boolean) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.downloadCaseDocument(caseId, docId, fileName, isInternal) }
        .onSuccess { file ->
          _uiState.update { it.copy(busy = false) }
          _events.tryEmit(UiEvent.OpenDownloadedFile(file))
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Could not download document.")
        }
    }
  }

  // ---- OFFICER DASHBOARD, QUEUES & CASE DETAIL ----
  fun loadInternalDashboard() {
    viewModelScope.launch {
      runCatching { repo.loadInternalDashboard() }
        .onSuccess { res ->
          _uiState.update { it.copy(internalDashboard = res.data, showingCachedData = res.fromCache) }
        }
    }
  }

  fun selectOfficerQueue(queueKind: String) {
    _uiState.update { it.copy(officerQueueKind = queueKind) }
    loadOfficerCases(queueKind = queueKind)
  }

  fun loadOfficerCases(
    queueKind: String = _uiState.value.officerQueueKind,
    search: String = "",
    status: String = "",
    appendCursor: String? = null,
  ) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadOfficerCases(queueKind, search, status, appendCursor) }
        .onSuccess { res ->
          _uiState.update { state ->
            val merged = if (appendCursor != null) state.cases + res.items else res.items
            state.copy(
              busy = false,
              cases = merged,
              casesNextCursor = res.nextCursor,
              showingCachedData = res.fromCache,
            )
          }
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Unable to load work queue.")
        }
    }
  }

  fun loadCaseDetail(id: String, isInternal: Boolean) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadCaseDetail(id, isInternal) }
        .onSuccess { res ->
          _uiState.update { it.copy(busy = false, selectedCase = res.data, showingCachedData = res.fromCache) }
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Unable to open case details.")
        }
    }
  }

  fun loadEligibleAssignees(jurisdictionId: String) {
    viewModelScope.launch {
      runCatching { repo.getEligibleAssignees(jurisdictionId) }
        .onSuccess { list -> _uiState.update { it.copy(eligibleAssignees = list) } }
    }
  }

  fun loadTransferDesignations(caseId: String) {
    viewModelScope.launch {
      runCatching { repo.getTransferRequestDesignations(caseId) }
        .onSuccess { list -> _uiState.update { it.copy(transferDesignations = list) } }
    }
  }

  fun loadTransferEligibleAssignees(caseId: String, requestId: String) {
    viewModelScope.launch {
      runCatching { repo.getTransferEligibleAssignees(caseId, requestId) }
        .onSuccess { list -> _uiState.update { it.copy(transferEligibleAssignees = list) } }
    }
  }

  private fun runOfficerCaseAction(successMsg: String, block: suspend () -> CaseDetailModel) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { block() }
        .onSuccess { updated ->
          _uiState.update { it.copy(busy = false, selectedCase = updated) }
          notify(successMsg)
          loadOfficerCases()
          loadInternalDashboard()
        }
        .onFailure { e ->
          _uiState.update { it.copy(busy = false) }
          notify(e.message ?: "Action could not be completed.")
        }
    }
  }

  fun assignCase(caseId: String, assigneeId: String, remarks: String) =
    runOfficerCaseAction("Case assigned successfully.") { repo.assignCase(caseId, assigneeId, remarks) }

  fun updateCaseStatus(caseId: String, status: String, internalMsg: String, publicMsg: String) =
    runOfficerCaseAction("Case status updated.") { repo.updateCaseStatus(caseId, status, internalMsg, publicMsg) }

  fun addCaseRemark(caseId: String, type: String, message: String) =
    runOfficerCaseAction("Remark recorded.") { repo.addCaseRemark(caseId, type, message) }

  fun requestTransfer(caseId: String, jurId: String, catId: String, desigId: String?, reason: String) =
    runOfficerCaseAction("Transfer request submitted.") { repo.requestTransfer(caseId, jurId, catId, desigId, reason) }

  fun decideTransferRequest(caseId: String, reqId: String, decision: String, assigneeId: String?, reason: String, publicMsg: String) =
    runOfficerCaseAction("Transfer decision recorded.") { repo.decideTransferRequest(caseId, reqId, decision, assigneeId, reason, publicMsg) }

  fun directTransfer(caseId: String, jurId: String, catId: String, assigneeId: String?, reason: String, publicMsg: String) =
    runOfficerCaseAction("Case transferred successfully.") { repo.directTransfer(caseId, jurId, catId, assigneeId, reason, publicMsg) }

  fun escalateCase(caseId: String, targetUserId: String?, reason: String, publicMsg: String) =
    runOfficerCaseAction("Case escalated.") { repo.escalateCase(caseId, targetUserId, reason, publicMsg) }

  fun resolveCase(caseId: String, summary: String, publicMsg: String, sendForReview: Boolean) =
    runOfficerCaseAction(if (sendForReview) "Resolution sent for review." else "Case resolved.") {
      repo.resolveCase(caseId, summary, publicMsg, sendForReview)
    }

  fun reviewCase(caseId: String, decision: String, remarks: String, publicMsg: String) =
    runOfficerCaseAction("Resolution review recorded.") { repo.reviewCase(caseId, decision, remarks, publicMsg) }

  fun closeCase(caseId: String, summary: String, publicMsg: String) =
    runOfficerCaseAction("Case closed.") { repo.closeCase(caseId, summary, publicMsg) }

  fun acknowledgeOfficerCitizenUpdate(caseId: String) =
    runOfficerCaseAction("Citizen update acknowledged.") { repo.acknowledgeOfficerCitizenUpdate(caseId) }

  fun uploadOfficerDocument(caseId: String, visibility: String, docType: String, file: SelectedFile) =
    runOfficerCaseAction("Document uploaded.") { repo.uploadOfficerDocument(caseId, visibility, docType, file) }

  fun createHelpdeskGrievance(
    name: String, mobile: String, email: String, address: String,
    jurId: String, catId: String, priId: String, title: String,
    desc: String, incidentDate: String, location: String,
  ) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching {
        repo.createHelpdeskGrievance(name, mobile, email, address, jurId, catId, priId, title, desc, incidentDate, location)
      }.onSuccess { detail ->
        _uiState.update {
          it.copy(
            busy = false,
            selectedCase = detail,
            backStack = it.backStack.dropLast(1) + AppScreen.CaseDetail(detail.id, isInternal = true),
          )
        }
        notify("Helpdesk grievance registered: ${detail.referenceNo}")
        loadOfficerCases()
      }.onFailure { e ->
        _uiState.update { it.copy(busy = false) }
        notify(e.message ?: "Helpdesk registration failed.")
      }
    }
  }

  // ---- OPERATIONS MODULES ----
  fun loadOperationWorkspace(moduleId: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      when (moduleId) {
        "hearings" -> {
          val h = runCatching { repo.loadCauseList() }.getOrNull()
          val c = runCatching { repo.loadLegalCases() }.getOrNull()
          _uiState.update {
            it.copy(
              busy = false,
              causeList = h?.data ?: it.causeList,
              legalCases = c?.data ?: it.legalCases,
              showingCachedData = (h?.fromCache == true) || (c?.fromCache == true),
            )
          }
        }
        "notices" -> {
          val n = runCatching { repo.loadNotices() }.getOrNull()
          val t = repo.loadNoticeTemplates()
          _uiState.update {
            it.copy(
              busy = false,
              notices = n?.data ?: it.notices,
              noticeTemplates = t,
              showingCachedData = n?.fromCache == true,
            )
          }
        }
        "movements" -> {
          runCatching { repo.loadFileMovements() }
            .onSuccess { res -> _uiState.update { it.copy(busy = false, fileMovements = res.data, showingCachedData = res.fromCache) } }
            .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not load file movements.") }
        }
        "repository" -> {
          runCatching { repo.loadRepoDocuments() }
            .onSuccess { res -> _uiState.update { it.copy(busy = false, repoDocuments = res.data, showingCachedData = res.fromCache) } }
            .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not load documents.") }
        }
        "legal" -> {
          val d = runCatching { repo.loadLegalDashboard() }.getOrNull()
          val a = runCatching { repo.loadLegalAdvisers() }.getOrNull()
          _uiState.update {
            it.copy(
              busy = false,
              legalDashboard = d?.data ?: it.legalDashboard,
              legalAdvisers = a?.data ?: it.legalAdvisers,
              showingCachedData = (d?.fromCache == true) || (a?.fromCache == true),
            )
          }
        }
        "compliance" -> {
          val d = runCatching { repo.loadComplianceDashboard() }.getOrNull()
          val o = runCatching { repo.loadComplianceObligations() }.getOrNull()
          _uiState.update {
            it.copy(
              busy = false,
              complianceDashboard = d?.data ?: it.complianceDashboard,
              complianceObligations = o?.data ?: it.complianceObligations,
              showingCachedData = (d?.fromCache == true) || (o?.fromCache == true),
            )
          }
        }
        "reports" -> {
          val s = runCatching { repo.loadReportSummary() }.getOrNull()
          val m = runCatching { repo.loadMisReport(_uiState.value.misPeriod) }.getOrNull()
          val sc = runCatching { repo.loadReportSchedules() }.getOrNull()
          _uiState.update {
            it.copy(
              busy = false,
              reportSummary = s?.data ?: it.reportSummary,
              misReport = m?.data ?: it.misReport,
              reportSchedules = sc?.data ?: it.reportSchedules,
              showingCachedData = (s?.fromCache == true) || (m?.fromCache == true),
            )
          }
        }
        else -> _uiState.update { it.copy(busy = false) }
      }
    }
  }

  // Case Management & Hearings actions
  fun loadLegalCaseDetail(id: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadLegalCaseDetail(id) }
        .onSuccess { res -> _uiState.update { it.copy(busy = false, selectedLegalCase = res.data, showingCachedData = res.fromCache) } }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Unable to open legal case.") }
    }
  }

  fun createLegalCase(title: String, type: String, jurId: String, desc: String, court: String, pet: String, resp: String, mobile: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.createLegalCase(title, type, jurId, desc, court, pet, resp, mobile) }
        .onSuccess { detail ->
          _uiState.update { it.copy(busy = false, selectedLegalCase = detail) }
          notify("Legal case ${detail.caseNumber} created.")
          loadOperationWorkspace("hearings")
        }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Failed to create case.") }
    }
  }

  fun updateLegalCase(caseId: String, title: String, court: String, pet: String, resp: String, status: String, desc: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.updateLegalCase(caseId, title, court, pet, resp, status, desc) }
        .onSuccess { detail -> _uiState.update { it.copy(busy = false, selectedLegalCase = detail) }; notify("Legal case updated.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Update failed.") }
    }
  }

  fun scheduleHearing(caseId: String, title: String, scheduledAt: String, mode: String, venue: String, link: String, agenda: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.scheduleHearing(caseId, title, scheduledAt, mode, venue, link, agenda) }
        .onSuccess { detail -> _uiState.update { it.copy(busy = false, selectedLegalCase = detail) }; notify("Hearing scheduled.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not schedule hearing.") }
    }
  }

  fun updateHearingStatus(caseId: String, hearingId: String, status: String, summary: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.updateHearingStatus(caseId, hearingId, status, summary) }
        .onSuccess { detail -> _uiState.update { it.copy(busy = false, selectedLegalCase = detail) }; notify("Hearing updated.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Update failed.") }
    }
  }

  fun addHearingProceeding(caseId: String, hearingId: String, note: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.addHearingProceeding(caseId, hearingId, note) }
        .onSuccess { detail -> _uiState.update { it.copy(busy = false, selectedLegalCase = detail) }; notify("Proceeding recorded.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not add proceeding.") }
    }
  }

  fun recordCaseOrder(caseId: String, orderType: String, orderDate: String, title: String, summary: String, orderNo: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.recordCaseOrder(caseId, orderType, orderDate, title, summary, orderNo) }
        .onSuccess { detail -> _uiState.update { it.copy(busy = false, selectedLegalCase = detail) }; notify("Case order recorded.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not record order.") }
    }
  }

  fun shareHearingWhatsApp(caseId: String, hearingId: String, mobile: String?) {
    viewModelScope.launch {
      runCatching { repo.buildHearingWhatsAppText(caseId, hearingId, mobile) }
        .onSuccess { text -> _events.tryEmit(UiEvent.ShareText(text, "Hearing Invite")) }
        .onFailure { e -> notify(e.message ?: "Could not prepare hearing invite.") }
    }
  }

  // Notice actions
  fun loadNoticeDetail(id: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadNoticeDetail(id) }
        .onSuccess { res -> _uiState.update { it.copy(busy = false, selectedNotice = res.data, showingCachedData = res.fromCache) } }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not load notice.") }
    }
  }

  fun createNotice(type: String, jurId: String, subject: String, body: String, recipientName: String, mobile: String, email: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.createNotice(type, jurId, subject, body, recipientName, mobile, email) }
        .onSuccess { detail ->
          _uiState.update { it.copy(busy = false, selectedNotice = detail) }
          notify("Notice created.")
          loadOperationWorkspace("notices")
        }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Failed to create notice.") }
    }
  }

  fun updateNotice(id: String, subject: String, body: String) = runNoticeAction("Notice updated.") { repo.updateNotice(id, subject, body) }
  fun generateNotice(id: String) = runNoticeAction("Notice generated.") { repo.generateNotice(id) }
  fun issueNotice(id: String) = runNoticeAction("Notice issued.") { repo.issueNotice(id) }
  fun cancelNotice(id: String, reason: String) = runNoticeAction("Notice cancelled.") { repo.cancelNotice(id, reason) }
  fun logNoticeDelivery(noticeId: String, recipientId: String, channel: String, status: String) =
    runNoticeAction("Delivery logged.") { repo.logNoticeDelivery(noticeId, recipientId, channel, status) }

  fun remindNotice(id: String) {
    viewModelScope.launch {
      runCatching { repo.remindNotice(id) }
        .onSuccess { notify(it) }
        .onFailure { notify(it.message ?: "Could not send reminder.") }
    }
  }

  private fun runNoticeAction(msg: String, block: suspend () -> NoticeDetailModel) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { block() }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedNotice = d) }; notify(msg) }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Notice action failed.") }
    }
  }

  // File Movement actions
  fun loadFileMovementDetail(id: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadFileMovementDetail(id) }
        .onSuccess { res -> _uiState.update { it.copy(busy = false, selectedFileMovement = res.data, showingCachedData = res.fromCache) } }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not load file movement.") }
    }
  }

  fun dispatchFileMovement(ref: String, fromSec: String, toSec: String, purpose: String, remarks: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.dispatchFileMovement(ref, fromSec, toSec, purpose, remarks) }
        .onSuccess { detail ->
          _uiState.update { it.copy(busy = false, selectedFileMovement = detail) }
          notify("Physical file dispatched.")
          loadOperationWorkspace("movements")
        }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Dispatch failed.") }
    }
  }

  fun receiveFileMovement(id: String, remarks: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.receiveFileMovement(id, remarks) }
        .onSuccess { detail -> _uiState.update { it.copy(busy = false, selectedFileMovement = detail) }; notify("File receipt recorded.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not record receipt.") }
    }
  }

  fun returnFileMovement(id: String, remarks: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.returnFileMovement(id, remarks) }
        .onSuccess { detail -> _uiState.update { it.copy(busy = false, selectedFileMovement = detail) }; notify("File returned.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not return file.") }
    }
  }

  // Document Repository actions
  fun loadRepoDocumentDetail(id: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadRepoDocumentDetail(id) }
        .onSuccess { res -> _uiState.update { it.copy(busy = false, selectedRepoDoc = res.data, showingCachedData = res.fromCache) } }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not load document details.") }
    }
  }

  fun uploadRepoDocument(title: String, category: String, visibility: String, jurId: String, file: SelectedFile) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.uploadRepoDocument(title, category, visibility, jurId, file) }
        .onSuccess { _uiState.update { it.copy(busy = false) }; notify("Document uploaded to repository."); loadOperationWorkspace("repository") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Upload failed.") }
    }
  }

  fun addRepoDocumentVersion(id: String, file: SelectedFile) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.addRepoDocumentVersion(id, file) }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedRepoDoc = d) }; notify("New document version uploaded.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Version upload failed.") }
    }
  }

  fun downloadRepoDocument(id: String, fileName: String, version: Int? = null) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.downloadRepoDocument(id, fileName, version) }
        .onSuccess { f -> _uiState.update { it.copy(busy = false) }; _events.tryEmit(UiEvent.OpenDownloadedFile(f)) }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Download failed.") }
    }
  }

  // Legal Management actions
  fun loadLegalMgmtCaseDetail(id: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadLegalMgmtCaseDetail(id) }
        .onSuccess { res -> _uiState.update { it.copy(busy = false, selectedLegalMgmtCase = res.data, showingCachedData = res.fromCache) } }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not load legal management case.") }
    }
  }

  fun assignLegalAdviser(caseId: String, adviserId: String, notes: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.assignLegalAdviser(caseId, adviserId, notes) }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedLegalMgmtCase = d) }; notify("Adviser assigned.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Assignment failed.") }
    }
  }

  fun submitLegalOpinion(caseId: String, subject: String, opinionText: String, recommendation: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.submitLegalOpinion(caseId, subject, opinionText, recommendation) }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedLegalMgmtCase = d) }; notify("Legal opinion submitted.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not submit opinion.") }
    }
  }

  fun createLegalAdviser(name: String, type: String, enrollment: String, spec: String, mobile: String, email: String, jurId: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.createLegalAdviser(name, type, enrollment, spec, mobile, email, jurId) }
        .onSuccess { _uiState.update { it.copy(busy = false) }; notify("Legal adviser registered."); loadOperationWorkspace("legal") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not add adviser.") }
    }
  }

  fun addLegalProgress(caseId: String, assignmentId: String, progress: Int, note: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.addLegalProgress(caseId, assignmentId, progress, note) }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedLegalMgmtCase = d) }; notify("Progress updated.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Update failed.") }
    }
  }

  fun createLegalAction(caseId: String, actionType: String, title: String, desc: String, dueDate: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.createLegalAction(caseId, actionType, title, desc, dueDate) }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedLegalMgmtCase = d) }; notify("Legal action added.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not add legal action.") }
    }
  }

  fun updateLegalAction(caseId: String, actionId: String, status: String, progress: Int) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.updateLegalAction(caseId, actionId, status, progress) }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedLegalMgmtCase = d) }; notify("Legal action updated.") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Update failed.") }
    }
  }

  // Compliance actions
  fun loadComplianceDetail(id: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.loadComplianceDetail(id) }
        .onSuccess { res -> _uiState.update { it.copy(busy = false, selectedCompliance = res.data, showingCachedData = res.fromCache) } }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not load obligation.") }
    }
  }

  fun submitComplianceAtr(id: String, result: String, text: String) =
    runComplianceAction("Action Taken Report submitted.") { repo.submitComplianceAtr(id, result, text) }

  fun reviewComplianceAtr(obId: String, atrId: String, status: String, note: String) =
    runComplianceAction("ATR review saved.") { repo.reviewComplianceAtr(obId, atrId, status, note) }

  fun escalateCompliance(id: String, reason: String) =
    runComplianceAction("Compliance obligation escalated.") { repo.escalateCompliance(id, reason) }

  fun reviewContempt(id: String, status: String, reason: String) =
    runComplianceAction("Contempt review recorded.") { repo.reviewContempt(id, status, reason) }

  fun closeCompliance(id: String, note: String) =
    runComplianceAction("Compliance obligation closed.") { repo.closeCompliance(id, note) }

  private fun runComplianceAction(msg: String, block: suspend () -> ComplianceDetailModel) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { block() }
        .onSuccess { d -> _uiState.update { it.copy(busy = false, selectedCompliance = d) }; notify(msg) }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Compliance action failed.") }
    }
  }

  // Reports & MIS
  fun selectMisPeriod(period: String) {
    _uiState.update { it.copy(misPeriod = period) }
    viewModelScope.launch {
      runCatching { repo.loadMisReport(period) }
        .onSuccess { res -> _uiState.update { it.copy(misReport = res.data, showingCachedData = res.fromCache) } }
    }
  }

  fun exportReport(isMis: Boolean, format: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.exportReport(isMis, format, _uiState.value.misPeriod) }
        .onSuccess { file -> _uiState.update { it.copy(busy = false) }; _events.tryEmit(UiEvent.OpenDownloadedFile(file)) }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Report export failed.") }
    }
  }

  fun createComplianceObligation(legalCaseId: String, title: String, desc: String, party: String, dueDate: String, priority: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.createComplianceObligation(legalCaseId, title, desc, party, dueDate, priority) }
        .onSuccess { _uiState.update { it.copy(busy = false) }; notify("Compliance obligation created."); loadOperationWorkspace("compliance") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Creation failed.") }
    }
  }

  fun createReportSchedule(name: String, reportType: String, format: String, frequency: String, emails: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.createReportSchedule(name, reportType, format, frequency, emails) }
        .onSuccess { _uiState.update { it.copy(busy = false) }; notify("Report schedule created."); loadOperationWorkspace("reports") }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Could not create schedule.") }
    }
  }

  fun toggleReportSchedule(id: String, active: Boolean) {
    viewModelScope.launch {
      runCatching { repo.toggleReportSchedule(id, active) }
        .onSuccess { notify(if (active) "Schedule enabled." else "Schedule paused."); loadOperationWorkspace("reports") }
        .onFailure { notify(it.message ?: "Could not update schedule.") }
    }
  }

  fun runReportSchedule(id: String) {
    viewModelScope.launch {
      runCatching { repo.runReportSchedule(id) }
        .onSuccess { notify(it) }
        .onFailure { notify(it.message ?: "Schedule trigger failed.") }
    }
  }

  // ---- NOTIFICATIONS ----
  fun refreshNotifications(channel: String? = null) {
    viewModelScope.launch {
      repo.refreshNotifications(channel)
    }
  }

  fun markNotificationRead(id: String, grievanceId: String?) {
    viewModelScope.launch {
      repo.markNotificationRead(id)
      if (!grievanceId.isNullOrBlank()) {
        navigateTo(AppScreen.CaseDetail(grievanceId, isInternal = _uiState.value.isInternal))
      }
    }
  }

  fun markAllNotificationsRead() {
    viewModelScope.launch {
      repo.markAllNotificationsRead()
      notify("All notifications marked as read.")
    }
  }

  // ---- PROFILE ----
  fun updateCitizenProfile(fullName: String, email: String, address: String, gender: String?, dob: String?, districtId: String?) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.updateCitizenProfile(fullName, email, address, gender, dob, districtId) }
        .onSuccess { updatedUser ->
          val nextSession = _uiState.value.session?.copy(user = updatedUser)
          if (nextSession != null) {
            prefs.saveSession(nextSession)
            _uiState.update { it.copy(busy = false, session = nextSession) }
          } else _uiState.update { it.copy(busy = false) }
          notify("Profile updated.")
        }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Profile update failed.") }
    }
  }

  suspend fun requestEmailVerification(email: String): Result<String?> = runCatching {
    repo.requestEmailVerification(email)
  }

  fun verifyEmail(email: String, otp: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.verifyEmail(email, otp) }
        .onSuccess { msg ->
          val cur = _uiState.value.session
          if (cur != null) {
            runCatching { repo.refreshMe(cur) }.onSuccess { fresh -> _uiState.update { it.copy(session = fresh) } }
          }
          _uiState.update { it.copy(busy = false) }
          notify(msg)
        }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Email verification failed.") }
    }
  }

  fun updateOfficerProfile(fullName: String, email: String, phone: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.updateOfficerProfile(fullName, email, phone) }
        .onSuccess { updatedUser ->
          val nextSession = _uiState.value.session?.copy(user = updatedUser)
          if (nextSession != null) {
            prefs.saveSession(nextSession)
            _uiState.update { it.copy(busy = false, session = nextSession) }
          } else _uiState.update { it.copy(busy = false) }
          notify("Officer profile saved.")
        }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Profile update failed.") }
    }
  }

  fun changeOfficerPassword(currentPassword: String, newPassword: String) {
    viewModelScope.launch {
      _uiState.update { it.copy(busy = true) }
      runCatching { repo.changeOfficerPassword(currentPassword, newPassword) }
        .onSuccess { msg -> _uiState.update { it.copy(busy = false) }; notify(msg) }
        .onFailure { e -> _uiState.update { it.copy(busy = false) }; notify(e.message ?: "Password change failed.") }
    }
  }
}
