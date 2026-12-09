package com.example.data.repository

import com.example.data.local.CachedCaseEntity
import com.example.data.local.CachedNotificationEntity
import com.example.data.local.CachedPayloadEntity
import com.example.data.local.GrievanceDao
import com.example.data.local.OfflineDraftEntity
import com.example.data.local.SessionPreferences
import com.example.data.model.*
import com.example.data.model.JsonParsers.boolVal
import com.example.data.model.JsonParsers.str
import com.example.data.model.JsonParsers.strOrNull
import com.example.data.model.JsonParsers.toObjectList
import com.example.data.model.JsonParsers.toStringList
import com.example.data.network.ApiException
import com.example.data.network.GrievanceApiClient
import java.io.File
import java.net.URLEncoder
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map
import org.json.JSONArray
import org.json.JSONObject

data class CachedResult<T>(
  val data: T,
  val fromCache: Boolean,
  val cachedAt: Long? = null,
)

data class CasesPageResult(
  val items: List<CaseSummary>,
  val nextCursor: String?,
  val fromCache: Boolean,
)

class GrievanceRepository(
  private val api: GrievanceApiClient,
  private val dao: GrievanceDao,
  private val prefs: SessionPreferences,
) {

  val baseUrlFlow: Flow<String> = prefs.baseUrlFlow
  val lastSyncFlow: Flow<Long> = prefs.lastSyncFlow
  val themeModeFlow: Flow<String> = prefs.themeModeFlow
  val cachedCaseCountFlow: Flow<Int> = dao.observeCachedCaseCount()
  val cachedPayloadCountFlow: Flow<Int> = dao.observeCachedPayloadCount()
  val unreadNotificationCountFlow: Flow<Int> = dao.observeUnreadNotificationCount()

  suspend fun setThemeMode(mode: String) = prefs.setThemeMode(mode)

  val notificationsFlow: Flow<List<NotificationModel>> = dao.observeNotifications().map { list ->
    list.map {
      NotificationModel(
        id = it.id,
        eventCode = it.eventCode,
        title = it.title,
        message = it.message,
        channel = it.channel,
        deliveryStatus = it.deliveryStatus,
        readAt = it.readAt,
        createdAt = it.createdAt,
        grievanceId = it.grievanceId,
      )
    }
  }

  val offlineDraftsFlow: Flow<List<OfflineDraftModel>> = dao.observeDrafts().map { list ->
    list.map {
      OfflineDraftModel(
        id = it.id,
        requesterName = it.requesterName,
        requesterMobile = it.requesterMobile,
        requesterEmail = it.requesterEmail,
        requesterAddress = it.requesterAddress,
        jurisdictionId = it.jurisdictionId,
        jurisdictionName = it.jurisdictionName,
        categoryId = it.categoryId,
        categoryName = it.categoryName,
        priorityId = it.priorityId,
        priorityName = it.priorityName,
        title = it.title,
        description = it.description,
        incidentDate = it.incidentDate,
        location = it.location,
        createdAt = it.createdAt,
      )
    }
  }

  fun observeCases(queueKey: String): Flow<List<CaseSummary>> = dao.observeCases(queueKey).map { list ->
    list.map { it.toModel() }
  }

  suspend fun initialize(): SessionState? {
    api.initFromPrefs()
    return prefs.loadSession()
  }

  suspend fun updateBaseUrl(url: String) {
    prefs.setBaseUrl(url)
    api.baseUrl = prefs.getBaseUrl()
  }

  // ---- AUTH ----
  suspend fun requestCitizenOtp(mobile: String): String? {
    val res = api.postObject("/public/auth/request-otp", JSONObject().put("mobile", mobile))
    return (res.data as? JSONObject)?.strOrNull("debugOtp")
  }

  suspend fun verifyCitizenOtp(
    mobile: String,
    otp: String,
    fullName: String? = null,
    email: String? = null,
    districtId: String? = null,
  ): SessionState {
    val body = JSONObject().apply {
      put("mobile", mobile)
      put("otp", otp)
      if (!fullName.isNullOrBlank()) put("fullName", fullName.trim())
      if (!email.isNullOrBlank()) put("email", email.trim())
      if (!districtId.isNullOrBlank()) put("districtId", districtId)
    }
    val res = api.postObject("/public/auth/verify-otp", body)
    val data = res.data as? JSONObject ?: throw ApiException("Invalid OTP verification response.")
    val sessionObj = data.optJSONObject("session") ?: throw ApiException("Missing mobile session.")
    val access = sessionObj.str("accessToken")
    val refresh = sessionObj.str("refreshToken")
    api.setTokens(access, refresh)
    val user = JsonParsers.parseUser(data.optJSONObject("user") ?: JSONObject())
    val session = SessionState(
      actorType = ActorType.PUBLIC,
      user = user,
      accessToken = access,
      refreshToken = refresh,
    )
    prefs.saveSession(session)
    return session
  }

  suspend fun loginOfficer(username: String, password: String): SessionState {
    val body = JSONObject().put("username", username.trim()).put("password", password)
    val res = api.postObject("/auth/login", body)
    val data = res.data as? JSONObject ?: throw ApiException("Invalid login response.")
    val sessionObj = data.optJSONObject("session") ?: throw ApiException("Missing mobile session.")
    val access = sessionObj.str("accessToken")
    val refresh = sessionObj.str("refreshToken")
    api.setTokens(access, refresh)

    val me = api.getObject("/auth/me")
    val user = JsonParsers.parseUser(me.optJSONObject("user") ?: data.optJSONObject("user") ?: JSONObject())
    val roles = me.optJSONArray("roles").toStringList()
    val permissions = me.optJSONArray("permissions").toStringList().toSet()
    val modules = runCatching {
      val m = api.getObject("/system/modules")
      val inner = m.optJSONObject("modules") ?: m
      ModuleFlags(
        legalManagement = inner.boolVal("legalManagement"),
        complianceManagement = inner.boolVal("complianceManagement"),
      )
    }.getOrDefault(ModuleFlags())

    val session = SessionState(
      actorType = ActorType.INTERNAL,
      user = user,
      roles = roles,
      permissions = permissions,
      modules = modules,
      accessToken = access,
      refreshToken = refresh,
    )
    prefs.saveSession(session)
    return session
  }

  suspend fun refreshMe(current: SessionState): SessionState {
    val me = api.getObject("/auth/me")
    val user = JsonParsers.parseUser(me.optJSONObject("user") ?: JSONObject())
    val roles = me.optJSONArray("roles").toStringList()
    val permissions = me.optJSONArray("permissions").toStringList().toSet()
    val modules = if (current.actorType == ActorType.INTERNAL) {
      runCatching {
        val m = api.getObject("/system/modules")
        val inner = m.optJSONObject("modules") ?: m
        ModuleFlags(
          legalManagement = inner.boolVal("legalManagement"),
          complianceManagement = inner.boolVal("complianceManagement"),
        )
      }.getOrDefault(current.modules)
    } else ModuleFlags()
    val updated = current.copy(
      user = user,
      roles = roles,
      permissions = permissions,
      modules = modules,
      accessToken = api.accessToken,
      refreshToken = api.refreshToken,
    )
    prefs.saveSession(updated)
    return updated
  }

  suspend fun forgotPassword(usernameOrEmail: String): String? {
    val res = api.postObject("/auth/forgot-password", JSONObject().put("usernameOrEmail", usernameOrEmail.trim()))
    return (res.data as? JSONObject)?.strOrNull("debugOtp")
  }

  suspend fun resetPassword(usernameOrEmail: String, otp: String, newPassword: String): String {
    val body = JSONObject()
      .put("usernameOrEmail", usernameOrEmail.trim())
      .put("otp", otp.trim())
      .put("newPassword", newPassword)
    return api.postObject("/auth/reset-password", body).message.ifBlank { "Password reset successfully." }
  }

  suspend fun logout() {
    runCatching {
      if (api.refreshToken.isNotBlank()) {
        api.postObject("/auth/logout", JSONObject().put("refreshToken", api.refreshToken))
      }
    }
    api.clearTokens()
    prefs.clearSession()
    dao.clearAllCases()
    dao.clearNotifications()
    dao.clearPrivatePayloads()
  }

  // ---- LOOKUPS (Offline-first) ----
  suspend fun loadLookups(isInternal: Boolean): CachedResult<AppLookups> {
    val cacheKey = if (isInternal) "lookups_internal" else "lookups_public"
    val path = if (isInternal) "/lookups/internal" else "/lookups/public"
    return fetchOrCache(cacheKey, { api.getObject(path).toString() }) {
      JsonParsers.parseLookups(JSONObject(it))
    }
  }

  // ---- DASHBOARDS (Offline-first) ----
  suspend fun loadPublicDashboard(): CachedResult<PublicDashboardModel> =
    fetchOrCache("dashboard_public", { api.getObject("/dashboard/public").toString() }) {
      JsonParsers.parsePublicDashboard(JSONObject(it))
    }

  suspend fun loadInternalDashboard(): CachedResult<InternalDashboardModel> =
    fetchOrCache("dashboard_internal", { api.getObject("/dashboard/internal").toString() }) {
      JsonParsers.parseInternalDashboard(JSONObject(it))
    }

  // ---- CASES LIST (Offline-first) ----
  suspend fun loadCitizenCases(search: String = ""): CasesPageResult {
    val queueKey = "public"
    val path = api.pathWithQuery("/public/grievances", mapOf("page" to "1", "pageSize" to "50", "search" to search.ifBlank { null }))
    return try {
      val obj = api.getObject(path)
      val items = obj.optJSONArray("items").toObjectList().map(JsonParsers::parseCaseSummary)
      if (search.isBlank()) {
        dao.replaceCasesForQueue(queueKey, items.mapIndexed { idx, c -> c.toEntity(queueKey, idx) })
        prefs.recordSyncTimestamp()
      }
      CasesPageResult(items = items, nextCursor = null, fromCache = false)
    } catch (e: ApiException) {
      val cached = dao.getCases(queueKey).map { it.toModel() }
      if (cached.isNotEmpty() || e.isNetworkError) {
        val filtered = if (search.isBlank()) cached else cached.filter {
          it.referenceNo.contains(search, true) || it.title.contains(search, true)
        }
        CasesPageResult(items = filtered, nextCursor = null, fromCache = true)
      } else throw e
    }
  }

  suspend fun loadOfficerCases(
    queueKind: String,
    search: String = "",
    status: String = "",
    cursor: String? = null,
  ): CasesPageResult {
    val queueKey = "officer_$queueKind"
    val basePath = if (queueKind == "all") "/cases" else "/cases/$queueKind"
    val path = api.pathWithQuery(
      basePath,
      mapOf(
        "pageSize" to "25",
        "search" to search.ifBlank { null },
        "status" to status.ifBlank { null },
        "cursor" to cursor,
      ),
    )
    return try {
      val obj = api.getObject(path)
      val items = obj.optJSONArray("items").toObjectList().map(JsonParsers::parseCaseSummary)
      val nextCursor = obj.strOrNull("nextCursor")
      if (cursor == null && search.isBlank() && status.isBlank()) {
        dao.replaceCasesForQueue(queueKey, items.mapIndexed { idx, c -> c.toEntity(queueKey, idx) })
        prefs.recordSyncTimestamp()
      }
      CasesPageResult(items = items, nextCursor = nextCursor, fromCache = false)
    } catch (e: ApiException) {
      if (cursor == null) {
        val cached = dao.getCases(queueKey).map { it.toModel() }
        if (cached.isNotEmpty() || e.isNetworkError) {
          val filtered = cached.filter { c ->
            (status.isBlank() || c.status.equals(status, true)) &&
              (search.isBlank() || c.referenceNo.contains(search, true) || c.title.contains(search, true) ||
                (c.requesterName?.contains(search, true) == true))
          }
          return CasesPageResult(items = filtered, nextCursor = null, fromCache = true)
        }
      }
      throw e
    }
  }

  // ---- CASE DETAIL & TRACK (Offline-first) ----
  suspend fun loadCaseDetail(id: String, isInternal: Boolean): CachedResult<CaseDetailModel> {
    val cacheKey = "case_detail_${if (isInternal) "int" else "pub"}_$id"
    val path = if (isInternal) "/cases/$id" else "/public/grievances/$id"
    return fetchOrCache(cacheKey, { api.getObject(path).toString() }) {
      JsonParsers.parseCaseDetail(JSONObject(it))
    }
  }

  suspend fun trackPublicGrievance(referenceNo: String, mobile: String): CachedResult<CaseDetailModel> {
    val encodedRef = URLEncoder.encode(referenceNo.trim(), "UTF-8")
    val encodedMobile = URLEncoder.encode(mobile.trim(), "UTF-8")
    val cacheKey = "track_${referenceNo.trim().uppercase()}_${mobile.trim()}"
    return fetchOrCache(cacheKey, { api.getObject("/public/track/$encodedRef?mobile=$encodedMobile").toString() }) {
      JsonParsers.parseCaseDetail(JSONObject(it))
    }
  }

  // ---- CITIZEN MUTATIONS & OFFLINE DRAFTS ----
  suspend fun submitCitizenGrievance(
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
  ): Pair<CaseDetailModel, Boolean> {
    val body = JSONObject().apply {
      put("requesterName", requesterName.trim())
      put("requesterMobile", requesterMobile.trim())
      if (requesterEmail.isNotBlank()) put("requesterEmail", requesterEmail.trim())
      if (requesterAddress.isNotBlank()) put("requesterAddress", requesterAddress.trim())
      put("jurisdictionId", jurisdictionId)
      put("categoryId", categoryId)
      put("priorityId", priorityId)
      put("title", title.trim())
      put("description", description.trim())
      if (incidentDate.isNotBlank()) put("incidentDate", incidentDate.trim())
      if (location.isNotBlank()) put("location", location.trim())
    }
    val res = api.postObject("/public/grievances", body)
    val createdObj = res.data as? JSONObject ?: throw ApiException("Submission response was empty.")
    val createdId = createdObj.str("id")
    var anyUploadFailed = false
    for (file in attachments) {
      runCatching {
        api.uploadMultipart("/public/grievances/$createdId/documents", mapOf("documentType" to "SUPPORTING"), file)
      }.onFailure { anyUploadFailed = true }
    }
    val detail = runCatching { loadCaseDetail(createdId, false).data }.getOrElse {
      JsonParsers.parseCaseDetail(createdObj)
    }
    return detail to anyUploadFailed
  }

  suspend fun saveOfflineDraft(draft: OfflineDraftModel): Long = dao.insertDraft(
    OfflineDraftEntity(
      id = draft.id,
      requesterName = draft.requesterName,
      requesterMobile = draft.requesterMobile,
      requesterEmail = draft.requesterEmail,
      requesterAddress = draft.requesterAddress,
      jurisdictionId = draft.jurisdictionId,
      jurisdictionName = draft.jurisdictionName,
      categoryId = draft.categoryId,
      categoryName = draft.categoryName,
      priorityId = draft.priorityId,
      priorityName = draft.priorityName,
      title = draft.title,
      description = draft.description,
      incidentDate = draft.incidentDate,
      location = draft.location,
      createdAt = draft.createdAt,
    )
  )

  suspend fun deleteOfflineDraft(id: Long) = dao.deleteDraft(id)

  suspend fun updateCitizenGrievance(id: String, title: String, description: String): CaseDetailModel {
    val res = api.patchObject(
      "/public/grievances/$id",
      JSONObject().put("title", title.trim()).put("description", description.trim()),
    )
    return cacheCaseDetailResponse(id, false, res.data as? JSONObject)
  }

  suspend fun acknowledgeCitizenCase(id: String): CaseDetailModel {
    val res = api.postObject("/public/grievances/$id/acknowledge")
    return cacheCaseDetailResponse(id, false, res.data as? JSONObject)
  }

  suspend fun reopenCitizenGrievance(id: String, reason: String): CaseDetailModel {
    val res = api.postObject("/public/grievances/$id/reopen", JSONObject().put("reason", reason.trim()))
    return cacheCaseDetailResponse(id, false, res.data as? JSONObject)
  }

  suspend fun uploadCitizenDocument(id: String, documentType: String, file: SelectedFile): CaseDetailModel {
    api.uploadMultipart("/public/grievances/$id/documents", mapOf("documentType" to documentType), file)
    return loadCaseDetail(id, false).data
  }

  suspend fun downloadCaseDocument(caseId: String, docId: String, fileName: String, isInternal: Boolean): File {
    val path = if (isInternal) "/cases/$caseId/documents/$docId/download"
    else "/public/grievances/$caseId/documents/$docId/download"
    return api.downloadFile(path, fileName)
  }

  // ---- OFFICER CASE WORKFLOW ACTIONS ----
  suspend fun getEligibleAssignees(jurisdictionId: String): List<EligibleAssignee> {
    val path = api.pathWithQuery("/admin/users/eligible-assignees", mapOf("jurisdictionId" to jurisdictionId))
    return JsonParsers.parseEligibleAssignees(api.getArray(path))
  }

  suspend fun getTransferRequestDesignations(caseId: String): List<LookupItem> {
    val arr = api.getArray("/cases/$caseId/transfer-request-designations")
    return arr.toObjectList().map {
      LookupItem(id = it.str("id"), name = it.str("name"), rankLevel = it.optInt("rankLevel"))
    }
  }

  suspend fun getTransferEligibleAssignees(caseId: String, requestId: String): List<EligibleAssignee> {
    val arr = api.getArray("/cases/$caseId/transfer-requests/$requestId/eligible-assignees")
    return JsonParsers.parseEligibleAssignees(arr)
  }

  suspend fun assignCase(caseId: String, assigneeId: String, remarks: String): CaseDetailModel {
    val body = JSONObject().put("assigneeId", assigneeId).apply {
      if (remarks.isNotBlank()) put("remarks", remarks.trim())
    }
    val res = api.postObject("/cases/$caseId/assign", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun updateCaseStatus(caseId: String, status: String, internalMessage: String, publicMessage: String): CaseDetailModel {
    val body = JSONObject()
      .put("status", status)
      .put("internalMessage", internalMessage.trim())
      .apply { if (publicMessage.isNotBlank()) put("publicMessage", publicMessage.trim()) }
    val res = api.patchObject("/cases/$caseId/status", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun addCaseRemark(caseId: String, type: String, message: String): CaseDetailModel {
    api.postObject("/cases/$caseId/remarks", JSONObject().put("type", type).put("message", message.trim()))
    return loadCaseDetail(caseId, true).data
  }

  suspend fun requestTransfer(
    caseId: String,
    jurisdictionId: String,
    categoryId: String,
    targetDesignationId: String?,
    reason: String,
  ): CaseDetailModel {
    val body = JSONObject()
      .put("jurisdictionId", jurisdictionId)
      .put("categoryId", categoryId)
      .put("reason", reason.trim())
      .apply { if (!targetDesignationId.isNullOrBlank()) put("targetDesignationId", targetDesignationId) }
    val res = api.postObject("/cases/$caseId/transfer-requests", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun decideTransferRequest(
    caseId: String,
    requestId: String,
    decision: String,
    assigneeId: String?,
    decisionReason: String,
    publicMessage: String,
  ): CaseDetailModel {
    val body = JSONObject().put("decision", decision).apply {
      if (!assigneeId.isNullOrBlank()) put("assigneeId", assigneeId)
      if (decisionReason.isNotBlank()) put("decisionReason", decisionReason.trim())
      if (publicMessage.isNotBlank()) put("publicMessage", publicMessage.trim())
    }
    val res = api.postObject("/cases/$caseId/transfer-requests/$requestId/decision", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun directTransfer(
    caseId: String,
    jurisdictionId: String,
    categoryId: String,
    assigneeId: String?,
    reason: String,
    publicMessage: String,
  ): CaseDetailModel {
    val body = JSONObject()
      .put("jurisdictionId", jurisdictionId)
      .put("categoryId", categoryId)
      .put("reason", reason.trim())
      .put("publicMessage", publicMessage.trim())
      .apply { if (!assigneeId.isNullOrBlank()) put("assigneeId", assigneeId) }
    val res = api.postObject("/cases/$caseId/transfer", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun escalateCase(caseId: String, targetUserId: String?, reason: String, publicMessage: String): CaseDetailModel {
    val body = JSONObject().put("reason", reason.trim()).apply {
      if (!targetUserId.isNullOrBlank()) put("targetUserId", targetUserId)
      if (publicMessage.isNotBlank()) put("publicMessage", publicMessage.trim())
    }
    val res = api.postObject("/cases/$caseId/escalate", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun resolveCase(caseId: String, summary: String, publicMessage: String, sendForReview: Boolean): CaseDetailModel {
    val body = JSONObject()
      .put("resolutionSummary", summary.trim())
      .put("publicMessage", publicMessage.trim())
      .put("sendForReview", sendForReview)
    val res = api.postObject("/cases/$caseId/resolve", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun reviewCase(caseId: String, decision: String, remarks: String, publicMessage: String): CaseDetailModel {
    val body = JSONObject()
      .put("decision", decision)
      .put("remarks", remarks.trim())
      .apply { if (publicMessage.isNotBlank()) put("publicMessage", publicMessage.trim()) }
    val res = api.postObject("/cases/$caseId/review", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun closeCase(caseId: String, summary: String, publicMessage: String): CaseDetailModel {
    val body = JSONObject()
      .put("closureSummary", summary.trim())
      .put("publicMessage", publicMessage.trim())
    val res = api.postObject("/cases/$caseId/close", body)
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun acknowledgeOfficerCitizenUpdate(caseId: String): CaseDetailModel {
    val res = api.postObject("/cases/$caseId/acknowledge-citizen-update")
    return cacheCaseDetailResponse(caseId, true, res.data as? JSONObject)
  }

  suspend fun uploadOfficerDocument(caseId: String, visibility: String, documentType: String, file: SelectedFile): CaseDetailModel {
    api.uploadMultipart(
      "/cases/$caseId/documents",
      mapOf("visibility" to visibility, "documentType" to documentType),
      file,
    )
    return loadCaseDetail(caseId, true).data
  }

  suspend fun createHelpdeskGrievance(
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
  ): CaseDetailModel {
    val body = JSONObject().apply {
      put("requesterName", requesterName.trim())
      put("requesterMobile", requesterMobile.trim())
      if (requesterEmail.isNotBlank()) put("requesterEmail", requesterEmail.trim())
      if (requesterAddress.isNotBlank()) put("requesterAddress", requesterAddress.trim())
      put("jurisdictionId", jurisdictionId)
      put("categoryId", categoryId)
      put("priorityId", priorityId)
      put("title", title.trim())
      put("description", description.trim())
      if (incidentDate.isNotBlank()) put("incidentDate", incidentDate.trim())
      if (location.isNotBlank()) put("location", location.trim())
    }
    val res = api.postObject("/cases/helpdesk", body)
    val obj = res.data as? JSONObject ?: throw ApiException("Helpdesk submission failed.")
    return cacheCaseDetailResponse(obj.str("id"), true, obj)
  }

  // ---- OPERATIONS MODULES (All Offline-first Cached!) ----
  suspend fun loadCauseList(): CachedResult<List<CauseListHearing>> =
    fetchOrCache("op_hearings", {
      val obj = api.getObject("/case-management/hearings?pageSize=50")
      (obj.optJSONArray("items") ?: obj.optJSONArray("hearings") ?: JSONArray()).toString()
    }) { JsonParsers.parseCauseList(JSONArray(it)) }

  suspend fun loadLegalCases(): CachedResult<List<LegalCaseSummary>> =
    fetchOrCache("op_legal_cases", {
      val obj = api.getObject("/case-management/cases?pageSize=50")
      (obj.optJSONArray("items") ?: obj.optJSONArray("cases") ?: JSONArray()).toString()
    }) { JsonParsers.parseLegalCases(JSONArray(it)) }

  suspend fun loadLegalCaseDetail(id: String): CachedResult<LegalCaseDetailModel> =
    fetchOrCache("op_legal_case_detail_$id", { api.getObject("/case-management/cases/$id").toString() }) {
      JsonParsers.parseLegalCaseDetail(JSONObject(it))
    }

  suspend fun createLegalCase(
    title: String,
    caseType: String,
    jurisdictionId: String,
    description: String,
    courtName: String,
    petitioner: String,
    respondent: String,
    contactMobile: String,
  ): LegalCaseDetailModel {
    val body = JSONObject()
      .put("title", title.trim())
      .put("caseType", caseType.trim())
      .put("jurisdictionId", jurisdictionId)
      .put("description", description.trim())
      .apply {
        if (courtName.isNotBlank()) put("courtName", courtName.trim())
        if (petitioner.isNotBlank()) put("petitioner", petitioner.trim())
        if (respondent.isNotBlank()) put("respondent", respondent.trim())
        if (contactMobile.isNotBlank()) put("contactMobile", contactMobile.trim())
      }
    val res = api.postObject("/case-management/cases", body)
    val obj = res.data as? JSONObject ?: throw ApiException("Could not create legal case.")
    return JsonParsers.parseLegalCaseDetail(obj)
  }

  suspend fun scheduleHearing(
    caseId: String,
    title: String,
    scheduledAt: String,
    mode: String,
    venue: String,
    meetingLink: String,
    agenda: String,
  ): LegalCaseDetailModel {
    val body = JSONObject()
      .put("title", title.trim())
      .put("scheduledAt", scheduledAt.trim())
      .put("mode", mode)
      .put("durationMinutes", 60)
      .apply {
        if (mode == "ONLINE") {
          put("provider", "MANUAL")
          if (meetingLink.isNotBlank()) put("meetingLink", meetingLink.trim())
        } else if (venue.isNotBlank()) {
          put("venue", venue.trim())
        }
        if (agenda.isNotBlank()) put("agenda", agenda.trim())
      }
    api.postObject("/case-management/cases/$caseId/hearings", body)
    return loadLegalCaseDetail(caseId).data
  }

  suspend fun updateHearingStatus(caseId: String, hearingId: String, status: String, summary: String): LegalCaseDetailModel {
    val body = JSONObject().put("status", status).apply {
      if (summary.isNotBlank()) put("proceedingsSummary", summary.trim())
    }
    api.patchObject("/case-management/cases/$caseId/hearings/$hearingId", body)
    return loadLegalCaseDetail(caseId).data
  }

  suspend fun addHearingProceeding(caseId: String, hearingId: String, note: String): LegalCaseDetailModel {
    api.postObject("/case-management/cases/$caseId/hearings/$hearingId/proceedings", JSONObject().put("note", note.trim()))
    return loadLegalCaseDetail(caseId).data
  }

  suspend fun recordCaseOrder(
    caseId: String,
    orderType: String,
    orderDate: String,
    title: String,
    summary: String,
    orderNumber: String,
  ): LegalCaseDetailModel {
    val body = JSONObject()
      .put("orderType", orderType.trim())
      .put("orderDate", orderDate.trim())
      .put("title", title.trim())
      .put("summary", summary.trim())
      .apply { if (orderNumber.isNotBlank()) put("orderNumber", orderNumber.trim()) }
    api.postObject("/case-management/cases/$caseId/orders", body)
    return loadLegalCaseDetail(caseId).data
  }

  suspend fun updateLegalCase(
    caseId: String,
    title: String,
    courtName: String,
    petitioner: String,
    respondent: String,
    status: String,
    description: String,
  ): LegalCaseDetailModel {
    val body = JSONObject()
      .put("title", title.trim())
      .put("status", status)
      .put("description", description.trim())
      .apply {
        if (courtName.isNotBlank()) put("courtName", courtName.trim())
        if (petitioner.isNotBlank()) put("petitioner", petitioner.trim())
        if (respondent.isNotBlank()) put("respondent", respondent.trim())
      }
    api.patchObject("/case-management/cases/$caseId", body)
    return loadLegalCaseDetail(caseId).data
  }

  suspend fun buildHearingWhatsAppText(caseId: String, hearingId: String, mobile: String?): String {
    val path = api.pathWithQuery("/case-management/cases/$caseId/hearings/$hearingId/whatsapp", mapOf("recipientMobile" to mobile))
    val obj = api.getObject(path)
    runCatching {
      api.postObject(
        "/case-management/cases/$caseId/hearings/$hearingId/whatsapp/log",
        JSONObject().apply { if (!mobile.isNullOrBlank()) put("recipientMobile", mobile) },
      )
    }
    return obj.str("message", "text").ifBlank { "Hearing reminder scheduled." }
  }

  // ---- NOTICES ----
  suspend fun loadNotices(): CachedResult<List<NoticeSummary>> =
    fetchOrCache("op_notices", {
      val obj = api.getObject("/notice-management/notices?pageSize=50")
      (obj.optJSONArray("items") ?: obj.optJSONArray("notices") ?: JSONArray()).toString()
    }) { JsonParsers.parseNotices(JSONArray(it)) }

  suspend fun loadNoticeTemplates(): List<NoticeTemplateItem> =
    runCatching { JsonParsers.parseNoticeTemplates(api.getArray("/notice-management/templates")) }.getOrDefault(emptyList())

  suspend fun loadNoticeDetail(id: String): CachedResult<NoticeDetailModel> =
    fetchOrCache("op_notice_detail_$id", { api.getObject("/notice-management/notices/$id").toString() }) {
      JsonParsers.parseNoticeDetail(JSONObject(it))
    }

  suspend fun createNotice(
    noticeType: String,
    jurisdictionId: String,
    subject: String,
    bodyText: String,
    recipientName: String,
    recipientMobile: String,
    recipientEmail: String,
  ): NoticeDetailModel {
    val recipients = JSONArray().apply {
      if (recipientName.isNotBlank()) {
        put(JSONObject().apply {
          put("type", "PARTY")
          put("name", recipientName.trim())
          if (recipientMobile.isNotBlank()) put("mobile", recipientMobile.trim())
          if (recipientEmail.isNotBlank()) put("email", recipientEmail.trim())
        })
      }
    }
    val body = JSONObject()
      .put("noticeType", noticeType)
      .put("jurisdictionId", jurisdictionId)
      .put("subject", subject.trim())
      .put("body", bodyText.trim())
      .put("recipients", recipients)
    val res = api.postObject("/notice-management/notices", body)
    return JsonParsers.parseNoticeDetail(res.data as? JSONObject ?: JSONObject())
  }

  suspend fun updateNotice(id: String, subject: String, bodyText: String): NoticeDetailModel {
    val body = JSONObject().put("subject", subject.trim()).put("body", bodyText.trim())
    val res = api.patchObject("/notice-management/notices/$id", body)
    return JsonParsers.parseNoticeDetail(res.data as? JSONObject ?: api.getObject("/notice-management/notices/$id"))
  }

  suspend fun generateNotice(id: String): NoticeDetailModel {
    val res = api.postObject("/notice-management/notices/$id/generate")
    return JsonParsers.parseNoticeDetail(res.data as? JSONObject ?: api.getObject("/notice-management/notices/$id"))
  }

  suspend fun issueNotice(id: String): NoticeDetailModel {
    val res = api.postObject("/notice-management/notices/$id/issue")
    return JsonParsers.parseNoticeDetail(res.data as? JSONObject ?: api.getObject("/notice-management/notices/$id"))
  }

  suspend fun remindNotice(id: String): String =
    api.postObject("/notice-management/notices/$id/reminders").message.ifBlank { "Reminders sent." }

  suspend fun cancelNotice(id: String, reason: String): NoticeDetailModel {
    val res = api.postObject("/notice-management/notices/$id/cancel", JSONObject().put("reason", reason.trim()))
    return JsonParsers.parseNoticeDetail(res.data as? JSONObject ?: api.getObject("/notice-management/notices/$id"))
  }

  suspend fun logNoticeDelivery(noticeId: String, recipientId: String, channel: String, status: String): NoticeDetailModel {
    val body = JSONObject()
      .put("channel", channel)
      .put("method", "MANUAL")
      .put("status", status)
    api.postObject("/notice-management/notices/$noticeId/recipients/$recipientId/deliveries", body)
    return loadNoticeDetail(noticeId).data
  }

  // ---- FILE MOVEMENTS ----
  suspend fun loadFileMovements(): CachedResult<List<FileMovementSummary>> =
    fetchOrCache("op_file_movements", {
      val obj = api.getObject("/file-movements?pageSize=50")
      (obj.optJSONArray("items") ?: obj.optJSONArray("movements") ?: JSONArray()).toString()
    }) { JsonParsers.parseFileMovements(JSONArray(it)) }

  suspend fun loadFileMovementDetail(id: String): CachedResult<FileMovementDetailModel> =
    fetchOrCache("op_file_movement_detail_$id", { api.getObject("/file-movements/$id").toString() }) {
      JsonParsers.parseFileMovementDetail(JSONObject(it))
    }

  suspend fun dispatchFileMovement(
    fileReference: String,
    fromSection: String,
    toSection: String,
    purpose: String,
    remarks: String,
  ): FileMovementDetailModel {
    val body = JSONObject()
      .put("toSection", toSection.trim())
      .put("purpose", purpose.trim())
      .apply {
        if (fileReference.isNotBlank()) put("fileReference", fileReference.trim())
        if (fromSection.isNotBlank()) put("fromSection", fromSection.trim())
        if (remarks.isNotBlank()) put("remarks", remarks.trim())
      }
    val res = api.postObject("/file-movements/dispatch", body)
    return JsonParsers.parseFileMovementDetail(res.data as? JSONObject ?: JSONObject())
  }

  suspend fun receiveFileMovement(id: String, remarks: String): FileMovementDetailModel {
    val body = JSONObject().apply { if (remarks.isNotBlank()) put("remarks", remarks.trim()) }
    val res = api.postObject("/file-movements/$id/receive", body)
    return JsonParsers.parseFileMovementDetail(res.data as? JSONObject ?: api.getObject("/file-movements/$id"))
  }

  suspend fun returnFileMovement(id: String, remarks: String): FileMovementDetailModel {
    val res = api.postObject("/file-movements/$id/return", JSONObject().put("remarks", remarks.trim()))
    return JsonParsers.parseFileMovementDetail(res.data as? JSONObject ?: api.getObject("/file-movements/$id"))
  }

  // ---- DOCUMENT REPOSITORY ----
  suspend fun loadRepoDocuments(): CachedResult<List<RepoDocumentSummary>> =
    fetchOrCache("op_repo_docs", {
      val obj = api.getObject("/document-repository/documents?pageSize=50")
      (obj.optJSONArray("items") ?: obj.optJSONArray("documents") ?: JSONArray()).toString()
    }) { JsonParsers.parseRepoDocuments(JSONArray(it)) }

  suspend fun loadRepoDocumentDetail(id: String): CachedResult<RepoDocumentDetailModel> =
    fetchOrCache("op_repo_doc_detail_$id", { api.getObject("/document-repository/documents/$id").toString() }) {
      JsonParsers.parseRepoDocumentDetail(JSONObject(it))
    }

  suspend fun uploadRepoDocument(
    title: String,
    category: String,
    visibility: String,
    jurisdictionId: String,
    file: SelectedFile,
  ) {
    api.uploadMultipart(
      "/document-repository/documents",
      mapOf("title" to title.trim(), "category" to category, "visibility" to visibility, "jurisdictionId" to jurisdictionId),
      file,
    )
  }

  suspend fun addRepoDocumentVersion(id: String, file: SelectedFile): RepoDocumentDetailModel {
    api.uploadMultipart("/document-repository/documents/$id/versions", emptyMap(), file)
    return loadRepoDocumentDetail(id).data
  }

  suspend fun downloadRepoDocument(id: String, fileName: String, version: Int? = null): File {
    val path = if (version != null) "/document-repository/documents/$id/versions/$version/download"
    else "/document-repository/documents/$id/download"
    return api.downloadFile(path, fileName)
  }

  // ---- LEGAL MANAGEMENT (Optional module) ----
  suspend fun loadLegalDashboard(): CachedResult<LegalDashboardModel> =
    fetchOrCache("op_legal_dashboard", { api.getObject("/legal-management/dashboard").toString() }) {
      JsonParsers.parseLegalDashboard(JSONObject(it))
    }

  suspend fun loadLegalAdvisers(): CachedResult<List<LegalAdviserModel>> =
    fetchOrCache("op_legal_advisers", {
      val res = api.getObject("/legal-management/advisers")
      (res.optJSONArray("items") ?: res.optJSONArray("advisers") ?: JSONArray()).toString()
    }) { JsonParsers.parseLegalAdvisers(JSONArray(it)) }

  suspend fun loadLegalMgmtCaseDetail(id: String): CachedResult<LegalManagementCaseDetailModel> =
    fetchOrCache("op_legal_mgmt_case_$id", { api.getObject("/legal-management/cases/$id").toString() }) {
      JsonParsers.parseLegalMgmtCaseDetail(JSONObject(it))
    }

  suspend fun assignLegalAdviser(caseId: String, adviserId: String, notes: String): LegalManagementCaseDetailModel {
    val body = JSONObject().put("legalAdviserId", adviserId).apply {
      if (notes.isNotBlank()) put("notes", notes.trim())
    }
    api.postObject("/legal-management/cases/$caseId/advisers", body)
    return loadLegalMgmtCaseDetail(caseId).data
  }

  suspend fun addLegalProgress(caseId: String, assignmentId: String, progress: Int, note: String): LegalManagementCaseDetailModel {
    api.postObject(
      "/legal-management/assignments/$assignmentId/progress",
      JSONObject().put("progressPercentage", progress).put("note", note.trim()),
    )
    return loadLegalMgmtCaseDetail(caseId).data
  }

  suspend fun submitLegalOpinion(caseId: String, subject: String, opinionText: String, recommendation: String): LegalManagementCaseDetailModel {
    val body = JSONObject()
      .put("subject", subject.trim())
      .put("opinionText", opinionText.trim())
      .put("status", "SUBMITTED")
      .apply { if (recommendation.isNotBlank()) put("recommendation", recommendation.trim()) }
    api.postObject("/legal-management/cases/$caseId/opinions", body)
    return loadLegalMgmtCaseDetail(caseId).data
  }

  suspend fun createLegalAdviser(
    name: String,
    adviserType: String,
    enrollmentNumber: String,
    specialization: String,
    mobile: String,
    email: String,
    jurisdictionId: String,
  ) {
    val body = JSONObject()
      .put("name", name.trim())
      .put("adviserType", adviserType)
      .put("jurisdictionId", jurisdictionId)
      .apply {
        if (enrollmentNumber.isNotBlank()) put("enrollmentNumber", enrollmentNumber.trim())
        if (specialization.isNotBlank()) put("specialization", specialization.trim())
        if (mobile.isNotBlank()) put("mobile", mobile.trim())
        if (email.isNotBlank()) put("email", email.trim())
      }
    api.postObject("/legal-management/advisers", body)
  }

  suspend fun createLegalAction(caseId: String, actionType: String, title: String, description: String, dueDate: String): LegalManagementCaseDetailModel {
    val body = JSONObject()
      .put("actionType", actionType.trim())
      .put("title", title.trim())
      .put("description", description.trim())
      .put("status", "OPEN")
      .put("progressPercentage", 0)
      .apply { if (dueDate.isNotBlank()) put("dueDate", dueDate.trim()) }
    api.postObject("/legal-management/cases/$caseId/actions", body)
    return loadLegalMgmtCaseDetail(caseId).data
  }

  suspend fun updateLegalAction(caseId: String, actionId: String, status: String, progress: Int): LegalManagementCaseDetailModel {
    api.patchObject(
      "/legal-management/actions/$actionId",
      JSONObject().put("status", status).put("progressPercentage", progress),
    )
    return loadLegalMgmtCaseDetail(caseId).data
  }

  // ---- COMPLIANCE & CONTEMPT (Optional module) ----
  suspend fun loadComplianceDashboard(): CachedResult<ComplianceDashboardModel> =
    fetchOrCache("op_compliance_dashboard", { api.getObject("/compliance/dashboard").toString() }) {
      JsonParsers.parseComplianceDashboard(JSONObject(it))
    }

  suspend fun loadComplianceObligations(): CachedResult<List<ComplianceObligationModel>> =
    fetchOrCache("op_compliance_obligations", {
      val obj = api.getObject("/compliance/obligations?pageSize=50")
      (obj.optJSONArray("items") ?: obj.optJSONArray("obligations") ?: JSONArray()).toString()
    }) { JSONArray(it).toObjectList().map(JsonParsers::parseComplianceObligation) }

  suspend fun loadComplianceDetail(id: String): CachedResult<ComplianceDetailModel> =
    fetchOrCache("op_compliance_detail_$id", { api.getObject("/compliance/obligations/$id").toString() }) {
      JsonParsers.parseComplianceDetail(JSONObject(it))
    }

  suspend fun submitComplianceAtr(obligationId: String, result: String, reportText: String): ComplianceDetailModel {
    api.postObject(
      "/compliance/obligations/$obligationId/atrs",
      JSONObject().put("complianceResult", result).put("reportText", reportText.trim()),
    )
    return loadComplianceDetail(obligationId).data
  }

  suspend fun reviewComplianceAtr(obligationId: String, atrId: String, status: String, note: String): ComplianceDetailModel {
    val body = JSONObject().put("status", status).apply { if (note.isNotBlank()) put("reviewerNote", note.trim()) }
    api.patchObject("/compliance/atrs/$atrId/review", body)
    return loadComplianceDetail(obligationId).data
  }

  suspend fun escalateCompliance(obligationId: String, reason: String): ComplianceDetailModel {
    api.postObject("/compliance/obligations/$obligationId/escalate", JSONObject().put("reason", reason.trim()))
    return loadComplianceDetail(obligationId).data
  }

  suspend fun reviewContempt(obligationId: String, status: String, reason: String): ComplianceDetailModel {
    api.postObject(
      "/compliance/obligations/$obligationId/contempt-review",
      JSONObject().put("status", status).put("reason", reason.trim()),
    )
    return loadComplianceDetail(obligationId).data
  }

  suspend fun closeCompliance(obligationId: String, note: String): ComplianceDetailModel {
    api.postObject("/compliance/obligations/$obligationId/close", JSONObject().put("note", note.trim()))
    return loadComplianceDetail(obligationId).data
  }

  suspend fun createComplianceObligation(
    legalCaseId: String,
    title: String,
    description: String,
    obligatedPartyName: String,
    dueDate: String,
    priority: String,
  ) {
    val body = JSONObject()
      .put("legalCaseId", legalCaseId.trim())
      .put("sourceType", "ORDER")
      .put("title", title.trim())
      .put("description", description.trim())
      .put("obligatedPartyName", obligatedPartyName.trim())
      .put("dueDate", dueDate.trim())
      .put("priority", priority)
    api.postObject("/compliance/obligations", body)
  }

  // ---- REPORTS & MIS ----
  suspend fun loadReportSummary(): CachedResult<ReportSummaryModel> =
    fetchOrCache("op_report_summary", { api.getObject("/reports/summary").toString() }) {
      JsonParsers.parseReportSummary(JSONObject(it))
    }

  suspend fun loadMisReport(period: String): CachedResult<MisReportModel> =
    fetchOrCache("op_mis_$period", { api.getObject("/reports/mis?period=$period").toString() }) {
      JsonParsers.parseMisReport(JSONObject(it))
    }

  suspend fun loadReportSchedules(): CachedResult<List<ReportScheduleModel>> =
    fetchOrCache("op_report_schedules", { api.getArray("/reports/schedules").toString() }) {
      JsonParsers.parseReportSchedules(JSONArray(it))
    }

  suspend fun createReportSchedule(
    name: String,
    reportType: String,
    format: String,
    frequency: String,
    recipientEmails: String,
  ) {
    val body = JSONObject()
      .put("name", name.trim())
      .put("reportType", reportType)
      .put("format", format)
      .put("frequency", frequency)
      .put("recipientEmails", recipientEmails.trim())
    api.postObject("/reports/schedules", body)
  }

  suspend fun toggleReportSchedule(id: String, isActive: Boolean) {
    api.patchObject("/reports/schedules/$id", JSONObject().put("isActive", isActive))
  }

  suspend fun runReportSchedule(id: String): String =
    api.postObject("/reports/schedules/$id/run").message.ifBlank { "Scheduled report triggered." }

  suspend fun exportReport(isMis: Boolean, format: String, period: String): File {
    val ext = format.lowercase()
    val path = if (isMis) "/reports/mis.$ext?period=$period" else "/reports/cases.$ext"
    val fileName = if (isMis) "mis-report-$period.$ext" else "grievance-report.$ext"
    return api.downloadFile(path, fileName)
  }

  // ---- NOTIFICATIONS ----
  suspend fun refreshNotifications(channel: String? = null): Boolean {
    val path = api.pathWithQuery("/notifications", mapOf("page" to "1", "pageSize" to "40", "channel" to channel))
    return try {
      val obj = api.getObject(path)
      val items = obj.optJSONArray("items").toObjectList().map(JsonParsers::parseNotification)
      if (channel.isNullOrBlank()) {
        dao.replaceNotifications(items.mapIndexed { idx, n ->
          CachedNotificationEntity(
            id = n.id,
            eventCode = n.eventCode,
            title = n.title,
            message = n.message,
            channel = n.channel,
            deliveryStatus = n.deliveryStatus,
            readAt = n.readAt,
            createdAt = n.createdAt,
            grievanceId = n.grievanceId,
            sortIndex = idx,
          )
        })
        prefs.recordSyncTimestamp()
      }
      true
    } catch (_: ApiException) {
      false
    }
  }

  suspend fun markNotificationRead(id: String) {
    dao.markNotificationRead(id, java.time.Instant.now().toString())
    runCatching { api.patchObject("/notifications/$id/read") }
  }

  suspend fun markAllNotificationsRead() {
    dao.markAllNotificationsRead(java.time.Instant.now().toString())
    runCatching { api.patchObject("/notifications/read-all") }
  }

  // ---- PROFILE ----
  suspend fun updateCitizenProfile(
    fullName: String,
    email: String,
    address: String,
    gender: String?,
    dateOfBirth: String?,
    districtId: String?,
  ): UserProfile {
    val body = JSONObject().put("fullName", fullName.trim()).apply {
      if (email.isNotBlank()) put("email", email.trim())
      if (address.isNotBlank()) put("address", address.trim())
      if (!gender.isNullOrBlank()) put("gender", gender)
      if (!dateOfBirth.isNullOrBlank()) put("dateOfBirth", dateOfBirth.trim())
      if (!districtId.isNullOrBlank()) put("districtId", districtId)
    }
    val res = api.putObject("/public/profile", body)
    return JsonParsers.parseUser(res.data as? JSONObject ?: JSONObject())
  }

  suspend fun requestEmailVerification(email: String): String? {
    val res = api.postObject("/public/auth/request-email-verification", JSONObject().put("email", email.trim()))
    return (res.data as? JSONObject)?.strOrNull("debugOtp")
  }

  suspend fun verifyEmail(email: String, otp: String): String =
    api.postObject("/public/auth/verify-email", JSONObject().put("email", email.trim()).put("otp", otp.trim()))
      .message.ifBlank { "Email verified successfully." }

  suspend fun updateOfficerProfile(fullName: String, email: String, phone: String): UserProfile {
    val body = JSONObject().put("fullName", fullName.trim()).apply {
      if (email.isNotBlank()) put("email", email.trim())
      if (phone.isNotBlank()) put("phone", phone.trim())
    }
    api.putObject("/profile", body)
    val me = api.getObject("/auth/me")
    return JsonParsers.parseUser(me.optJSONObject("user") ?: JSONObject())
  }

  suspend fun changeOfficerPassword(currentPassword: String, newPassword: String): String =
    api.putObject("/profile/password", JSONObject().put("currentPassword", currentPassword).put("newPassword", newPassword))
      .message.ifBlank { "Password updated successfully." }

  // ---- HELPERS ----
  private suspend fun cacheCaseDetailResponse(id: String, isInternal: Boolean, obj: JSONObject?): CaseDetailModel {
    if (obj != null && obj.length() > 0) {
      val key = "case_detail_${if (isInternal) "int" else "pub"}_$id"
      dao.upsertPayload(CachedPayloadEntity(key, obj.toString()))
      return JsonParsers.parseCaseDetail(obj)
    }
    return loadCaseDetail(id, isInternal).data
  }

  private suspend fun <T> fetchOrCache(
    cacheKey: String,
    remoteFetch: suspend () -> String,
    parse: (String) -> T,
  ): CachedResult<T> {
    return try {
      val raw = remoteFetch()
      val now = System.currentTimeMillis()
      dao.upsertPayload(CachedPayloadEntity(cacheKey, raw, now))
      prefs.recordSyncTimestamp(now)
      CachedResult(data = parse(raw), fromCache = false, cachedAt = now)
    } catch (e: ApiException) {
      val cached = dao.getPayload(cacheKey)
      if (cached != null) {
        CachedResult(data = parse(cached.payloadJson), fromCache = true, cachedAt = cached.updatedAt)
      } else {
        throw e
      }
    }
  }

  private fun CaseSummary.toEntity(queueKey: String, idx: Int) = CachedCaseEntity(
    queueKey = queueKey,
    id = id,
    referenceNo = referenceNo,
    title = title,
    status = status,
    requesterName = requesterName,
    requesterMobile = requesterMobile,
    jurisdictionName = jurisdictionName,
    categoryName = categoryName,
    priorityName = priorityName,
    assigneeName = assigneeName,
    designationName = designationName,
    slaDueAt = slaDueAt,
    slaBreachedAt = slaBreachedAt,
    escalationLevel = escalationLevel,
    hasUnreadCitizenUpdate = hasUnreadCitizenUpdate,
    hasPendingTransferRequest = hasPendingTransferRequest,
    createdAt = createdAt,
    sortIndex = idx,
  )

  private fun CachedCaseEntity.toModel() = CaseSummary(
    id = id,
    referenceNo = referenceNo,
    title = title,
    status = status,
    requesterName = requesterName,
    requesterMobile = requesterMobile,
    jurisdictionName = jurisdictionName,
    categoryName = categoryName,
    priorityName = priorityName,
    assigneeName = assigneeName,
    designationName = designationName,
    slaDueAt = slaDueAt,
    slaBreachedAt = slaBreachedAt,
    escalationLevel = escalationLevel,
    hasUnreadCitizenUpdate = hasUnreadCitizenUpdate,
    hasPendingTransferRequest = hasPendingTransferRequest,
    createdAt = createdAt,
  )
}
