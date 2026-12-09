package com.example.data.model

import org.json.JSONArray
import org.json.JSONObject

object JsonParsers {

  fun JSONObject.str(vararg keys: String): String {
    for (k in keys) {
      if (has(k) && !isNull(k)) {
        val v = optString(k, "")
        if (v.isNotEmpty() && v != "null") return v
      }
    }
    return ""
  }

  fun JSONObject.strOrNull(vararg keys: String): String? = str(*keys).ifBlank { null }

  fun JSONObject.intVal(vararg keys: String, default: Int = 0): Int {
    for (k in keys) {
      if (has(k) && !isNull(k)) {
        val v = opt(k)
        when (v) {
          is Number -> return v.toInt()
          is String -> v.toDoubleOrNull()?.let { return it.toInt() }
        }
      }
    }
    return default
  }

  fun JSONObject.intOrNull(vararg keys: String): Int? {
    for (k in keys) {
      if (has(k) && !isNull(k)) {
        val v = opt(k)
        when (v) {
          is Number -> return v.toInt()
          is String -> v.toDoubleOrNull()?.let { return it.toInt() }
        }
      }
    }
    return null
  }

  fun JSONObject.longVal(vararg keys: String, default: Long = 0L): Long {
    for (k in keys) {
      if (has(k) && !isNull(k)) {
        val v = opt(k)
        when (v) {
          is Number -> return v.toLong()
          is String -> v.toLongOrNull()?.let { return it }
        }
      }
    }
    return default
  }

  fun JSONObject.doubleVal(vararg keys: String, default: Double = 0.0): Double {
    for (k in keys) {
      if (has(k) && !isNull(k)) {
        val v = opt(k)
        when (v) {
          is Number -> return v.toDouble()
          is String -> v.toDoubleOrNull()?.let { return it }
        }
      }
    }
    return default
  }

  fun JSONObject.boolVal(vararg keys: String, default: Boolean = false): Boolean {
    for (k in keys) {
      if (has(k) && !isNull(k)) {
        val v = opt(k)
        when (v) {
          is Boolean -> return v
          is Number -> return v.toInt() != 0
          is String -> return v.equals("true", ignoreCase = true) || v == "1"
        }
      }
    }
    return default
  }

  fun JSONArray?.toObjectList(): List<JSONObject> {
    if (this == null) return emptyList()
    return List(length()) { optJSONObject(it) }.filterNotNull()
  }

  fun JSONArray?.toStringList(): List<String> {
    if (this == null) return emptyList()
    return List(length()) { optString(it, "") }.filter { it.isNotBlank() }
  }

  fun parseUser(obj: JSONObject): UserProfile = UserProfile(
    id = obj.str("id"),
    fullName = obj.str("fullName", "full_name"),
    username = obj.strOrNull("username"),
    mobile = obj.strOrNull("mobile"),
    email = obj.strOrNull("email"),
    phone = obj.strOrNull("phone"),
    address = obj.strOrNull("address"),
    gender = obj.strOrNull("gender"),
    dateOfBirth = obj.strOrNull("dateOfBirth", "date_of_birth"),
    districtId = obj.strOrNull("districtId", "district_id"),
    districtName = obj.strOrNull("districtName", "district_name"),
    emailVerifiedAt = obj.strOrNull("emailVerifiedAt", "email_verified_at"),
    jurisdictionId = obj.strOrNull("jurisdictionId", "jurisdiction_id"),
    jurisdictionName = obj.strOrNull("jurisdictionName", "jurisdiction_name"),
    designationId = obj.strOrNull("designationId", "designation_id"),
    designationName = obj.strOrNull("designationName", "designation_name"),
    managerId = obj.strOrNull("managerId", "manager_id"),
  )

  fun userToJson(user: UserProfile): JSONObject = JSONObject().apply {
    put("id", user.id)
    put("fullName", user.fullName)
    user.username?.let { put("username", it) }
    user.mobile?.let { put("mobile", it) }
    user.email?.let { put("email", it) }
    user.phone?.let { put("phone", it) }
    user.address?.let { put("address", it) }
    user.gender?.let { put("gender", it) }
    user.dateOfBirth?.let { put("dateOfBirth", it) }
    user.districtId?.let { put("districtId", it) }
    user.districtName?.let { put("districtName", it) }
    user.emailVerifiedAt?.let { put("emailVerifiedAt", it) }
    user.jurisdictionId?.let { put("jurisdictionId", it) }
    user.jurisdictionName?.let { put("jurisdictionName", it) }
    user.designationId?.let { put("designationId", it) }
    user.designationName?.let { put("designationName", it) }
    user.managerId?.let { put("managerId", it) }
  }

  fun parseLookups(obj: JSONObject): AppLookups {
    fun parseList(arr: JSONArray?): List<LookupItem> = arr.toObjectList().map {
      LookupItem(
        id = it.str("id"),
        name = it.str("publicLabel", "name"),
        code = it.strOrNull("code"),
        parentId = it.strOrNull("parentId", "parent_id"),
        level = it.intVal("level", default = 1),
        unitType = it.strOrNull("unitType", "unit_type"),
        rankLevel = it.intOrNull("rankLevel", "rank_level"),
        slaHours = it.intOrNull("slaHours", "sla_hours"),
        warningHours = it.intOrNull("warningHours", "warning_hours"),
      )
    }
    return AppLookups(
      jurisdictions = parseList(obj.optJSONArray("jurisdictions")),
      categories = parseList(obj.optJSONArray("categories")),
      priorities = parseList(obj.optJSONArray("priorities")),
      designations = parseList(obj.optJSONArray("designations")),
      statuses = obj.optJSONArray("statuses").toStringList(),
    )
  }

  fun parseCaseSummary(obj: JSONObject): CaseSummary = CaseSummary(
    id = obj.str("id"),
    referenceNo = obj.str("referenceNo", "reference_no"),
    title = obj.str("title"),
    status = obj.str("status"),
    requesterName = obj.strOrNull("requesterName", "requester_name"),
    requesterMobile = obj.strOrNull("requesterMobile", "requester_mobile"),
    jurisdictionName = obj.str("jurisdictionName", "jurisdiction_name"),
    categoryName = obj.str("categoryName", "category_name"),
    priorityName = obj.str("priorityName", "priority_name"),
    assigneeName = obj.strOrNull("assigneeName", "assignee_name"),
    designationName = obj.strOrNull("designationName", "designation_name"),
    slaDueAt = obj.strOrNull("slaDueAt", "sla_due_at"),
    slaBreachedAt = obj.strOrNull("slaBreachedAt", "sla_breached_at"),
    escalationLevel = obj.intVal("escalationLevel", "escalation_level"),
    hasUnreadCitizenUpdate = obj.boolVal("hasUnreadCitizenUpdate", "has_unread_citizen_update"),
    hasPendingTransferRequest = obj.boolVal("hasPendingTransferRequest", "has_pending_transfer_request"),
    createdAt = obj.strOrNull("createdAt", "created_at", "updatedAt", "updated_at"),
  )

  fun parseCaseDetail(obj: JSONObject): CaseDetailModel {
    val officeObj = obj.optJSONObject("assignedOffice")
    val assignedOfficeLabel = when {
      officeObj != null -> listOfNotNull(
        officeObj.strOrNull("designationName"),
        officeObj.strOrNull("jurisdictionName"),
      ).joinToString(" · ").ifBlank { null }
      else -> obj.strOrNull("assignedOffice")
    }

    val history = obj.optJSONArray("history").toObjectList().map { h ->
      val status = h.strOrNull("new_status", "status")
      TimelineEntry(
        id = h.str("id"),
        eventType = h.str("eventType", "event_type"),
        message = h.str("internal_message", "public_message", "message").ifBlank {
          status?.let { formatStatusLabel(it) } ?: h.str("eventType", "event_type").ifBlank { "Case update" }
        },
        status = status,
        createdAt = h.strOrNull("createdAt", "created_at"),
      )
    }

    val remarks = obj.optJSONArray("remarks").toObjectList().map { r ->
      RemarkEntry(
        id = r.str("id"),
        remarkType = r.str("remark_type", "remarkType").ifBlank { "PUBLIC" },
        message = r.str("message"),
        createdByName = r.strOrNull("authorName", "created_by_name", "author"),
        createdAt = r.strOrNull("createdAt", "created_at"),
      )
    }

    val documents = obj.optJSONArray("documents").toObjectList().map { d ->
      DocumentEntry(
        id = d.str("id"),
        originalName = d.str("original_name", "originalName", "fileName").ifBlank { "Attachment" },
        documentType = d.str("document_type", "documentType").ifBlank { "SUPPORTING" },
        visibility = d.str("visibility").ifBlank { "PUBLIC" },
        mimeType = d.str("mime_type", "mimeType").ifBlank { "application/octet-stream" },
        sizeBytes = d.longVal("size_bytes", "sizeBytes"),
        scanStatus = d.str("scan_status", "scanStatus").ifBlank { "CLEAN" },
        createdAt = d.strOrNull("createdAt", "created_at"),
      )
    }

    val transfers = obj.optJSONArray("transfers").toObjectList().map { t ->
      TransferRecord(
        id = t.str("id"),
        fromJurisdictionName = t.strOrNull("from_jurisdiction_name", "fromJurisdictionName"),
        toJurisdictionName = t.strOrNull("to_jurisdiction_name", "toJurisdictionName"),
        fromCategoryName = t.strOrNull("from_category_name", "fromCategoryName"),
        toCategoryName = t.strOrNull("to_category_name", "toCategoryName"),
        reason = t.str("reason"),
        createdAt = t.strOrNull("created_at", "createdAt"),
      )
    }

    val pendingTrObj = obj.optJSONObject("pendingTransferRequest")
    val pendingTr = pendingTrObj?.let { tr ->
      TransferRequestEntry(
        id = tr.str("id"),
        status = tr.str("status").ifBlank { "PENDING" },
        requestedByName = tr.strOrNull("requestedByName", "requested_by_name"),
        approverId = tr.strOrNull("approverId", "approver_id"),
        approverName = tr.strOrNull("approverName", "approver_name"),
        requestedToJurisdictionName = tr.strOrNull("requestedToJurisdictionName", "requested_to_jurisdiction_name"),
        requestedToCategoryName = tr.strOrNull("requestedToCategoryName", "requested_to_category_name"),
        requestedTargetDesignationName = tr.strOrNull("requestedTargetDesignationName", "requested_target_designation_name"),
        requestReason = tr.str("requestReason", "request_reason"),
        decisionReason = tr.strOrNull("decisionReason", "decision_reason"),
        createdAt = tr.strOrNull("createdAt", "created_at"),
      )
    }

    val escalations = obj.optJSONArray("escalations").toObjectList().map { e ->
      EscalationRecord(
        id = e.str("id"),
        escalationType = e.str("escalation_type", "escalationType").ifBlank { "MANUAL" },
        newLevel = e.intVal("new_level", "newLevel", default = 1),
        reason = e.str("reason", "internal_message"),
        createdAt = e.strOrNull("created_at", "createdAt"),
      )
    }

    val hearings = obj.optJSONArray("upcomingHearings").toObjectList().map { h ->
      PublicHearingEntry(
        id = h.str("id"),
        caseNumber = h.str("caseNumber", "case_number"),
        title = h.str("title"),
        scheduledAt = h.str("scheduledAt", "scheduled_at"),
        mode = h.str("mode").ifBlank { "PHYSICAL" },
        venue = h.strOrNull("venue"),
        meetingLink = h.strOrNull("meetingLink", "meeting_link"),
        status = h.str("status").ifBlank { "SCHEDULED" },
      )
    }

    val orders = obj.optJSONArray("finalOrders").toObjectList().map { o ->
      PublicOrderEntry(
        id = o.str("id"),
        caseNumber = o.str("caseNumber", "case_number"),
        orderNumber = o.strOrNull("orderNumber", "order_number"),
        orderType = o.str("orderType", "order_type"),
        orderDate = o.str("orderDate", "order_date"),
        title = o.str("title"),
        summary = o.str("summary"),
      )
    }

    return CaseDetailModel(
      id = obj.str("id"),
      referenceNo = obj.str("referenceNo", "reference_no"),
      title = obj.str("title"),
      description = obj.str("description"),
      status = obj.str("status"),
      requesterName = obj.strOrNull("requesterName", "requester_name"),
      requesterMobile = obj.strOrNull("requesterMobile", "requester_mobile"),
      requesterEmail = obj.strOrNull("requesterEmail", "requester_email"),
      requesterAddress = obj.strOrNull("requesterAddress", "requester_address"),
      jurisdictionId = obj.strOrNull("jurisdictionId", "jurisdiction_id"),
      jurisdictionName = obj.str("jurisdictionName", "jurisdiction_name").ifBlank { officeObj?.str("jurisdictionName") ?: "" },
      categoryId = obj.strOrNull("categoryId", "category_id"),
      categoryName = obj.str("categoryName", "category_name"),
      priorityId = obj.strOrNull("priorityId", "priority_id"),
      priorityName = obj.str("priorityName", "priority_name"),
      currentAssigneeId = obj.strOrNull("currentAssigneeId", "current_assignee_id"),
      assigneeName = obj.strOrNull("assigneeName", "assignee_name"),
      designationName = obj.strOrNull("designationName", "designation_name") ?: officeObj?.strOrNull("designationName"),
      assignedOfficeLabel = assignedOfficeLabel,
      incidentDate = obj.strOrNull("incidentDate", "incident_date"),
      location = obj.strOrNull("location"),
      slaDueAt = obj.strOrNull("slaDueAt", "sla_due_at"),
      createdAt = obj.strOrNull("createdAt", "created_at"),
      updatedAt = obj.strOrNull("updatedAt", "updated_at"),
      resolutionSummary = obj.strOrNull("resolutionSummary", "resolution_summary"),
      closureSummary = obj.strOrNull("closureSummary", "closure_summary"),
      escalationLevel = obj.intVal("escalationLevel", "escalation_level"),
      hasUnreadCitizenUpdate = obj.boolVal("hasUnreadCitizenUpdate", "has_unread_citizen_update"),
      citizenUpdateAckAt = obj.strOrNull("citizenUpdateAckAt", "citizen_update_ack_at"),
      history = history,
      remarks = remarks,
      documents = documents,
      transfers = transfers,
      pendingTransferRequest = pendingTr,
      escalations = escalations,
      upcomingHearings = hearings,
      finalOrders = orders,
    )
  }

  fun parseNotification(obj: JSONObject): NotificationModel = NotificationModel(
    id = obj.str("id"),
    eventCode = obj.str("eventCode", "event_code"),
    title = obj.str("title").ifBlank { "Grievance Update" },
    message = obj.str("message"),
    channel = obj.str("channel").ifBlank { "IN_APP" },
    deliveryStatus = obj.str("deliveryStatus", "delivery_status").ifBlank { "SENT" },
    readAt = obj.strOrNull("readAt", "read_at"),
    createdAt = obj.strOrNull("createdAt", "created_at"),
    grievanceId = obj.strOrNull("grievanceId", "grievance_id"),
  )

  fun parsePublicDashboard(obj: JSONObject): PublicDashboardModel {
    val m = obj.optJSONObject("metrics") ?: JSONObject()
    val recent = obj.optJSONArray("recent").toObjectList().map(::parseCaseSummary)
    return PublicDashboardModel(
      total = m.intVal("total"),
      pending = m.intVal("pending"),
      resolved = m.intVal("resolved"),
      closed = m.intVal("closed"),
      reopened = m.intVal("reopened"),
      recent = recent,
    )
  }

  fun parseInternalDashboard(obj: JSONObject): InternalDashboardModel {
    val m = obj.optJSONObject("metrics") ?: JSONObject()
    val legal = obj.optJSONObject("legalMetrics")
    val hearing = obj.optJSONObject("hearingMetrics")
    val comp = obj.optJSONObject("complianceMetrics")
    return InternalDashboardModel(
      total = m.intVal("total"),
      open = m.intVal("open"),
      assigned = m.intVal("assigned"),
      inProgress = m.intVal("inProgress"),
      resolved = m.intVal("resolved"),
      closed = m.intVal("closed"),
      transferred = m.intVal("transferred"),
      escalated = m.intVal("escalated"),
      slaBreached = m.intVal("slaBreached"),
      nearBreach = m.intVal("nearBreach"),
      byStatus = obj.optJSONArray("byStatus").toObjectList().map { NamedMetric(it.str("name"), it.intVal("value")) },
      byCategory = obj.optJSONArray("byCategory").toObjectList().map { NamedMetric(it.str("name"), it.intVal("value")) },
      byPriority = obj.optJSONArray("byPriority").toObjectList().map { NamedMetric(it.str("name"), it.intVal("value")) },
      districts = obj.optJSONArray("districtData").toObjectList().map {
        NamedMetric(it.str("jurisdictionName", "name"), it.intVal("count", "total"), it.intVal("resolved"))
      },
      officerPerformance = obj.optJSONArray("officerPerformance").toObjectList().map {
        NamedMetric(it.str("officer", "name"), it.intVal("assigned"), it.intVal("disposed"))
      },
      recent = obj.optJSONArray("recent").toObjectList().map(::parseCaseSummary),
      legalTotal = legal?.intOrNull("total"),
      legalActive = legal?.intOrNull("active"),
      hearingUpcoming = hearing?.intOrNull("upcoming"),
      hearingCompleted = hearing?.intOrNull("completed"),
      complianceActive = comp?.intOrNull("active"),
      complianceOverdue = comp?.intOrNull("overdue"),
      complianceContempt = comp?.intOrNull("contemptCandidates"),
    )
  }

  fun parseCauseList(arr: JSONArray?): List<CauseListHearing> = arr.toObjectList().map {
    CauseListHearing(
      id = it.str("id"),
      legalCaseId = it.str("legalCaseId", "legal_case_id"),
      caseNumber = it.str("caseNumber", "case_number"),
      caseTitle = it.str("caseTitle", "case_title"),
      title = it.str("title"),
      agenda = it.strOrNull("agenda"),
      scheduledAt = it.str("scheduledAt", "scheduled_at"),
      durationMinutes = it.intVal("durationMinutes", "duration_minutes", default = 60),
      mode = it.str("mode").ifBlank { "PHYSICAL" },
      venue = it.strOrNull("venue"),
      meetingProvider = it.str("meetingProvider", "meeting_provider").ifBlank { "NONE" },
      meetingLink = it.strOrNull("meetingLink", "meeting_link"),
      status = it.str("status").ifBlank { "SCHEDULED" },
      jurisdictionName = it.strOrNull("jurisdictionName", "jurisdiction_name"),
    )
  }

  fun parseLegalCases(arr: JSONArray?): List<LegalCaseSummary> = arr.toObjectList().map {
    LegalCaseSummary(
      id = it.str("id"),
      caseNumber = it.str("caseNumber", "case_number"),
      title = it.str("title"),
      caseType = it.str("caseType", "case_type"),
      courtName = it.strOrNull("courtName", "court_name"),
      petitioner = it.strOrNull("petitioner"),
      respondent = it.strOrNull("respondent"),
      status = it.str("status").ifBlank { "OPEN" },
      jurisdictionId = it.str("jurisdictionId", "jurisdiction_id"),
      jurisdictionName = it.str("jurisdictionName", "jurisdiction_name"),
      assigneeName = it.strOrNull("assigneeName", "assignee_name"),
      hearingCount = it.intVal("hearingCount", "hearing_count"),
      nextHearingAt = it.strOrNull("nextHearingAt", "next_hearing_at"),
    )
  }

  fun parseLegalCaseDetail(obj: JSONObject): LegalCaseDetailModel = LegalCaseDetailModel(
    id = obj.str("id"),
    caseNumber = obj.str("caseNumber", "case_number"),
    title = obj.str("title"),
    caseType = obj.str("caseType", "case_type"),
    courtName = obj.strOrNull("courtName", "court_name"),
    filingDate = obj.strOrNull("filingDate", "filing_date"),
    petitioner = obj.strOrNull("petitioner"),
    respondent = obj.strOrNull("respondent"),
    contactMobile = obj.strOrNull("contactMobile", "contact_mobile"),
    description = obj.str("description"),
    status = obj.str("status").ifBlank { "OPEN" },
    jurisdictionId = obj.str("jurisdictionId", "jurisdiction_id"),
    jurisdictionName = obj.str("jurisdictionName", "jurisdiction_name"),
    hearings = parseCauseList(obj.optJSONArray("hearings")),
    proceedings = obj.optJSONArray("proceedings").toObjectList().map {
      CaseProceedingModel(
        id = it.str("id"),
        hearingId = it.strOrNull("hearingId", "hearing_id"),
        note = it.str("note"),
        createdByName = it.strOrNull("createdByName", "created_by_name"),
        createdAt = it.strOrNull("createdAt", "created_at"),
      )
    },
    orders = obj.optJSONArray("orders").toObjectList().map {
      CaseOrderModel(
        id = it.str("id"),
        orderNumber = it.strOrNull("orderNumber", "order_number"),
        orderType = it.str("orderType", "order_type"),
        orderDate = it.str("orderDate", "order_date"),
        title = it.str("title"),
        summary = it.str("summary"),
        createdByName = it.strOrNull("createdByName", "created_by_name"),
      )
    },
  )

  fun parseNotices(arr: JSONArray?): List<NoticeSummary> = arr.toObjectList().map {
    NoticeSummary(
      id = it.str("id"),
      noticeNumber = it.str("noticeNumber", "notice_number"),
      noticeType = it.str("noticeType", "notice_type"),
      subject = it.str("subject"),
      status = it.str("status"),
      jurisdictionName = it.str("jurisdictionName", "jurisdiction_name"),
      caseNumber = it.strOrNull("caseNumber", "case_number"),
      grievanceReference = it.strOrNull("grievanceReference", "grievance_reference"),
      recipientCount = it.intVal("recipientCount", "recipient_count"),
      createdAt = it.strOrNull("createdAt", "created_at"),
    )
  }

  fun parseNoticeDetail(obj: JSONObject): NoticeDetailModel {
    val n = obj.optJSONObject("notice") ?: obj
    return NoticeDetailModel(
      id = n.str("id"),
      noticeNumber = n.str("noticeNumber", "notice_number"),
      noticeType = n.str("noticeType", "notice_type"),
      subject = n.str("subject"),
      body = n.str("body"),
      status = n.str("status"),
      jurisdictionName = n.str("jurisdictionName", "jurisdiction_name"),
      recipients = obj.optJSONArray("recipients").toObjectList().map {
        NoticeRecipientModel(
          id = it.str("id"),
          recipientType = it.str("recipientType", "recipient_type"),
          name = it.str("name"),
          mobile = it.strOrNull("mobile"),
          email = it.strOrNull("email"),
          status = it.str("status").ifBlank { "PREPARED" },
        )
      },
      deliveryCount = obj.optJSONArray("deliveries")?.length() ?: 0,
    )
  }

  fun parseNoticeTemplates(arr: JSONArray?): List<NoticeTemplateItem> = arr.toObjectList().map {
    NoticeTemplateItem(
      id = it.str("id"),
      code = it.str("code"),
      name = it.str("name"),
      noticeType = it.str("noticeType", "notice_type"),
      subjectTemplate = it.str("subjectTemplate", "subject_template"),
      bodyTemplate = it.str("bodyTemplate", "body_template"),
    )
  }

  fun parseFileMovements(arr: JSONArray?): List<FileMovementSummary> = arr.toObjectList().map { parseFileMovement(it) }

  fun parseFileMovement(it: JSONObject): FileMovementSummary = FileMovementSummary(
    id = it.str("id"),
    fileReference = it.str("fileReference", "file_reference"),
    grievanceReference = it.strOrNull("grievanceReference", "grievance_reference"),
    caseNumber = it.strOrNull("caseNumber", "case_number"),
    fromSection = it.strOrNull("fromSection", "from_section"),
    toSection = it.str("toSection", "to_section"),
    currentHolderName = it.strOrNull("currentHolderName", "current_holder_name"),
    status = it.str("status").ifBlank { "IN_TRANSIT" },
    purpose = it.str("purpose"),
    remarks = it.strOrNull("remarks"),
    dispatchedAt = it.strOrNull("dispatchedAt", "dispatched_at"),
    receivedAt = it.strOrNull("receivedAt", "received_at"),
  )

  fun parseFileMovementDetail(obj: JSONObject): FileMovementDetailModel {
    val movement = parseFileMovement(obj.optJSONObject("movement") ?: obj)
    val trail = obj.optJSONArray("trail").toObjectList().map(::parseFileMovement)
    return FileMovementDetailModel(movement = movement, trail = trail)
  }

  fun parseRepoDocuments(arr: JSONArray?): List<RepoDocumentSummary> = arr.toObjectList().map(::parseRepoDocument)

  fun parseRepoDocument(it: JSONObject): RepoDocumentSummary = RepoDocumentSummary(
    id = it.str("id"),
    documentNumber = it.str("documentNumber", "document_number"),
    title = it.str("title"),
    category = it.str("category"),
    visibility = it.str("visibility").ifBlank { "INTERNAL" },
    currentVersion = it.intVal("currentVersion", "current_version", default = 1),
    originalName = it.str("originalName", "original_name"),
    mimeType = it.str("mimeType", "mime_type").ifBlank { "application/octet-stream" },
    sizeBytes = it.longVal("sizeBytes", "size_bytes"),
    scanStatus = it.str("scanStatus", "scan_status").ifBlank { "CLEAN" },
    jurisdictionName = it.str("jurisdictionName", "jurisdiction_name"),
    createdAt = it.strOrNull("createdAt", "created_at"),
  )

  fun parseRepoDocumentDetail(obj: JSONObject): RepoDocumentDetailModel {
    val doc = parseRepoDocument(obj.optJSONObject("document") ?: obj)
    val versions = obj.optJSONArray("versions").toObjectList().map {
      RepoDocumentVersion(
        id = it.str("id"),
        versionNumber = it.intVal("versionNumber", "version_number", default = 1),
        originalName = it.str("originalName", "original_name"),
        sizeBytes = it.longVal("sizeBytes", "size_bytes"),
        scanStatus = it.str("scanStatus", "scan_status").ifBlank { "CLEAN" },
        createdAt = it.strOrNull("createdAt", "created_at"),
      )
    }
    return RepoDocumentDetailModel(doc = doc, versions = versions)
  }

  fun parseLegalDashboard(obj: JSONObject): LegalDashboardModel {
    val s = obj.optJSONObject("summary") ?: JSONObject()
    return LegalDashboardModel(
      totalCases = s.intVal("totalCases"),
      activeCases = s.intVal("activeCases"),
      pendingActions = s.intVal("pendingActions"),
      submittedOpinions = s.intVal("submittedOpinions"),
      cases = parseLegalCases(obj.optJSONArray("cases")),
      pendingActionsList = obj.optJSONArray("pendingActionsList").toObjectList().map {
        LegalActionModel(
          id = it.str("id"),
          legalCaseId = it.str("legalCaseId"),
          caseNumber = it.str("caseNumber"),
          actionType = it.str("actionType"),
          title = it.str("title"),
          dueDate = it.strOrNull("dueDate"),
          status = it.str("status"),
          progressPercentage = it.intVal("progressPercentage"),
          adviserName = it.str("adviserName"),
        )
      },
    )
  }

  fun parseLegalAdvisers(arr: JSONArray?): List<LegalAdviserModel> = arr.toObjectList().map {
    LegalAdviserModel(
      id = it.str("id"),
      adviserType = it.str("adviserType", "adviser_type"),
      name = it.str("name"),
      enrollmentNumber = it.strOrNull("enrollmentNumber", "enrollment_number"),
      specialization = it.strOrNull("specialization"),
      mobile = it.strOrNull("mobile"),
      email = it.strOrNull("email"),
      jurisdictionName = it.str("jurisdictionName", "jurisdiction_name"),
      activeAssignmentCount = it.intVal("activeAssignmentCount", "active_assignment_count"),
    )
  }

  fun parseLegalMgmtCaseDetail(obj: JSONObject): LegalManagementCaseDetailModel = LegalManagementCaseDetailModel(
    id = obj.str("id"),
    caseNumber = obj.str("caseNumber", "case_number"),
    title = obj.str("title"),
    status = obj.str("status"),
    assignments = obj.optJSONArray("legalAdvisers").toObjectList().map {
      LegalAssignmentModel(
        id = it.str("id"),
        adviserName = it.str("name"),
        adviserType = it.str("adviserType"),
        status = it.str("status"),
        progressPercentage = it.intVal("currentProgressPercentage"),
      )
    },
    opinions = obj.optJSONArray("legalOpinions").toObjectList().map {
      LegalOpinionModel(
        id = it.str("id"),
        adviserName = it.str("adviserName"),
        subject = it.str("subject"),
        opinionText = it.str("opinionText"),
        recommendation = it.strOrNull("recommendation"),
        status = it.str("status"),
      )
    },
    actions = obj.optJSONArray("legalActions").toObjectList().map {
      LegalActionModel(
        id = it.str("id"),
        legalCaseId = it.str("legalCaseId"),
        actionType = it.str("actionType"),
        title = it.str("title"),
        description = it.str("description"),
        dueDate = it.strOrNull("dueDate"),
        status = it.str("status"),
        progressPercentage = it.intVal("progressPercentage"),
        adviserName = it.str("adviserName"),
      )
    },
  )

  fun parseComplianceObligation(it: JSONObject): ComplianceObligationModel = ComplianceObligationModel(
    id = it.str("id"),
    complianceNumber = it.str("complianceNumber", "compliance_number"),
    legalCaseId = it.str("legalCaseId", "legal_case_id"),
    caseNumber = it.str("caseNumber", "case_number"),
    caseTitle = it.str("caseTitle", "case_title"),
    jurisdictionName = it.str("jurisdictionName", "jurisdiction_name"),
    sourceType = it.str("sourceType", "source_type"),
    title = it.str("title"),
    description = it.str("description"),
    obligatedPartyName = it.str("obligatedPartyName", "obligated_party_name"),
    dueDate = it.str("dueDate", "due_date"),
    priority = it.str("priority"),
    status = it.str("status"),
    escalationLevel = it.intVal("escalationLevel", "escalation_level"),
    contemptCandidate = it.boolVal("contemptCandidate", "contempt_candidate"),
    contemptReviewStatus = it.str("contemptReviewStatus", "contempt_review_status").ifBlank { "NOT_FLAGGED" },
  )

  fun parseComplianceDashboard(obj: JSONObject): ComplianceDashboardModel {
    val s = obj.optJSONObject("summary") ?: JSONObject()
    return ComplianceDashboardModel(
      total = s.intVal("total"),
      active = s.intVal("active"),
      dueSoon = s.intVal("dueSoon"),
      overdue = s.intVal("overdue"),
      escalated = s.intVal("escalated"),
      contemptCandidates = s.intVal("contemptCandidates"),
      risks = obj.optJSONArray("risks").toObjectList().map(::parseComplianceObligation),
    )
  }

  fun parseComplianceDetail(obj: JSONObject): ComplianceDetailModel {
    val ob = parseComplianceObligation(obj.optJSONObject("obligation") ?: obj)
    val atrs = obj.optJSONArray("actionTakenReports").toObjectList().map {
      ComplianceAtrModel(
        id = it.str("id"),
        reportNumber = it.str("reportNumber", "report_number"),
        reportText = it.str("reportText", "report_text"),
        complianceResult = it.str("complianceResult", "compliance_result"),
        status = it.str("status"),
        submittedByName = it.strOrNull("submittedByName", "submitted_by_name"),
        submittedAt = it.strOrNull("submittedAt", "submitted_at"),
        reviewerNote = it.strOrNull("reviewerNote", "reviewer_note"),
      )
    }
    val events = obj.optJSONArray("events").toObjectList().map {
      TimelineEntry(
        id = it.str("id"),
        eventType = it.str("eventType"),
        message = it.str("message"),
        createdAt = it.strOrNull("createdAt"),
      )
    }
    return ComplianceDetailModel(obligation = ob, atrs = atrs, events = events)
  }

  fun parseReportSummary(obj: JSONObject): ReportSummaryModel {
    val s = obj.optJSONObject("summary") ?: JSONObject()
    return ReportSummaryModel(
      total = s.intVal("total"),
      resolved = s.intVal("resolved"),
      breached = s.intVal("breached"),
      resolutionRate = s.doubleVal("resolutionRate"),
      byJurisdiction = obj.optJSONArray("byJurisdiction").toObjectList().map {
        NamedMetric(it.str("name"), it.intVal("total"), it.intVal("resolved"))
      },
      byCategory = obj.optJSONArray("byCategory").toObjectList().map {
        NamedMetric(it.str("name"), it.intVal("total"))
      },
    )
  }

  fun parseMisReport(obj: JSONObject): MisReportModel {
    val g = obj.optJSONObject("grievances") ?: JSONObject()
    val gs = g.optJSONObject("summary") ?: JSONObject()
    val lc = obj.optJSONObject("legalCases")
    val h = obj.optJSONObject("hearings")?.optJSONObject("summary")
    val c = obj.optJSONObject("compliance")
    return MisReportModel(
      period = obj.str("period").ifBlank { "month" },
      dateFrom = obj.str("dateFrom"),
      dateTo = obj.str("dateTo"),
      totalGrievances = gs.intVal("total"),
      disposedGrievances = gs.intVal("disposed", "resolved"),
      pendingGrievances = gs.intVal("pending"),
      slaBreached = gs.intVal("slaBreached", "breached"),
      byStatus = g.optJSONArray("byStatus").toObjectList().map { NamedMetric(it.str("name"), it.intVal("total")) },
      byJurisdiction = g.optJSONArray("byJurisdiction").toObjectList().map {
        NamedMetric(it.str("jurisdictionName", "name"), it.intVal("total"), it.intVal("disposed"))
      },
      byCategory = g.optJSONArray("byCategory").toObjectList().map {
        NamedMetric(it.str("categoryName", "name"), it.intVal("total"), it.intVal("disposed"))
      },
      legalCasesTotal = lc?.intOrNull("total"),
      hearingsUpcoming = h?.intOrNull("upcoming"),
      complianceOverdue = c?.intOrNull("overdue"),
    )
  }

  fun parseReportSchedules(arr: JSONArray?): List<ReportScheduleModel> = arr.toObjectList().map {
    ReportScheduleModel(
      id = it.str("id"),
      name = it.str("name"),
      reportType = it.str("reportType", "report_type"),
      format = it.str("format"),
      frequency = it.str("frequency"),
      recipientEmails = it.str("recipientEmails", "recipient_emails"),
      isActive = it.boolVal("isActive", "is_active", default = true),
      nextRunAt = it.strOrNull("nextRunAt", "next_run_at"),
    )
  }

  fun parseEligibleAssignees(arr: JSONArray?): List<EligibleAssignee> = arr.toObjectList().map {
    EligibleAssignee(
      id = it.str("id"),
      fullName = it.str("fullName", "full_name"),
      designationName = it.str("designationName", "designation_name"),
      openWorkload = it.intVal("openWorkload", "open_workload"),
    )
  }
}
