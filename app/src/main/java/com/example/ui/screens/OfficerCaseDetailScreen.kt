package com.example.ui.screens

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.expandVertically
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.shrinkVertically
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Comment
import androidx.compose.material.icons.filled.AttachFile
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.Download
import androidx.compose.material.icons.filled.EditNote
import androidx.compose.material.icons.filled.Event
import androidx.compose.material.icons.filled.ExpandLess
import androidx.compose.material.icons.filled.FolderCopy
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.MoreHoriz
import androidx.compose.material.icons.filled.NotificationsActive
import androidx.compose.material.icons.filled.PersonAdd
import androidx.compose.material.icons.filled.PhotoLibrary
import androidx.compose.material.icons.filled.RateReview
import androidx.compose.material.icons.filled.SwapHoriz
import androidx.compose.material.icons.filled.TaskAlt
import androidx.compose.material.icons.filled.UploadFile
import androidx.compose.material.icons.filled.WarningAmber
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.AssistChip
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.Checkbox
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.example.data.model.AppLookups
import com.example.data.model.CaseDetailModel
import com.example.data.model.EligibleAssignee
import com.example.data.model.FileMovementSummary
import com.example.data.model.LookupItem
import com.example.data.model.SelectedFile
import com.example.data.model.SessionState
import com.example.data.model.formatShortDate
import com.example.data.model.formatStatusLabel
import com.example.ui.components.AppTopTabBar
import com.example.ui.components.AppTopTabItem
import com.example.ui.components.CaseLifecycleStepper
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.StatusPill
import com.example.ui.components.TimelineSectionCard
import com.example.ui.components.adaptiveToneColors
import com.example.ui.components.appCardBorder
import com.example.ui.components.appCardShadow
import com.example.ui.components.readUriToSelectedFile

@Composable
fun OfficerCaseDetailScreen(
  session: SessionState,
  caseDetail: CaseDetailModel?,
  lookups: AppLookups,
  eligibleAssignees: List<EligibleAssignee>,
  transferDesignations: List<LookupItem>,
  transferEligibleAssignees: List<EligibleAssignee>,
  busy: Boolean,
  onLoadEligibleAssignees: (String) -> Unit,
  onLoadTransferDesignations: (String) -> Unit,
  onLoadTransferAssignees: (caseId: String, reqId: String) -> Unit,
  onAssign: (assigneeId: String, remarks: String) -> Unit,
  onUpdateStatus: (status: String, internalMsg: String, publicMsg: String) -> Unit,
  onAddRemark: (type: String, message: String) -> Unit,
  onRequestTransfer: (jurId: String, catId: String, desigId: String?, reason: String) -> Unit,
  onDirectTransfer: (jurId: String, catId: String, assigneeId: String?, reason: String, publicMsg: String) -> Unit,
  onDecideTransfer: (reqId: String, decision: String, assigneeId: String?, reason: String, publicMsg: String) -> Unit,
  onEscalate: (targetUserId: String?, reason: String, publicMsg: String) -> Unit,
  onResolve: (summary: String, publicMsg: String, sendForReview: Boolean) -> Unit,
  onReview: (decision: String, remarks: String, publicMsg: String) -> Unit,
  onClose: (summary: String, publicMsg: String) -> Unit,
  onAcknowledgeCitizenUpdate: () -> Unit,
  onUploadDocument: (visibility: String, docType: String, file: SelectedFile) -> Unit,
  onDownloadDocument: (docId: String, fileName: String) -> Unit,
  fileMovements: List<FileMovementSummary> = emptyList(),
  onOpenFileMovements: () -> Unit = {},
  onDispatchFile: (fileRef: String, fromSec: String, toSec: String, purpose: String, remarks: String) -> Unit = { _, _, _, _, _ -> },
) {
  if (caseDetail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) {
      LoadingStateCard("Loading case workspace…")
    }
    return
  }

  var activeTab by remember { mutableIntStateOf(0) }
  var showAssignDialog by remember { mutableStateOf(false) }
  var showStatusDialog by remember { mutableStateOf(false) }
  var showRemarkDialog by remember { mutableStateOf(false) }
  var showTransferReqDialog by remember { mutableStateOf(false) }
  var showDirectTransferDialog by remember { mutableStateOf(false) }
  var showDecideTransferDialog by remember { mutableStateOf(false) }
  var showEscalateDialog by remember { mutableStateOf(false) }
  var showResolveDialog by remember { mutableStateOf(false) }
  var showReviewDialog by remember { mutableStateOf(false) }
  var showCloseDialog by remember { mutableStateOf(false) }
  var showUploadDialog by remember { mutableStateOf(false) }
  var showDispatchFileDialog by remember { mutableStateOf(false) }

  val canAssign = session.hasAnyPermission("CASE_ASSIGN", "CASE_REASSIGN")
  val canUpdateStatus = session.hasPermission("CASE_UPDATE_STATUS")
  val canAddInternal = session.hasPermission("CASE_ADD_INTERNAL_REMARK")
  val canAddPublic = session.hasPermission("CASE_ADD_PUBLIC_REMARK")
  val canRequestTransfer = session.hasPermission("CASE_TRANSFER_REQUEST")
  val canDirectTransfer = session.hasPermission("CASE_TRANSFER")
  val canDecideTransfer = session.hasPermission("CASE_TRANSFER_DECIDE")
  val canEscalate = session.hasPermission("CASE_ESCALATE_MANUAL")
  val canResolve = session.hasPermission("CASE_RESOLVE")
  val canReview = session.hasPermission("CASE_REVIEW")
  val canClose = session.hasPermission("CASE_CLOSE")
  val canUploadDoc = session.hasPermission("CASE_UPLOAD_DOCUMENT")
  val canDownloadDoc = session.hasPermission("CASE_DOWNLOAD_DOCUMENT")
  val canDispatchFile = session.hasAnyPermission("FILE_MOVEMENT_MANAGE", "FILE_MOVEMENT_DISPATCH")

  val linkedMovements = remember(fileMovements, caseDetail.referenceNo) {
    fileMovements.filter {
      it.grievanceReference.equals(caseDetail.referenceNo, true) ||
        it.fileReference.contains(caseDetail.referenceNo, true)
    }
  }
  val transfersCount = caseDetail.transfers.size + if (caseDetail.pendingTransferRequest != null) 1 else 0
  val hearingsOrdersCount = caseDetail.upcomingHearings.size + caseDetail.finalOrders.size

  val topTabs = remember(caseDetail, linkedMovements.size, transfersCount, hearingsOrdersCount) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("timeline", "Timeline", caseDetail.history.size),
      AppTopTabItem("remarks", "Remarks", caseDetail.remarks.size),
      AppTopTabItem("documents", "Documents", caseDetail.documents.size),
      AppTopTabItem("transfers", "Transfers", transfersCount),
      AppTopTabItem("escalations", "Escalations", caseDetail.escalations.size),
      AppTopTabItem("file_movement", "File Movement", linkedMovements.size),
      AppTopTabItem("hearings", "Hearings & Orders", hearingsOrdersCount),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("officer_case_detail_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "officer_case_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
    // Summary Header Card
    item {
      val (amberBg, amberFg) = adaptiveToneColors("amber")
      val (redBg, redFg) = adaptiveToneColors("red")
      val (blueBg, blueFg) = adaptiveToneColors("blue")
      val headerShape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = headerShape),
        shape = headerShape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically,
          ) {
            Text(
              text = caseDetail.referenceNo,
              style = MaterialTheme.typography.titleSmall,
              color = MaterialTheme.colorScheme.primary,
              fontWeight = FontWeight.Bold,
            )
            StatusPill(caseDetail.status)
          }
          Text(caseDetail.title, style = MaterialTheme.typography.titleLarge)
          Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.horizontalScroll(rememberScrollState())) {
            if (caseDetail.priorityName.isNotBlank()) {
              Surface(color = amberBg, shape = RoundedCornerShape(8.dp)) {
                Text(
                  text = "Priority: ${caseDetail.priorityName}",
                  color = amberFg,
                  style = MaterialTheme.typography.labelSmall,
                  modifier = Modifier.padding(horizontal = 8.dp, vertical = 4.dp),
                )
              }
            }
            if (caseDetail.escalationLevel > 0) {
              Surface(color = redBg, shape = RoundedCornerShape(8.dp)) {
                Text(
                  text = "Escalation Level ${caseDetail.escalationLevel}",
                  color = redFg,
                  style = MaterialTheme.typography.labelSmall,
                  modifier = Modifier.padding(horizontal = 8.dp, vertical = 4.dp),
                )
              }
            }
            if (!caseDetail.slaDueAt.isNullOrBlank()) {
              Surface(color = blueBg, shape = RoundedCornerShape(8.dp)) {
                Text(
                  text = "SLA Due: ${formatShortDate(caseDetail.slaDueAt)}",
                  color = blueFg,
                  style = MaterialTheme.typography.labelSmall,
                  modifier = Modifier.padding(horizontal = 8.dp, vertical = 4.dp),
                )
              }
            }
          }
          HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
          OfficerMetaRow("Jurisdiction", caseDetail.jurisdictionName.ifBlank { "—" })
          OfficerMetaRow("Category", caseDetail.categoryName.ifBlank { "—" })
          OfficerMetaRow(
            "Assigned Officer",
            listOfNotNull(caseDetail.assigneeName, caseDetail.designationName).joinToString(" · ").ifBlank { "Unassigned" },
          )
          OfficerMetaRow("Filed On", formatShortDate(caseDetail.createdAt))
        }
      }
    }

    // Visual Case Lifecycle Progress Stepper
    item {
      CaseLifecycleStepper(status = caseDetail.status)
    }

    // Citizen Update Alert Banner
    if (caseDetail.hasUnreadCitizenUpdate) {
      item {
        val (blueBg, blueFg) = adaptiveToneColors("blue")
        Surface(
          color = blueBg,
          shape = RoundedCornerShape(16.dp),
          shadowElevation = 4.dp,
          border = BorderStroke(1.dp, blueFg.copy(alpha = 0.32f)),
          modifier = Modifier.fillMaxWidth(),
        ) {
          Row(
            modifier = Modifier.padding(14.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(10.dp),
          ) {
            Icon(Icons.Default.NotificationsActive, contentDescription = null, tint = blueFg)
            Column(modifier = Modifier.weight(1f)) {
              Text("Citizen updated this grievance", style = MaterialTheme.typography.labelLarge, color = blueFg)
              Text("Review the updated details or uploaded evidence and acknowledge.", style = MaterialTheme.typography.bodySmall)
            }
            TextButton(
              onClick = onAcknowledgeCitizenUpdate,
              enabled = !busy,
              modifier = Modifier.testTag("officer_ack_citizen_update"),
            ) {
              Text("Acknowledge")
            }
          }
        }
      }
    }

    // Pending Transfer Request Banner
    caseDetail.pendingTransferRequest?.let { pending ->
      item {
        val (purpleBg, purpleFg) = adaptiveToneColors("purple")
        Surface(
          color = purpleBg,
          shape = RoundedCornerShape(16.dp),
          shadowElevation = 4.dp,
          border = BorderStroke(1.dp, purpleFg.copy(alpha = 0.35f)),
          modifier = Modifier.fillMaxWidth(),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              Icon(Icons.Default.SwapHoriz, contentDescription = null, tint = purpleFg)
              Text("Pending Transfer Request", style = MaterialTheme.typography.titleSmall, color = purpleFg)
            }
            Text(
              text = "Target: ${pending.requestedToJurisdictionName ?: "Same Jurisdiction"} · ${pending.requestedToCategoryName ?: "Same Category"}",
              style = MaterialTheme.typography.bodySmall,
            )
            if (!pending.requestedTargetDesignationName.isNullOrBlank()) {
              Text("Requested Designation: ${pending.requestedTargetDesignationName}", style = MaterialTheme.typography.bodySmall)
            }
            if (pending.requestReason.isNotBlank()) {
              Text("Reason: ${pending.requestReason}", style = MaterialTheme.typography.bodySmall)
            }
            if (canDecideTransfer || pending.approverId == session.user.id) {
              Button(
                onClick = {
                  onLoadTransferAssignees(caseDetail.id, pending.id)
                  showDecideTransferDialog = true
                },
                enabled = !busy,
                shape = RoundedCornerShape(10.dp),
                modifier = Modifier.testTag("officer_decide_transfer_btn"),
              ) {
                Text("Review & Decide Transfer")
              }
            }
          }
        }
      }
    }

    // Modern In-Page Officer Action Deck (2–3 primary actions + inline expandable More menu)
    item {
      var moreActionsExpanded by remember(caseDetail.id) { mutableStateOf(false) }

      val actionItems = buildList {
        if (canAssign) {
          add(
            OfficerQuickAction(
              id = "assign",
              label = if (caseDetail.currentAssigneeId == null) "Assign Officer" else "Reassign Officer",
              shortLabel = if (caseDetail.currentAssigneeId == null) "Assign" else "Reassign",
              icon = Icons.Default.PersonAdd,
              tone = "blue",
              testTag = "action_assign",
              onClick = {
                onLoadEligibleAssignees(caseDetail.jurisdictionId ?: session.user.jurisdictionId.orEmpty())
                showAssignDialog = true
              },
            ),
          )
        }
        if (canUpdateStatus) {
          add(
            OfficerQuickAction(
              id = "status",
              label = "Update Status",
              shortLabel = "Status",
              icon = Icons.Default.EditNote,
              tone = "purple",
              testTag = "action_status",
              onClick = { showStatusDialog = true },
            ),
          )
        }
        if (canAddInternal || canAddPublic) {
          add(
            OfficerQuickAction(
              id = "remark",
              label = "Add Remark",
              shortLabel = "Remark",
              icon = Icons.AutoMirrored.Filled.Comment,
              tone = "blue",
              testTag = "action_remark",
              onClick = { showRemarkDialog = true },
            ),
          )
        }
        if (canResolve) {
          add(
            OfficerQuickAction(
              id = "resolve",
              label = "Resolve Case",
              shortLabel = "Resolve",
              icon = Icons.Default.TaskAlt,
              tone = "green",
              testTag = "action_resolve",
              onClick = { showResolveDialog = true },
            ),
          )
        }
        if (canRequestTransfer) {
          add(
            OfficerQuickAction(
              id = "transfer_req",
              label = "Request Transfer",
              shortLabel = "Req Transfer",
              icon = Icons.Default.SwapHoriz,
              tone = "amber",
              testTag = "action_transfer_request",
              onClick = {
                onLoadTransferDesignations(caseDetail.id)
                showTransferReqDialog = true
              },
            ),
          )
        }
        if (canDirectTransfer) {
          add(
            OfficerQuickAction(
              id = "direct_transfer",
              label = "Direct Transfer",
              shortLabel = "Transfer",
              icon = Icons.Default.SwapHoriz,
              tone = "amber",
              testTag = "action_direct_transfer",
              onClick = {
                onLoadEligibleAssignees(caseDetail.jurisdictionId ?: session.user.jurisdictionId.orEmpty())
                showDirectTransferDialog = true
              },
            ),
          )
        }
        if (canEscalate) {
          add(
            OfficerQuickAction(
              id = "escalate",
              label = "Escalate Case",
              shortLabel = "Escalate",
              icon = Icons.Default.WarningAmber,
              tone = "red",
              testTag = "action_escalate",
              onClick = {
                onLoadEligibleAssignees(caseDetail.jurisdictionId ?: session.user.jurisdictionId.orEmpty())
                showEscalateDialog = true
              },
            ),
          )
        }
        if (canReview) {
          add(
            OfficerQuickAction(
              id = "review",
              label = "Review Resolution",
              shortLabel = "Review",
              icon = Icons.Default.RateReview,
              tone = "blue",
              testTag = "action_review",
              onClick = { showReviewDialog = true },
            ),
          )
        }
        if (canClose) {
          add(
            OfficerQuickAction(
              id = "close",
              label = "Close Grievance",
              shortLabel = "Close",
              icon = Icons.Default.CheckCircle,
              tone = "green",
              testTag = "action_close",
              onClick = { showCloseDialog = true },
            ),
          )
        }
        if (canUploadDoc) {
          add(
            OfficerQuickAction(
              id = "upload",
              label = "Upload Document",
              shortLabel = "Upload",
              icon = Icons.Default.UploadFile,
              tone = "purple",
              testTag = "action_upload_doc",
              onClick = { showUploadDialog = true },
            ),
          )
        }
      }

      if (actionItems.isNotEmpty()) {
        val showMore = actionItems.size > 3
        val primaryActions = if (showMore) actionItems.take(2) else actionItems
        val overflowActions = if (showMore) actionItems.drop(2) else emptyList()
        val deckShape = RoundedCornerShape(18.dp)

        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = deckShape),
          shape = deckShape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Row(
              modifier = Modifier.fillMaxWidth(),
              horizontalArrangement = Arrangement.SpaceBetween,
              verticalAlignment = Alignment.CenterVertically,
            ) {
              Text(
                "OFFICER ACTIONS",
                style = MaterialTheme.typography.labelSmall,
                fontWeight = FontWeight.Bold,
                color = MaterialTheme.colorScheme.primary,
              )
              Text(
                "${actionItems.size} available",
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
              )
            }

            Row(
              modifier = Modifier.fillMaxWidth(),
              horizontalArrangement = Arrangement.spacedBy(8.dp),
            ) {
              primaryActions.forEachIndexed { idx, action ->
                val isPrimaryCta = idx == 0
                val (toneBg, toneFg) = adaptiveToneColors(action.tone)
                Surface(
                  modifier = Modifier
                    .weight(1f)
                    .heightIn(min = 48.dp)
                    .clip(RoundedCornerShape(14.dp))
                    .clickable(enabled = !busy) {
                      moreActionsExpanded = false
                      action.onClick()
                    }
                    .testTag(action.testTag),
                  shape = RoundedCornerShape(14.dp),
                  color = if (isPrimaryCta) MaterialTheme.colorScheme.primary else toneBg,
                  border = if (isPrimaryCta) null else BorderStroke(1.dp, toneFg.copy(alpha = 0.25f)),
                ) {
                  Row(
                    modifier = Modifier.padding(horizontal = 10.dp, vertical = 12.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.Center,
                  ) {
                    Icon(
                      imageVector = action.icon,
                      contentDescription = null,
                      tint = if (isPrimaryCta) MaterialTheme.colorScheme.onPrimary else toneFg,
                      modifier = Modifier.size(18.dp),
                    )
                    Spacer(Modifier.width(6.dp))
                    Text(
                      text = action.shortLabel,
                      style = MaterialTheme.typography.labelLarge,
                      fontWeight = FontWeight.SemiBold,
                      color = if (isPrimaryCta) MaterialTheme.colorScheme.onPrimary else toneFg,
                      maxLines = 1,
                      overflow = TextOverflow.Ellipsis,
                    )
                  }
                }
              }

              if (showMore) {
                Surface(
                  modifier = Modifier
                    .heightIn(min = 48.dp)
                    .clip(RoundedCornerShape(14.dp))
                    .clickable(enabled = !busy) { moreActionsExpanded = !moreActionsExpanded }
                    .testTag("officer_actions_more_btn"),
                  shape = RoundedCornerShape(14.dp),
                  color = if (moreActionsExpanded) {
                    MaterialTheme.colorScheme.primaryContainer
                  } else {
                    MaterialTheme.colorScheme.surfaceContainerHigh
                  },
                  border = BorderStroke(
                    1.dp,
                    if (moreActionsExpanded) MaterialTheme.colorScheme.primary.copy(alpha = 0.45f)
                    else MaterialTheme.colorScheme.outline.copy(alpha = 0.35f),
                  ),
                ) {
                  Row(
                    modifier = Modifier.padding(horizontal = 12.dp, vertical = 12.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(5.dp),
                  ) {
                    Icon(
                      imageVector = if (moreActionsExpanded) Icons.Default.ExpandLess else Icons.Default.MoreHoriz,
                      contentDescription = if (moreActionsExpanded) "Hide more actions" else "Show more actions",
                      tint = MaterialTheme.colorScheme.primary,
                      modifier = Modifier.size(18.dp),
                    )
                    Text(
                      text = if (moreActionsExpanded) "Less" else "More",
                      style = MaterialTheme.typography.labelLarge,
                      fontWeight = FontWeight.SemiBold,
                      color = MaterialTheme.colorScheme.primary,
                    )
                    if (!moreActionsExpanded) {
                      Surface(
                        shape = RoundedCornerShape(999.dp),
                        color = MaterialTheme.colorScheme.primary.copy(alpha = 0.14f),
                      ) {
                        Text(
                          text = "+${overflowActions.size}",
                          style = MaterialTheme.typography.labelSmall,
                          fontWeight = FontWeight.Bold,
                          color = MaterialTheme.colorScheme.primary,
                          modifier = Modifier.padding(horizontal = 6.dp, vertical = 2.dp),
                        )
                      }
                    }
                  }
                }
              }
            }

            // Modern in-page expandable action menu
            AnimatedVisibility(
              visible = moreActionsExpanded && overflowActions.isNotEmpty(),
              enter = fadeIn() + expandVertically(),
              exit = fadeOut() + shrinkVertically(),
            ) {
              Surface(
                modifier = Modifier.fillMaxWidth().testTag("officer_actions_more_menu"),
                shape = RoundedCornerShape(14.dp),
                color = MaterialTheme.colorScheme.surfaceContainerLow,
                border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.28f)),
              ) {
                Column(
                  modifier = Modifier.padding(10.dp),
                  verticalArrangement = Arrangement.spacedBy(8.dp),
                ) {
                  overflowActions.chunked(2).forEach { rowItems ->
                    Row(
                      modifier = Modifier.fillMaxWidth(),
                      horizontalArrangement = Arrangement.spacedBy(8.dp),
                    ) {
                      rowItems.forEach { action ->
                        val (toneBg, toneFg) = adaptiveToneColors(action.tone)
                        Surface(
                          modifier = Modifier
                            .weight(1f)
                            .heightIn(min = 52.dp)
                            .clip(RoundedCornerShape(12.dp))
                            .clickable(enabled = !busy) {
                              moreActionsExpanded = false
                              action.onClick()
                            }
                            .testTag(action.testTag),
                          shape = RoundedCornerShape(12.dp),
                          color = MaterialTheme.colorScheme.surface,
                          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.22f)),
                        ) {
                          Row(
                            modifier = Modifier.padding(horizontal = 10.dp, vertical = 10.dp),
                            verticalAlignment = Alignment.CenterVertically,
                            horizontalArrangement = Arrangement.spacedBy(8.dp),
                          ) {
                            Box(
                              modifier = Modifier
                                .size(30.dp)
                                .clip(RoundedCornerShape(9.dp))
                                .background(toneBg),
                              contentAlignment = Alignment.Center,
                            ) {
                              Icon(
                                imageVector = action.icon,
                                contentDescription = null,
                                tint = toneFg,
                                modifier = Modifier.size(16.dp),
                              )
                            }
                            Text(
                              text = action.label,
                              style = MaterialTheme.typography.labelMedium,
                              fontWeight = FontWeight.SemiBold,
                              color = MaterialTheme.colorScheme.onSurface,
                              maxLines = 2,
                              overflow = TextOverflow.Ellipsis,
                              modifier = Modifier.weight(1f),
                            )
                          }
                        }
                      }
                      if (rowItems.size == 1) {
                        Spacer(Modifier.weight(1f))
                      }
                    }
                  }
                }
              }
            }
          }
        }
      }
    }

    // Tab Body
    when (activeTab) {
      0 -> {
        item {
          val shape = RoundedCornerShape(18.dp)
          Card(
            modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
            shape = shape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
              Text("Grievance Narrative", style = MaterialTheme.typography.titleMedium)
              Text(caseDetail.description.ifBlank { "No narrative provided." }, style = MaterialTheme.typography.bodyMedium)
              HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
              Text("Citizen Details", style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
              OfficerMetaRow("Name", caseDetail.requesterName ?: "—")
              OfficerMetaRow("Mobile", caseDetail.requesterMobile ?: "—")
              if (!caseDetail.requesterEmail.isNullOrBlank()) OfficerMetaRow("Email", caseDetail.requesterEmail)
              if (!caseDetail.requesterAddress.isNullOrBlank()) OfficerMetaRow("Address", caseDetail.requesterAddress)
              if (!caseDetail.location.isNullOrBlank()) OfficerMetaRow("Incident Location", caseDetail.location)
              if (!caseDetail.incidentDate.isNullOrBlank()) OfficerMetaRow("Incident Date", formatShortDate(caseDetail.incidentDate))
            }
          }
        }
        if (!caseDetail.resolutionSummary.isNullOrBlank() || !caseDetail.closureSummary.isNullOrBlank()) {
          item {
            val (greenBg, greenFg) = adaptiveToneColors("green")
            val shape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = greenBg),
              border = BorderStroke(1.dp, greenFg.copy(alpha = 0.3f)),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                Text("Resolution & Closure Summary", style = MaterialTheme.typography.titleMedium, color = greenFg)
                caseDetail.resolutionSummary?.takeIf { it.isNotBlank() }?.let {
                  Text("Resolution: $it", style = MaterialTheme.typography.bodyMedium)
                }
                caseDetail.closureSummary?.takeIf { it.isNotBlank() }?.let {
                  Text("Closure: $it", style = MaterialTheme.typography.bodyMedium)
                }
              }
            }
          }
        }
        if (caseDetail.upcomingHearings.isNotEmpty() || caseDetail.finalOrders.isNotEmpty()) {
          item {
            val shape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                  Icon(Icons.Default.Gavel, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                  Text("Linked Hearings & Orders", style = MaterialTheme.typography.titleMedium)
                }
                caseDetail.upcomingHearings.forEach { h ->
                  Text("• ${h.title} (${formatShortDate(h.scheduledAt)}) · ${h.mode}", style = MaterialTheme.typography.bodySmall)
                }
                caseDetail.finalOrders.forEach { o ->
                  Text("• Order ${o.orderNumber ?: o.orderType}: ${o.title} (${formatShortDate(o.orderDate)})", style = MaterialTheme.typography.bodySmall)
                }
              }
            }
          }
        }
      }
      1 -> {
        item {
          TimelineSectionCard(title = "Audit & Status Timeline", entries = caseDetail.history)
        }
      }
      2 -> {
        if (caseDetail.remarks.isEmpty()) {
          item {
            EmptyStateCard(
              title = "No remarks recorded",
              message = "Internal officer notes and public citizen updates will appear here.",
              actionLabel = if (canAddInternal || canAddPublic) "Add Remark" else null,
              onAction = if (canAddInternal || canAddPublic) ({ showRemarkDialog = true }) else null,
            )
          }
        } else {
          item {
            Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
              caseDetail.remarks.forEach { r ->
                val isInternalRemark = r.remarkType.equals("INTERNAL", ignoreCase = true)
                val (amberBg, amberFg) = adaptiveToneColors("amber")
                val (blueBg, blueFg) = adaptiveToneColors("blue")
                val remShape = RoundedCornerShape(16.dp)
                Card(
                  modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = remShape),
                  shape = remShape,
                  colors = CardDefaults.cardColors(
                    containerColor = if (isInternalRemark) amberBg else MaterialTheme.colorScheme.surface,
                  ),
                  border = if (isInternalRemark) appCardBorder(accent = amberFg) else appCardBorder(),
                ) {
                  Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                      Surface(
                        color = if (isInternalRemark) amberFg.copy(alpha = 0.14f) else blueBg,
                        shape = RoundedCornerShape(8.dp),
                      ) {
                        Text(
                          text = if (isInternalRemark) "INTERNAL NOTE" else "PUBLIC RESPONSE",
                          style = MaterialTheme.typography.labelSmall,
                          color = if (isInternalRemark) amberFg else blueFg,
                          modifier = Modifier.padding(horizontal = 8.dp, vertical = 3.dp),
                        )
                      }
                      Text(formatShortDate(r.createdAt), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                    Text(r.message, style = MaterialTheme.typography.bodyMedium)
                    if (!r.createdByName.isNullOrBlank()) {
                      Text("By ${r.createdByName}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                  }
                }
              }
            }
          }
        }
      }
      3 -> {
        if (caseDetail.documents.isEmpty()) {
          item {
            EmptyStateCard(
              title = "No attached documents",
              message = "Citizen evidence and internal officer reports appear here.",
              actionLabel = if (canUploadDoc) "Upload Document" else null,
              onAction = if (canUploadDoc) ({ showUploadDialog = true }) else null,
            )
          }
        } else {
          item {
            Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
              caseDetail.documents.forEach { doc ->
                val docShape = RoundedCornerShape(16.dp)
                Card(
                  modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = docShape),
                  shape = docShape,
                  colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                  border = appCardBorder(),
                ) {
                  Row(
                    modifier = Modifier.fillMaxWidth().padding(14.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp),
                  ) {
                    Icon(Icons.Default.Description, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                    Column(modifier = Modifier.weight(1f)) {
                      Text(doc.originalName, style = MaterialTheme.typography.titleSmall)
                      Text(
                        "${doc.documentType} · ${doc.visibility} · ${(doc.sizeBytes / 1024).coerceAtLeast(1)} KB",
                        style = MaterialTheme.typography.bodySmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                      )
                    }
                    if (canDownloadDoc) {
                      IconButton(
                        onClick = { onDownloadDocument(doc.id, doc.originalName) },
                        modifier = Modifier.testTag("download_doc_${doc.id}"),
                      ) {
                        Icon(Icons.Default.Download, contentDescription = "Download document")
                      }
                    }
                  }
                }
              }
            }
          }
        }
      }
      4 -> {
        // TRANSFERS TAB
        item {
          Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
            if (caseDetail.pendingTransferRequest == null && caseDetail.transfers.isEmpty()) {
              EmptyStateCard(
                title = "No transfers recorded",
                message = "Pending transfer requests and completed jurisdiction transfers will appear here.",
              )
            } else {
              caseDetail.pendingTransferRequest?.let { pending ->
                val (purpleBg, purpleFg) = adaptiveToneColors("purple")
                val shape = RoundedCornerShape(16.dp)
                Card(
                  modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = shape),
                  shape = shape,
                  colors = CardDefaults.cardColors(containerColor = purpleBg),
                  border = BorderStroke(1.dp, purpleFg.copy(alpha = 0.35f)),
                ) {
                  Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Text("Pending Transfer Request (${pending.status})", style = MaterialTheme.typography.titleSmall, color = purpleFg, fontWeight = FontWeight.Bold)
                    Text("Requested by: ${pending.requestedByName ?: "Officer"}", style = MaterialTheme.typography.bodySmall)
                    Text("Target: ${pending.requestedToJurisdictionName ?: "Same"} · ${pending.requestedToCategoryName ?: "Same"}", style = MaterialTheme.typography.bodySmall)
                    if (pending.requestReason.isNotBlank()) Text("Reason: ${pending.requestReason}", style = MaterialTheme.typography.bodySmall)
                  }
                }
              }
              if (caseDetail.transfers.isNotEmpty()) {
                Text("Completed Transfers (${caseDetail.transfers.size})", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                caseDetail.transfers.forEach { tr ->
                  val trShape = RoundedCornerShape(16.dp)
                  Card(
                    modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = trShape),
                    shape = trShape,
                    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                    border = appCardBorder(),
                  ) {
                    Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                      Text(
                        "${tr.fromJurisdictionName ?: "Origin"} → ${tr.toJurisdictionName ?: "Destination"}",
                        style = MaterialTheme.typography.titleSmall,
                        fontWeight = FontWeight.SemiBold,
                      )
                      if (!tr.fromCategoryName.isNullOrBlank() || !tr.toCategoryName.isNullOrBlank()) {
                        Text("${tr.fromCategoryName ?: "—"} → ${tr.toCategoryName ?: "—"}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                      }
                      if (tr.reason.isNotBlank()) Text(tr.reason, style = MaterialTheme.typography.bodySmall)
                      Text(formatShortDate(tr.createdAt), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                  }
                }
              }
            }
          }
        }
      }
      5 -> {
        // ESCALATIONS TAB
        item {
          Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
            if (caseDetail.escalations.isEmpty()) {
              EmptyStateCard(
                title = "No escalations recorded",
                message = "Automatic SLA breaches and manual officer escalations will appear here.",
                actionLabel = if (canEscalate) "Escalate Case" else null,
                onAction = if (canEscalate) ({
                  onLoadEligibleAssignees(caseDetail.jurisdictionId ?: session.user.jurisdictionId.orEmpty())
                  showEscalateDialog = true
                }) else null,
              )
            } else {
              val (redBg, redFg) = adaptiveToneColors("red")
              Text("Escalation History (${caseDetail.escalations.size})", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
              caseDetail.escalations.forEach { esc ->
                val escShape = RoundedCornerShape(16.dp)
                Card(
                  modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = escShape),
                  shape = escShape,
                  colors = CardDefaults.cardColors(containerColor = redBg),
                  border = BorderStroke(1.dp, redFg.copy(alpha = 0.3f)),
                ) {
                  Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                    Text("Level ${esc.newLevel} · ${esc.escalationType}", style = MaterialTheme.typography.titleSmall, color = redFg, fontWeight = FontWeight.Bold)
                    Text(esc.reason, style = MaterialTheme.typography.bodySmall)
                    Text(formatShortDate(esc.createdAt), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  }
                }
              }
            }
          }
        }
      }
      6 -> {
        // FILE MOVEMENT TAB (matches CaseFileMovementsPanel.tsx)
        item {
          Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
              Text("Linked File Custody (${linkedMovements.size})", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
              Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                if (canDispatchFile) {
                  OutlinedButton(onClick = { showDispatchFileDialog = true }, shape = RoundedCornerShape(10.dp)) {
                    Text("Dispatch")
                  }
                }
                TextButton(onClick = onOpenFileMovements) { Text("All Files") }
              }
            }
            if (linkedMovements.isEmpty()) {
              EmptyStateCard(
                title = "No file movements for ${caseDetail.referenceNo}",
                message = "Physical/digital file custody transfers linked to this grievance will appear here.",
                actionLabel = if (canDispatchFile) "Dispatch File" else "Open File Register",
                onAction = if (canDispatchFile) ({ showDispatchFileDialog = true }) else onOpenFileMovements,
              )
            } else {
              linkedMovements.forEach { fm ->
                val fmShape = RoundedCornerShape(16.dp)
                Card(
                  modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = fmShape),
                  shape = fmShape,
                  colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                  border = appCardBorder(),
                ) {
                  Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(5.dp)) {
                    Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                      Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                        Icon(Icons.Default.FolderCopy, contentDescription = null, tint = MaterialTheme.colorScheme.primary, modifier = Modifier.size(18.dp))
                        Text(fm.fileReference, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                      }
                      StatusPill(fm.status)
                    }
                    Text("${fm.fromSection ?: "Origin"} → ${fm.toSection}", style = MaterialTheme.typography.bodyMedium, fontWeight = FontWeight.Medium)
                    Text("Purpose: ${fm.purpose}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    Text("Holder: ${fm.currentHolderName ?: "—"} · ${formatShortDate(fm.dispatchedAt)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  }
                }
              }
            }
          }
        }
      }
      else -> {
        // HEARINGS & ORDERS TAB
        item {
          Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
            if (caseDetail.upcomingHearings.isEmpty() && caseDetail.finalOrders.isEmpty()) {
              EmptyStateCard(
                title = "No linked hearings or orders",
                message = "Commission hearings and final orders tied to this grievance will appear here.",
              )
            } else {
              if (caseDetail.upcomingHearings.isNotEmpty()) {
                Text("Hearings (${caseDetail.upcomingHearings.size})", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                caseDetail.upcomingHearings.forEach { h ->
                  val hShape = RoundedCornerShape(16.dp)
                  Card(
                    modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = hShape),
                    shape = hShape,
                    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                    border = appCardBorder(),
                  ) {
                    Row(modifier = Modifier.padding(14.dp), horizontalArrangement = Arrangement.spacedBy(10.dp), verticalAlignment = Alignment.Top) {
                      Icon(Icons.Default.Event, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                      Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                          Text("${h.caseNumber} · ${h.title}", style = MaterialTheme.typography.titleSmall, modifier = Modifier.weight(1f))
                          StatusPill(h.status)
                        }
                        Text("${formatShortDate(h.scheduledAt)} · ${h.mode}${h.venue?.let { " · $it" } ?: ""}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                      }
                    }
                  }
                }
              }
              if (caseDetail.finalOrders.isNotEmpty()) {
                Text("Orders (${caseDetail.finalOrders.size})", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                caseDetail.finalOrders.forEach { o ->
                  val oShape = RoundedCornerShape(16.dp)
                  Card(
                    modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = oShape),
                    shape = oShape,
                    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                    border = appCardBorder(),
                  ) {
                    Row(modifier = Modifier.padding(14.dp), horizontalArrangement = Arrangement.spacedBy(10.dp), verticalAlignment = Alignment.Top) {
                      Icon(Icons.Default.Gavel, contentDescription = null, tint = MaterialTheme.colorScheme.secondary)
                      Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Text("${o.title} (${o.orderType})", style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                        Text("${o.orderNumber ?: o.caseNumber} · ${formatShortDate(o.orderDate)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                        Text(o.summary, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                      }
                    }
                  }
                }
              }
            }
          }
        }
      }
    }

    item { Spacer(Modifier.height(24.dp)) }
  }
  }

  if (showDispatchFileDialog) {
    var fromSec by remember { mutableStateOf(session.user.jurisdictionName ?: "Dispatch Desk") }
    var toSec by remember { mutableStateOf("") }
    var purpose by remember { mutableStateOf("") }
    var remarks by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showDispatchFileDialog = false },
      title = { Text("Dispatch Case File") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Text("File Reference: ${caseDetail.referenceNo}", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
          OutlinedTextField(value = fromSec, onValueChange = { fromSec = it }, label = { Text("From Section") }, singleLine = true, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = toSec, onValueChange = { toSec = it }, label = { Text("To Section / Desk *") }, singleLine = true, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = purpose, onValueChange = { purpose = it }, label = { Text("Purpose *") }, singleLine = true, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = remarks, onValueChange = { remarks = it }, label = { Text("Remarks (optional)") }, minLines = 2, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(
          enabled = toSec.trim().length >= 2 && purpose.trim().length >= 3,
          onClick = {
            showDispatchFileDialog = false
            onDispatchFile(caseDetail.referenceNo, fromSec.trim(), toSec.trim(), purpose.trim(), remarks.trim())
          },
        ) { Text("Dispatch") }
      },
      dismissButton = { TextButton(onClick = { showDispatchFileDialog = false }) { Text("Cancel") } },
    )
  }

  // ---- ACTION DIALOGS ----
  if (showAssignDialog) {
    AssignCaseDialog(
      assignees = eligibleAssignees,
      onDismiss = { showAssignDialog = false },
      onConfirm = { assigneeId, remarks ->
        showAssignDialog = false
        onAssign(assigneeId, remarks)
      },
    )
  }

  if (showStatusDialog) {
    UpdateStatusDialog(
      currentStatus = caseDetail.status,
      statuses = lookups.statuses.ifEmpty { listOf("ASSIGNED", "IN_PROGRESS", "MORE_INFO_REQUIRED", "UNDER_REVIEW", "RESOLVED") },
      onDismiss = { showStatusDialog = false },
      onConfirm = { status, internalMsg, publicMsg ->
        showStatusDialog = false
        onUpdateStatus(status, internalMsg, publicMsg)
      },
    )
  }

  if (showRemarkDialog) {
    AddRemarkDialog(
      canInternal = canAddInternal,
      canPublic = canAddPublic,
      onDismiss = { showRemarkDialog = false },
      onConfirm = { type, msg ->
        showRemarkDialog = false
        onAddRemark(type, msg)
      },
    )
  }

  if (showTransferReqDialog) {
    RequestTransferDialog(
      lookups = lookups,
      designations = transferDesignations,
      defaultJurId = caseDetail.jurisdictionId.orEmpty(),
      defaultCatId = caseDetail.categoryId.orEmpty(),
      onDismiss = { showTransferReqDialog = false },
      onConfirm = { jurId, catId, desigId, reason ->
        showTransferReqDialog = false
        onRequestTransfer(jurId, catId, desigId, reason)
      },
    )
  }

  if (showDirectTransferDialog) {
    DirectTransferDialog(
      lookups = lookups,
      assignees = eligibleAssignees,
      defaultJurId = caseDetail.jurisdictionId.orEmpty(),
      defaultCatId = caseDetail.categoryId.orEmpty(),
      onJurisdictionPicked = onLoadEligibleAssignees,
      onDismiss = { showDirectTransferDialog = false },
      onConfirm = { jurId, catId, assigneeId, reason, publicMsg ->
        showDirectTransferDialog = false
        onDirectTransfer(jurId, catId, assigneeId, reason, publicMsg)
      },
    )
  }

  if (showDecideTransferDialog && caseDetail.pendingTransferRequest != null) {
    DecideTransferDialog(
      assignees = transferEligibleAssignees,
      onDismiss = { showDecideTransferDialog = false },
      onConfirm = { decision, assigneeId, reason, publicMsg ->
        showDecideTransferDialog = false
        onDecideTransfer(caseDetail.pendingTransferRequest.id, decision, assigneeId, reason, publicMsg)
      },
    )
  }

  if (showEscalateDialog) {
    EscalateCaseDialog(
      assignees = eligibleAssignees,
      onDismiss = { showEscalateDialog = false },
      onConfirm = { targetId, reason, publicMsg ->
        showEscalateDialog = false
        onEscalate(targetId, reason, publicMsg)
      },
    )
  }

  if (showResolveDialog) {
    ResolveCaseDialog(
      onDismiss = { showResolveDialog = false },
      onConfirm = { summary, publicMsg, sendForReview ->
        showResolveDialog = false
        onResolve(summary, publicMsg, sendForReview)
      },
    )
  }

  if (showReviewDialog) {
    ReviewCaseDialog(
      onDismiss = { showReviewDialog = false },
      onConfirm = { decision, remarks, publicMsg ->
        showReviewDialog = false
        onReview(decision, remarks, publicMsg)
      },
    )
  }

  if (showCloseDialog) {
    CloseCaseDialog(
      onDismiss = { showCloseDialog = false },
      onConfirm = { summary, publicMsg ->
        showCloseDialog = false
        onClose(summary, publicMsg)
      },
    )
  }

  if (showUploadDialog) {
    OfficerUploadDocumentDialog(
      onDismiss = { showUploadDialog = false },
      onConfirm = { visibility, docType, file ->
        showUploadDialog = false
        onUploadDocument(visibility, docType, file)
      },
    )
  }
}

@Composable
private fun OfficerMetaRow(label: String, value: String) {
  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
    Text(label, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    Spacer(Modifier.width(12.dp))
    Text(value, style = MaterialTheme.typography.bodySmall, fontWeight = FontWeight.Medium)
  }
}

@Composable
private fun AssignCaseDialog(
  assignees: List<EligibleAssignee>,
  onDismiss: () -> Unit,
  onConfirm: (String, String) -> Unit,
) {
  var selected by remember { mutableStateOf<EligibleAssignee?>(null) }
  var remarks by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Assign / Reassign Case") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        DropdownPickerField(
          label = "Eligible Officer",
          selectedLabel = selected?.let { "${it.fullName} (${it.openWorkload} open)" }.orEmpty(),
          items = assignees,
          itemLabel = { "${it.fullName} · ${it.designationName} (${it.openWorkload} open)" },
          onSelect = { selected = it },
          placeholder = "Select officer",
        )
        OutlinedTextField(
          value = remarks,
          onValueChange = { remarks = it },
          label = { Text("Assignment Remarks") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(
        enabled = selected != null,
        onClick = { selected?.let { onConfirm(it.id, remarks.trim()) } },
      ) { Text("Assign") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun UpdateStatusDialog(
  currentStatus: String,
  statuses: List<String>,
  onDismiss: () -> Unit,
  onConfirm: (String, String, String) -> Unit,
) {
  var status by remember { mutableStateOf(currentStatus) }
  var internalMsg by remember { mutableStateOf("") }
  var publicMsg by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Update Case Status") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        DropdownPickerField(
          label = "New Status",
          selectedLabel = formatStatusLabel(status),
          items = statuses,
          itemLabel = ::formatStatusLabel,
          onSelect = { status = it },
        )
        OutlinedTextField(
          value = internalMsg,
          onValueChange = { internalMsg = it },
          label = { Text("Internal Note (optional)") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
        OutlinedTextField(
          value = publicMsg,
          onValueChange = { publicMsg = it },
          label = { Text("Citizen Update Message (optional)") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(onClick = { onConfirm(status, internalMsg.trim(), publicMsg.trim()) }) { Text("Save") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun AddRemarkDialog(
  canInternal: Boolean,
  canPublic: Boolean,
  onDismiss: () -> Unit,
  onConfirm: (String, String) -> Unit,
) {
  var type by remember { mutableStateOf(if (canInternal) "INTERNAL" else "PUBLIC") }
  var message by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Add Case Remark") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
          if (canInternal) {
            FilterChip(selected = type == "INTERNAL", onClick = { type = "INTERNAL" }, label = { Text("Internal") })
          }
          if (canPublic) {
            FilterChip(selected = type == "PUBLIC", onClick = { type = "PUBLIC" }, label = { Text("Public") })
          }
        }
        OutlinedTextField(
          value = message,
          onValueChange = { message = it },
          label = { Text("Remark Message") },
          minLines = 3,
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(enabled = message.trim().length >= 3, onClick = { onConfirm(type, message.trim()) }) { Text("Post") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun RequestTransferDialog(
  lookups: AppLookups,
  designations: List<LookupItem>,
  defaultJurId: String,
  defaultCatId: String,
  onDismiss: () -> Unit,
  onConfirm: (String, String, String?, String) -> Unit,
) {
  var jur by remember { mutableStateOf(lookups.jurisdictions.find { it.id == defaultJurId } ?: lookups.jurisdictions.firstOrNull()) }
  var cat by remember { mutableStateOf(lookups.categories.find { it.id == defaultCatId } ?: lookups.categories.firstOrNull()) }
  var desig by remember { mutableStateOf<LookupItem?>(null) }
  var reason by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Request Transfer") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        DropdownPickerField(
          label = "Target Jurisdiction",
          selectedLabel = jur?.name.orEmpty(),
          items = lookups.jurisdictions,
          itemLabel = { it.name },
          onSelect = { jur = it },
        )
        DropdownPickerField(
          label = "Target Category",
          selectedLabel = cat?.name.orEmpty(),
          items = lookups.categories,
          itemLabel = { it.name },
          onSelect = { cat = it },
        )
        if (designations.isNotEmpty()) {
          DropdownPickerField(
            label = "Target Designation (optional)",
            selectedLabel = desig?.name.orEmpty(),
            items = designations,
            itemLabel = { it.name },
            onSelect = { desig = it },
          )
        }
        OutlinedTextField(
          value = reason,
          onValueChange = { reason = it },
          label = { Text("Reason for transfer") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(
        enabled = jur != null && cat != null && reason.trim().length >= 3,
        onClick = { onConfirm(jur!!.id, cat!!.id, desig?.id, reason.trim()) },
      ) { Text("Submit Request") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun DirectTransferDialog(
  lookups: AppLookups,
  assignees: List<EligibleAssignee>,
  defaultJurId: String,
  defaultCatId: String,
  onJurisdictionPicked: (String) -> Unit,
  onDismiss: () -> Unit,
  onConfirm: (String, String, String?, String, String) -> Unit,
) {
  var jur by remember { mutableStateOf(lookups.jurisdictions.find { it.id == defaultJurId } ?: lookups.jurisdictions.firstOrNull()) }
  var cat by remember { mutableStateOf(lookups.categories.find { it.id == defaultCatId } ?: lookups.categories.firstOrNull()) }
  var assignee by remember { mutableStateOf<EligibleAssignee?>(null) }
  var reason by remember { mutableStateOf("") }
  var publicMsg by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Direct Transfer") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
        DropdownPickerField(
          label = "Destination Jurisdiction",
          selectedLabel = jur?.name.orEmpty(),
          items = lookups.jurisdictions,
          itemLabel = { it.name },
          onSelect = {
            jur = it
            assignee = null
            onJurisdictionPicked(it.id)
          },
        )
        DropdownPickerField(
          label = "Destination Category",
          selectedLabel = cat?.name.orEmpty(),
          items = lookups.categories,
          itemLabel = { it.name },
          onSelect = { cat = it },
        )
        DropdownPickerField(
          label = "Assignee (optional)",
          selectedLabel = assignee?.fullName.orEmpty(),
          items = assignees,
          itemLabel = { "${it.fullName} · ${it.designationName}" },
          onSelect = { assignee = it },
        )
        OutlinedTextField(
          value = reason,
          onValueChange = { reason = it },
          label = { Text("Transfer Reason") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
        OutlinedTextField(
          value = publicMsg,
          onValueChange = { publicMsg = it },
          label = { Text("Citizen Message (optional)") },
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(
        enabled = jur != null && cat != null && reason.trim().length >= 3,
        onClick = { onConfirm(jur!!.id, cat!!.id, assignee?.id, reason.trim(), publicMsg.trim()) },
      ) { Text("Transfer") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun DecideTransferDialog(
  assignees: List<EligibleAssignee>,
  onDismiss: () -> Unit,
  onConfirm: (String, String?, String, String) -> Unit,
) {
  var decision by remember { mutableStateOf("APPROVE") }
  var assignee by remember { mutableStateOf<EligibleAssignee?>(null) }
  var reason by remember { mutableStateOf("") }
  var publicMsg by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Decide Transfer Request") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
          FilterChip(selected = decision == "APPROVE", onClick = { decision = "APPROVE" }, label = { Text("Approve") })
          FilterChip(selected = decision == "REJECT", onClick = { decision = "REJECT" }, label = { Text("Reject") })
        }
        if (decision == "APPROVE" && assignees.isNotEmpty()) {
          DropdownPickerField(
            label = "Assign Officer (optional)",
            selectedLabel = assignee?.fullName.orEmpty(),
            items = assignees,
            itemLabel = { "${it.fullName} · ${it.designationName}" },
            onSelect = { assignee = it },
          )
        }
        OutlinedTextField(
          value = reason,
          onValueChange = { reason = it },
          label = { Text("Decision Remarks") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
        OutlinedTextField(
          value = publicMsg,
          onValueChange = { publicMsg = it },
          label = { Text("Citizen Notice (optional)") },
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(
        enabled = reason.trim().length >= 3,
        onClick = { onConfirm(decision, if (decision == "APPROVE") assignee?.id else null, reason.trim(), publicMsg.trim()) },
      ) { Text("Submit Decision") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun EscalateCaseDialog(
  assignees: List<EligibleAssignee>,
  onDismiss: () -> Unit,
  onConfirm: (String?, String, String) -> Unit,
) {
  var target by remember { mutableStateOf<EligibleAssignee?>(null) }
  var reason by remember { mutableStateOf("") }
  var publicMsg by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Manual Escalation") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        DropdownPickerField(
          label = "Escalation Target (optional)",
          selectedLabel = target?.fullName.orEmpty(),
          items = assignees,
          itemLabel = { "${it.fullName} · ${it.designationName}" },
          onSelect = { target = it },
        )
        OutlinedTextField(
          value = reason,
          onValueChange = { reason = it },
          label = { Text("Escalation Reason") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
        OutlinedTextField(
          value = publicMsg,
          onValueChange = { publicMsg = it },
          label = { Text("Citizen Message (optional)") },
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(
        enabled = reason.trim().length >= 3,
        onClick = { onConfirm(target?.id, reason.trim(), publicMsg.trim()) },
      ) { Text("Escalate") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun ResolveCaseDialog(
  onDismiss: () -> Unit,
  onConfirm: (String, String, Boolean) -> Unit,
) {
  var summary by remember { mutableStateOf("") }
  var publicMsg by remember { mutableStateOf("") }
  var sendForReview by remember { mutableStateOf(false) }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Resolve Grievance") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        OutlinedTextField(
          value = summary,
          onValueChange = { summary = it },
          label = { Text("Resolution Summary") },
          minLines = 3,
          modifier = Modifier.fillMaxWidth(),
        )
        OutlinedTextField(
          value = publicMsg,
          onValueChange = { publicMsg = it },
          label = { Text("Message to Citizen (optional)") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
        Row(verticalAlignment = Alignment.CenterVertically) {
          Checkbox(checked = sendForReview, onCheckedChange = { sendForReview = it })
          Text("Send for supervisor review before finalizing", style = MaterialTheme.typography.bodySmall)
        }
      }
    },
    confirmButton = {
      TextButton(
        enabled = summary.trim().length >= 5,
        onClick = { onConfirm(summary.trim(), publicMsg.trim(), sendForReview) },
      ) { Text("Submit Resolution") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun ReviewCaseDialog(
  onDismiss: () -> Unit,
  onConfirm: (String, String, String) -> Unit,
) {
  var decision by remember { mutableStateOf("APPROVE") }
  var remarks by remember { mutableStateOf("") }
  var publicMsg by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Review Resolution") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
          FilterChip(selected = decision == "APPROVE", onClick = { decision = "APPROVE" }, label = { Text("Approve") })
          FilterChip(selected = decision == "REJECT", onClick = { decision = "REJECT" }, label = { Text("Send Back") })
        }
        OutlinedTextField(
          value = remarks,
          onValueChange = { remarks = it },
          label = { Text("Review Remarks") },
          minLines = 2,
          modifier = Modifier.fillMaxWidth(),
        )
        OutlinedTextField(
          value = publicMsg,
          onValueChange = { publicMsg = it },
          label = { Text("Citizen Update (optional)") },
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(
        enabled = remarks.trim().length >= 3,
        onClick = { onConfirm(decision, remarks.trim(), publicMsg.trim()) },
      ) { Text("Save Review") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun CloseCaseDialog(
  onDismiss: () -> Unit,
  onConfirm: (String, String) -> Unit,
) {
  var summary by remember { mutableStateOf("") }
  var publicMsg by remember { mutableStateOf("") }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Close Case") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        OutlinedTextField(
          value = summary,
          onValueChange = { summary = it },
          label = { Text("Closure Summary") },
          minLines = 3,
          modifier = Modifier.fillMaxWidth(),
        )
        OutlinedTextField(
          value = publicMsg,
          onValueChange = { publicMsg = it },
          label = { Text("Citizen Message (optional)") },
          modifier = Modifier.fillMaxWidth(),
        )
      }
    },
    confirmButton = {
      TextButton(
        enabled = summary.trim().length >= 3,
        onClick = { onConfirm(summary.trim(), publicMsg.trim()) },
      ) { Text("Close Case") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
private fun OfficerUploadDocumentDialog(
  onDismiss: () -> Unit,
  onConfirm: (String, String, SelectedFile) -> Unit,
) {
  val context = LocalContext.current
  var visibility by remember { mutableStateOf("INTERNAL") }
  var docType by remember { mutableStateOf("REPORT") }
  var selectedFile by remember { mutableStateOf<SelectedFile?>(null) }

  val photoLauncher = rememberLauncherForActivityResult(ActivityResultContracts.PickVisualMedia()) { uri ->
    if (uri != null) selectedFile = readUriToSelectedFile(context, uri).getOrNull()
  }
  val docLauncher = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
    if (uri != null) selectedFile = readUriToSelectedFile(context, uri).getOrNull()
  }

  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Upload Case Document") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
          FilterChip(selected = visibility == "INTERNAL", onClick = { visibility = "INTERNAL" }, label = { Text("Internal") })
          FilterChip(selected = visibility == "PUBLIC", onClick = { visibility = "PUBLIC" }, label = { Text("Public") })
        }
        DropdownPickerField(
          label = "Document Type",
          selectedLabel = docType,
          items = listOf("REPORT", "EVIDENCE", "ORDER", "CORRESPONDENCE", "SUPPORTING"),
          itemLabel = { it },
          onSelect = { docType = it },
        )
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedButton(
            onClick = { photoLauncher.launch(PickVisualMediaRequest(ActivityResultContracts.PickVisualMedia.ImageOnly)) },
            modifier = Modifier.weight(1f),
          ) {
            Icon(Icons.Default.PhotoLibrary, contentDescription = null, modifier = Modifier.size(16.dp))
            Spacer(Modifier.width(4.dp))
            Text("Photo")
          }
          OutlinedButton(
            onClick = { docLauncher.launch(arrayOf("application/pdf", "image/*")) },
            modifier = Modifier.weight(1f),
          ) {
            Icon(Icons.Default.AttachFile, contentDescription = null, modifier = Modifier.size(16.dp))
            Spacer(Modifier.width(4.dp))
            Text("PDF / File")
          }
        }
        selectedFile?.let { f ->
          val (greenBg, _) = adaptiveToneColors("green")
          Surface(color = greenBg, shape = RoundedCornerShape(10.dp), modifier = Modifier.fillMaxWidth()) {
            Row(modifier = Modifier.padding(10.dp), verticalAlignment = Alignment.CenterVertically) {
              Text("${f.name} (${(f.bytes.size / 1024).coerceAtLeast(1)} KB)", style = MaterialTheme.typography.bodySmall, modifier = Modifier.weight(1f))
              IconButton(onClick = { selectedFile = null }, modifier = Modifier.size(28.dp)) {
                Icon(Icons.Default.Close, contentDescription = "Clear file", modifier = Modifier.size(16.dp))
              }
            }
          }
        }
      }
    },
    confirmButton = {
      TextButton(
        enabled = selectedFile != null,
        onClick = { selectedFile?.let { onConfirm(visibility, docType, it) } },
      ) { Text("Upload") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

private data class OfficerQuickAction(
  val id: String,
  val label: String,
  val shortLabel: String,
  val icon: ImageVector,
  val tone: String,
  val testTag: String,
  val onClick: () -> Unit,
)

