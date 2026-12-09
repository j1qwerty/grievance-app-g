package com.example.ui.screens

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Assessment
import androidx.compose.material.icons.filled.Balance
import androidx.compose.material.icons.filled.Campaign
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.FolderCopy
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.LocalShipping
import androidx.compose.material.icons.filled.NotificationsActive
import androidx.compose.material.icons.filled.PostAdd
import androidx.compose.material.icons.filled.Share
import androidx.compose.material.icons.filled.Shield
import androidx.compose.material.icons.filled.SupportAgent
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Tab
import androidx.compose.material3.TabRow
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
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.example.data.model.AppLookups
import com.example.data.model.CauseListHearing
import com.example.data.model.LegalCaseDetailModel
import com.example.data.model.LegalCaseSummary
import com.example.data.model.NoticeDetailModel
import com.example.data.model.NoticeSummary
import com.example.data.model.NoticeTemplateItem
import com.example.data.model.SessionState
import com.example.data.model.formatShortDate
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.StatusPill
import com.example.ui.theme.StatusAmberFg
import com.example.ui.theme.StatusBlueFg
import com.example.ui.theme.StatusGreenFg
import com.example.ui.theme.StatusPurpleFg
import com.example.ui.theme.StatusRedFg

private data class OpsModuleTile(
  val id: String,
  val title: String,
  val subtitle: String,
  val icon: ImageVector,
  val tint: Color,
  val isHelpdesk: Boolean = false,
)

@Composable
fun OfficerOperationsHubScreen(
  session: SessionState,
  onOpenModule: (String) -> Unit,
  onOpenHelpdesk: () -> Unit,
) {
  val tiles = remember(session.permissions, session.modules) {
    buildList {
      if (session.hasPermission("CASE_CREATE_HELPDESK")) {
        add(
          OpsModuleTile(
            id = "helpdesk",
            title = "Helpdesk Intake",
            subtitle = "Register walk-in & phone grievances on behalf of citizens",
            icon = Icons.Default.SupportAgent,
            tint = StatusBlueFg,
            isHelpdesk = true,
          )
        )
      }
      if (session.hasAnyPermission("HEARING_VIEW", "CASEMGMT_VIEW_ASSIGNED", "CASEMGMT_VIEW_JURISDICTION", "CASEMGMT_VIEW_STATE")) {
        add(
          OpsModuleTile(
            id = "hearings",
            title = "Hearings & Legal Cases",
            subtitle = "Cause list, schedule hearings, proceedings & orders",
            icon = Icons.Default.Gavel,
            tint = StatusPurpleFg,
          )
        )
      }
      if (session.hasAnyPermission("NOTICE_VIEW_ASSIGNED", "NOTICE_VIEW_JURISDICTION", "NOTICE_VIEW_STATE", "NOTICE_CREATE")) {
        add(
          OpsModuleTile(
            id = "notices",
            title = "Notice Management",
            subtitle = "Draft from templates, issue notices & log deliveries",
            icon = Icons.Default.Campaign,
            tint = StatusAmberFg,
          )
        )
      }
      if (session.hasAnyPermission("FILE_MOVEMENT_VIEW", "FILE_MOVEMENT_MANAGE")) {
        add(
          OpsModuleTile(
            id = "movements",
            title = "File Movements",
            subtitle = "Track physical file dispatch, custody trail & receipt",
            icon = Icons.Default.LocalShipping,
            tint = StatusBlueFg,
          )
        )
      }
      if (session.hasAnyPermission("DOC_REPO_VIEW_ASSIGNED", "DOC_REPO_VIEW_JURISDICTION", "DOC_REPO_VIEW_STATE", "DOC_REPO_UPLOAD")) {
        add(
          OpsModuleTile(
            id = "repository",
            title = "Document Repository",
            subtitle = "Versioned official documents, upload & secure download",
            icon = Icons.Default.FolderCopy,
            tint = StatusGreenFg,
          )
        )
      }
      if (session.modules.legalManagement && session.hasAnyPermission("LEGAL_VIEW_ASSIGNED", "LEGAL_VIEW_JURISDICTION", "LEGAL_VIEW_STATE")) {
        add(
          OpsModuleTile(
            id = "legal",
            title = "Legal Management",
            subtitle = "Legal advisers, opinions, recommendations & actions",
            icon = Icons.Default.Balance,
            tint = StatusPurpleFg,
          )
        )
      }
      if (session.modules.complianceManagement && session.hasAnyPermission("COMPLIANCE_VIEW_ASSIGNED", "COMPLIANCE_VIEW_JURISDICTION", "COMPLIANCE_VIEW_STATE")) {
        add(
          OpsModuleTile(
            id = "compliance",
            title = "Compliance & Contempt",
            subtitle = "Obligations, Action Taken Reports (ATR) & escalation",
            icon = Icons.Default.Shield,
            tint = StatusRedFg,
          )
        )
      }
      if (session.hasAnyPermission("REPORT_VIEW", "REPORT_EXPORT")) {
        add(
          OpsModuleTile(
            id = "reports",
            title = "Reports & MIS",
            subtitle = "Day/Month/Year MIS analytics, exports & schedules",
            icon = Icons.Default.Assessment,
            tint = StatusGreenFg,
          )
        )
      }
    }
  }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("officer_operations_hub"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
        Text("OFFICER OPERATIONS", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
        Text("Operational Modules", style = MaterialTheme.typography.headlineSmall)
        Text(
          text = "Modules shown below are tailored to your active role permissions and enabled system services.",
          style = MaterialTheme.typography.bodySmall,
          color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
      }
    }

    if (tiles.isEmpty()) {
      item {
        EmptyStateCard(
          title = "No additional modules assigned",
          message = "Your current officer role uses the Dashboard and Work Queue tabs for case processing.",
        )
      }
    } else {
      items(tiles, key = { it.id }) { tile ->
        Card(
          modifier = Modifier
            .fillMaxWidth()
            .clickable { if (tile.isHelpdesk) onOpenHelpdesk() else onOpenModule(tile.id) }
            .testTag("ops_tile_${tile.id}"),
          shape = RoundedCornerShape(18.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.7f)),
        ) {
          Row(
            modifier = Modifier.padding(16.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(14.dp),
          ) {
            Box(
              modifier = Modifier
                .size(46.dp)
                .clip(RoundedCornerShape(14.dp))
                .background(tile.tint.copy(alpha = 0.12f)),
              contentAlignment = Alignment.Center,
            ) {
              Icon(tile.icon, contentDescription = null, tint = tile.tint, modifier = Modifier.size(24.dp))
            }
            Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
              Text(tile.title, style = MaterialTheme.typography.titleMedium)
              Text(tile.subtitle, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
            Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, contentDescription = null, tint = MaterialTheme.colorScheme.onSurfaceVariant)
          }
        }
      }
    }

    item { Spacer(Modifier.height(24.dp)) }
  }
}

@Composable
fun HelpdeskIntakeScreen(
  lookups: AppLookups,
  busy: Boolean,
  onSubmit: (
    name: String, mobile: String, email: String, address: String,
    jurId: String, catId: String, priId: String, title: String,
    desc: String, incidentDate: String, location: String,
  ) -> Unit,
) {
  var name by remember { mutableStateOf("") }
  var mobile by remember { mutableStateOf("") }
  var email by remember { mutableStateOf("") }
  var address by remember { mutableStateOf("") }
  var jur by remember(lookups.jurisdictions) { mutableStateOf(lookups.jurisdictions.firstOrNull()) }
  var cat by remember(lookups.categories) { mutableStateOf(lookups.categories.firstOrNull()) }
  var pri by remember(lookups.priorities) { mutableStateOf(lookups.priorities.firstOrNull()) }
  var title by remember { mutableStateOf("") }
  var desc by remember { mutableStateOf("") }
  var incidentDate by remember { mutableStateOf("") }
  var location by remember { mutableStateOf("") }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("helpdesk_intake_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
        Text("HELPDESK DESK", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
        Text("Register Assisted Grievance", style = MaterialTheme.typography.headlineSmall)
      }
    }
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("Citizen Information", style = MaterialTheme.typography.titleMedium)
          OutlinedTextField(value = name, onValueChange = { name = it }, label = { Text("Citizen Full Name *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = mobile, onValueChange = { mobile = it.filter { ch -> ch.isDigit() }.take(10) }, label = { Text("10-digit Mobile *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Email (optional)") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = address, onValueChange = { address = it }, label = { Text("Address") }, modifier = Modifier.fillMaxWidth())
        }
      }
    }
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("Grievance Details", style = MaterialTheme.typography.titleMedium)
          DropdownPickerField("Jurisdiction *", jur?.name.orEmpty(), lookups.jurisdictions, { it.name }, { jur = it })
          DropdownPickerField("Category *", cat?.name.orEmpty(), lookups.categories, { it.name }, { cat = it })
          DropdownPickerField("Priority *", pri?.name.orEmpty(), lookups.priorities, { it.name }, { pri = it })
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Subject / Title *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = desc, onValueChange = { desc = it }, label = { Text("Detailed Description *") }, minLines = 4, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = incidentDate, onValueChange = { incidentDate = it }, label = { Text("Incident Date (YYYY-MM-DD)") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = location, onValueChange = { location = it }, label = { Text("Incident Location") }, modifier = Modifier.fillMaxWidth())
        }
      }
    }
    item {
      Button(
        onClick = {
          onSubmit(
            name.trim(), mobile.trim(), email.trim(), address.trim(),
            jur?.id.orEmpty(), cat?.id.orEmpty(), pri?.id.orEmpty(),
            title.trim(), desc.trim(), incidentDate.trim(), location.trim(),
          )
        },
        enabled = !busy && name.isNotBlank() && mobile.length == 10 && title.isNotBlank() && desc.isNotBlank() && jur != null && cat != null && pri != null,
        shape = RoundedCornerShape(14.dp),
        modifier = Modifier.fillMaxWidth().height(52.dp).testTag("helpdesk_submit_btn"),
      ) {
        Text(if (busy) "Registering…" else "Register Grievance")
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }
}

@Composable
fun HearingsAndCasesWorkspaceScreen(
  session: SessionState,
  lookups: AppLookups,
  causeList: List<CauseListHearing>,
  legalCases: List<LegalCaseSummary>,
  busy: Boolean,
  onOpenLegalCase: (String) -> Unit,
  onCreateLegalCase: (title: String, type: String, jurId: String, desc: String, court: String, pet: String, resp: String, mobile: String) -> Unit,
  onShareWhatsApp: (caseId: String, hearingId: String, mobile: String?) -> Unit,
) {
  var tab by remember { mutableIntStateOf(0) }
  var showCreateDialog by remember { mutableStateOf(false) }
  val canCreate = session.hasPermission("CASEMGMT_CREATE")

  Column(modifier = Modifier.fillMaxSize().testTag("hearings_workspace_screen")) {
    TabRow(selectedTabIndex = tab) {
      Tab(selected = tab == 0, onClick = { tab = 0 }, text = { Text("Cause List (${causeList.size})") })
      Tab(selected = tab == 1, onClick = { tab = 1 }, text = { Text("Legal Cases (${legalCases.size})") })
    }

    LazyColumn(
      modifier = Modifier.fillMaxSize(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      if (canCreate) {
        item {
          Button(
            onClick = { showCreateDialog = true },
            shape = RoundedCornerShape(12.dp),
            modifier = Modifier.fillMaxWidth().testTag("create_legal_case_btn"),
          ) {
            Icon(Icons.Default.Add, contentDescription = null)
            Spacer(Modifier.width(6.dp))
            Text("Register Legal Case")
          }
        }
      }

      if (busy && causeList.isEmpty() && legalCases.isEmpty()) {
        item { LoadingStateCard("Loading cause list & cases…") }
      } else if (tab == 0) {
        if (causeList.isEmpty()) {
          item { EmptyStateCard("No scheduled hearings", "Upcoming and recent hearings on your cause list will appear here.") }
        } else {
          items(causeList, key = { it.id }) { h ->
            Card(
              modifier = Modifier.fillMaxWidth().clickable { onOpenLegalCase(h.legalCaseId) },
              shape = RoundedCornerShape(16.dp),
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
              border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
            ) {
              Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                  Text(h.caseNumber.ifBlank { "Hearing" }, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                  StatusPill(h.status)
                }
                Text(h.title.ifBlank { h.caseTitle }, style = MaterialTheme.typography.titleMedium)
                Text("${formatShortDate(h.scheduledAt)} · ${h.mode} · ${h.venue ?: h.meetingProvider}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  OutlinedButton(onClick = { onOpenLegalCase(h.legalCaseId) }) { Text("Open Case") }
                  if (session.hasPermission("HEARING_INVITE")) {
                    TextButton(onClick = { onShareWhatsApp(h.legalCaseId, h.id, null) }) {
                      Icon(Icons.Default.Share, contentDescription = null, modifier = Modifier.size(16.dp))
                      Spacer(Modifier.width(4.dp))
                      Text("Invite")
                    }
                  }
                }
              }
            }
          }
        }
      } else {
        if (legalCases.isEmpty()) {
          item { EmptyStateCard("No legal cases", "Registered court/commission cases will appear here.") }
        } else {
          items(legalCases, key = { it.id }) { c ->
            Card(
              modifier = Modifier.fillMaxWidth().clickable { onOpenLegalCase(c.id) },
              shape = RoundedCornerShape(16.dp),
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
              border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
            ) {
              Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                  Text(c.caseNumber, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                  StatusPill(c.status)
                }
                Text(c.title, style = MaterialTheme.typography.titleMedium)
                Text(
                  listOfNotNull(c.caseType, c.courtName, c.jurisdictionName.ifBlank { null }).joinToString(" · "),
                  style = MaterialTheme.typography.bodySmall,
                  color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
              }
            }
          }
        }
      }
      item { Spacer(Modifier.height(24.dp)) }
    }
  }

  if (showCreateDialog) {
    CreateLegalCaseDialog(
      lookups = lookups,
      onDismiss = { showCreateDialog = false },
      onConfirm = { title, type, jurId, desc, court, pet, resp, mobile ->
        showCreateDialog = false
        onCreateLegalCase(title, type, jurId, desc, court, pet, resp, mobile)
      },
    )
  }
}

@Composable
private fun CreateLegalCaseDialog(
  lookups: AppLookups,
  onDismiss: () -> Unit,
  onConfirm: (String, String, String, String, String, String, String, String) -> Unit,
) {
  var title by remember { mutableStateOf("") }
  var type by remember { mutableStateOf("COMMISSION_HEARING") }
  var jur by remember { mutableStateOf(lookups.jurisdictions.firstOrNull()) }
  var court by remember { mutableStateOf("") }
  var pet by remember { mutableStateOf("") }
  var resp by remember { mutableStateOf("") }
  var mobile by remember { mutableStateOf("") }
  var desc by remember { mutableStateOf("") }

  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Create Legal Case") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
        OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Case Title *") }, modifier = Modifier.fillMaxWidth())
        DropdownPickerField("Case Type", type, listOf("COMMISSION_HEARING", "WRIT_PETITION", "APPEAL", "ENQUIRY", "SUO_MOTO"), { it }, { type = it })
        DropdownPickerField("Jurisdiction *", jur?.name.orEmpty(), lookups.jurisdictions, { it.name }, { jur = it })
        OutlinedTextField(value = court, onValueChange = { court = it }, label = { Text("Court / Bench") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(value = pet, onValueChange = { pet = it }, label = { Text("Petitioner") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(value = resp, onValueChange = { resp = it }, label = { Text("Respondent") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(value = mobile, onValueChange = { mobile = it }, label = { Text("Contact Mobile") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(value = desc, onValueChange = { desc = it }, label = { Text("Summary") }, minLines = 2, modifier = Modifier.fillMaxWidth())
      }
    },
    confirmButton = {
      TextButton(
        enabled = title.isNotBlank() && jur != null,
        onClick = { onConfirm(title.trim(), type, jur!!.id, desc.trim(), court.trim(), pet.trim(), resp.trim(), mobile.trim()) },
      ) { Text("Create") }
    },
    dismissButton = { TextButton(onClick = onDismiss) { Text("Cancel") } },
  )
}

@Composable
fun LegalCaseDetailScreen(
  session: SessionState,
  detail: LegalCaseDetailModel?,
  busy: Boolean,
  onUpdateLegalCase: (title: String, court: String, pet: String, resp: String, status: String, desc: String) -> Unit,
  onScheduleHearing: (title: String, scheduledAt: String, mode: String, venue: String, link: String, agenda: String) -> Unit,
  onUpdateHearing: (hearingId: String, status: String, summary: String) -> Unit,
  onAddProceeding: (hearingId: String, note: String) -> Unit,
  onRecordOrder: (orderType: String, orderDate: String, title: String, summary: String, orderNo: String) -> Unit,
  onShareWhatsApp: (hearingId: String, mobile: String?) -> Unit,
) {
  if (detail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) { LoadingStateCard("Loading legal case…") }
    return
  }

  var showEditCase by remember { mutableStateOf(false) }
  var showSchedule by remember { mutableStateOf(false) }
  var showOrder by remember { mutableStateOf(false) }
  var updateTarget by remember { mutableStateOf<CauseListHearing?>(null) }
  var proceedingTarget by remember { mutableStateOf<CauseListHearing?>(null) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("legal_case_detail_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.7f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(detail.caseNumber, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
            StatusPill(detail.status)
          }
          Text(detail.title, style = MaterialTheme.typography.titleLarge)
          if (detail.description.isNotBlank()) Text(detail.description, style = MaterialTheme.typography.bodyMedium)
          HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
          Text("Court: ${detail.courtName ?: "—"} · Type: ${detail.caseType}", style = MaterialTheme.typography.bodySmall)
          Text("Parties: ${detail.petitioner ?: "—"} vs ${detail.respondent ?: "—"}", style = MaterialTheme.typography.bodySmall)
        }
      }
    }

    item {
      Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
        if (session.hasPermission("HEARING_CREATE")) {
          Button(onClick = { showSchedule = true }, enabled = !busy, modifier = Modifier.weight(1f)) {
            Text("Schedule")
          }
        }
        if (session.hasPermission("ORDER_MANAGE")) {
          OutlinedButton(onClick = { showOrder = true }, enabled = !busy, modifier = Modifier.weight(1f)) {
            Text("Order")
          }
        }
        if (session.hasAnyPermission("CASEMGMT_CREATE", "CASEMGMT_UPDATE")) {
          OutlinedButton(onClick = { showEditCase = true }, enabled = !busy) {
            Text("Edit")
          }
        }
      }
    }

    item { Text("Hearings (${detail.hearings.size})", style = MaterialTheme.typography.titleMedium) }
    if (detail.hearings.isEmpty()) {
      item { EmptyStateCard("No hearings scheduled", "Use Schedule Hearing to add a sitting date.") }
    } else {
      items(detail.hearings, key = { it.id }) { h ->
        Card(
          shape = RoundedCornerShape(16.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.6f)),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
              Text(h.title, style = MaterialTheme.typography.titleSmall, modifier = Modifier.weight(1f))
              StatusPill(h.status)
            }
            Text("${formatShortDate(h.scheduledAt)} · ${h.mode} · ${h.venue ?: h.meetingLink ?: "—"}", style = MaterialTheme.typography.bodySmall)
            Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) {
              if (session.hasAnyPermission("HEARING_UPDATE", "HEARING_COMPLETE")) {
                TextButton(onClick = { updateTarget = h }) { Text("Update Status") }
              }
              if (session.hasPermission("PROCEEDING_ADD")) {
                TextButton(onClick = { proceedingTarget = h }) { Text("Proceeding") }
              }
              if (session.hasPermission("HEARING_INVITE")) {
                TextButton(onClick = { onShareWhatsApp(h.id, detail.contactMobile) }) { Text("Share") }
              }
            }
          }
        }
      }
    }

    if (detail.proceedings.isNotEmpty()) {
      item { Text("Proceedings (${detail.proceedings.size})", style = MaterialTheme.typography.titleMedium) }
      items(detail.proceedings, key = { it.id }) { p ->
        Card(
          shape = RoundedCornerShape(14.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.55f)),
        ) {
          Column(modifier = Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Text(p.note, style = MaterialTheme.typography.bodyMedium)
            Text("${p.createdByName ?: "Officer"} · ${formatShortDate(p.createdAt)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          }
        }
      }
    }

    if (detail.orders.isNotEmpty()) {
      item { Text("Orders (${detail.orders.size})", style = MaterialTheme.typography.titleMedium) }
      items(detail.orders, key = { it.id }) { o ->
        Card(
          shape = RoundedCornerShape(14.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.55f)),
        ) {
          Column(modifier = Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Text("${o.orderType} · ${o.orderNumber ?: "Unnumbered"}", style = MaterialTheme.typography.labelMedium, color = MaterialTheme.colorScheme.primary)
            Text(o.title, style = MaterialTheme.typography.titleSmall)
            Text(o.summary, style = MaterialTheme.typography.bodySmall)
            Text("Dated ${formatShortDate(o.orderDate)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          }
        }
      }
    }

    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showEditCase) {
    var title by remember(detail) { mutableStateOf(detail.title) }
    var court by remember(detail) { mutableStateOf(detail.courtName.orEmpty()) }
    var pet by remember(detail) { mutableStateOf(detail.petitioner.orEmpty()) }
    var resp by remember(detail) { mutableStateOf(detail.respondent.orEmpty()) }
    var status by remember(detail) { mutableStateOf(detail.status) }
    var desc by remember(detail) { mutableStateOf(detail.description) }
    AlertDialog(
      onDismissRequest = { showEditCase = false },
      title = { Text("Edit Legal Case") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Title *") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("Status", status, listOf("OPEN", "HEARING_SCHEDULED", "ADJOURNED", "DISPOSED", "CLOSED"), { it }, { status = it })
          OutlinedTextField(value = court, onValueChange = { court = it }, label = { Text("Court / Bench") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = pet, onValueChange = { pet = it }, label = { Text("Petitioner") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = resp, onValueChange = { resp = it }, label = { Text("Respondent") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = desc, onValueChange = { desc = it }, label = { Text("Description") }, minLines = 2, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = title.isNotBlank(), onClick = {
          showEditCase = false
          onUpdateLegalCase(title.trim(), court.trim(), pet.trim(), resp.trim(), status, desc.trim())
        }) { Text("Save") }
      },
      dismissButton = { TextButton(onClick = { showEditCase = false }) { Text("Cancel") } },
    )
  }

  if (showSchedule) {
    var title by remember { mutableStateOf("Commission Hearing") }
    var scheduledAt by remember { mutableStateOf("2026-12-20T11:00:00") }
    var mode by remember { mutableStateOf("PHYSICAL") }
    var venue by remember { mutableStateOf("") }
    var link by remember { mutableStateOf("") }
    var agenda by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showSchedule = false },
      title = { Text("Schedule Hearing") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Title *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = scheduledAt, onValueChange = { scheduledAt = it }, label = { Text("Date & Time (ISO) *") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("Mode", mode, listOf("PHYSICAL", "ONLINE", "HYBRID"), { it }, { mode = it })
          OutlinedTextField(value = venue, onValueChange = { venue = it }, label = { Text("Venue") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = link, onValueChange = { link = it }, label = { Text("Meeting Link") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = agenda, onValueChange = { agenda = it }, label = { Text("Agenda") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = title.isNotBlank() && scheduledAt.isNotBlank(), onClick = {
          showSchedule = false
          onScheduleHearing(title.trim(), scheduledAt.trim(), mode, venue.trim(), link.trim(), agenda.trim())
        }) { Text("Schedule") }
      },
      dismissButton = { TextButton(onClick = { showSchedule = false }) { Text("Cancel") } },
    )
  }

  updateTarget?.let { h ->
    var status by remember { mutableStateOf(h.status) }
    var summary by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { updateTarget = null },
      title = { Text("Update Hearing Status") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          DropdownPickerField("Status", status, listOf("SCHEDULED", "ADJOURNED", "COMPLETED", "CANCELLED"), { it }, { status = it })
          OutlinedTextField(value = summary, onValueChange = { summary = it }, label = { Text("Outcome Summary") }, minLines = 2, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(onClick = {
          val id = h.id
          updateTarget = null
          onUpdateHearing(id, status, summary.trim())
        }) { Text("Save") }
      },
      dismissButton = { TextButton(onClick = { updateTarget = null }) { Text("Cancel") } },
    )
  }

  proceedingTarget?.let { h ->
    var note by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { proceedingTarget = null },
      title = { Text("Add Hearing Proceeding") },
      text = {
        OutlinedTextField(value = note, onValueChange = { note = it }, label = { Text("Proceeding Note *") }, minLines = 3, modifier = Modifier.fillMaxWidth())
      },
      confirmButton = {
        TextButton(enabled = note.trim().length >= 3, onClick = {
          val id = h.id
          proceedingTarget = null
          onAddProceeding(id, note.trim())
        }) { Text("Record") }
      },
      dismissButton = { TextButton(onClick = { proceedingTarget = null }) { Text("Cancel") } },
    )
  }

  if (showOrder) {
    var orderType by remember { mutableStateOf("INTERIM_ORDER") }
    var orderDate by remember { mutableStateOf("2026-12-15") }
    var orderNo by remember { mutableStateOf("") }
    var title by remember { mutableStateOf("") }
    var summary by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showOrder = false },
      title = { Text("Record Case Order") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          DropdownPickerField("Order Type", orderType, listOf("INTERIM_ORDER", "FINAL_ORDER", "DIRECTION", "DISMISSAL"), { it }, { orderType = it })
          OutlinedTextField(value = orderNo, onValueChange = { orderNo = it }, label = { Text("Order Number") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = orderDate, onValueChange = { orderDate = it }, label = { Text("Order Date (YYYY-MM-DD) *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Order Title *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = summary, onValueChange = { summary = it }, label = { Text("Summary / Directions *") }, minLines = 3, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = title.isNotBlank() && summary.isNotBlank(), onClick = {
          showOrder = false
          onRecordOrder(orderType, orderDate.trim(), title.trim(), summary.trim(), orderNo.trim())
        }) { Text("Save Order") }
      },
      dismissButton = { TextButton(onClick = { showOrder = false }) { Text("Cancel") } },
    )
  }
}

@Composable
fun NoticesWorkspaceScreen(
  session: SessionState,
  lookups: AppLookups,
  notices: List<NoticeSummary>,
  templates: List<NoticeTemplateItem>,
  busy: Boolean,
  onOpenNotice: (String) -> Unit,
  onCreateNotice: (type: String, jurId: String, subject: String, body: String, recipientName: String, mobile: String, email: String) -> Unit,
) {
  var showCreate by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("notices_workspace_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    if (session.hasPermission("NOTICE_CREATE")) {
      item {
        Button(
          onClick = { showCreate = true },
          shape = RoundedCornerShape(12.dp),
          modifier = Modifier.fillMaxWidth().testTag("create_notice_btn"),
        ) {
          Icon(Icons.Default.PostAdd, contentDescription = null)
          Spacer(Modifier.width(6.dp))
          Text("Draft Official Notice")
        }
      }
    }

    if (busy && notices.isEmpty()) {
      item { LoadingStateCard("Loading notices…") }
    } else if (notices.isEmpty()) {
      item { EmptyStateCard("No notices found", "Drafted and issued official notices will appear here.") }
    } else {
      items(notices, key = { it.id }) { n ->
        Card(
          modifier = Modifier.fillMaxWidth().clickable { onOpenNotice(n.id) },
          shape = RoundedCornerShape(16.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
              Text(n.noticeNumber, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
              StatusPill(n.status)
            }
            Text(n.subject, style = MaterialTheme.typography.titleMedium)
            Text(
              "${n.noticeType} · ${n.recipientCount} recipients · ${n.jurisdictionName}",
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.onSurfaceVariant,
            )
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showCreate) {
    var selectedTpl by remember { mutableStateOf<NoticeTemplateItem?>(null) }
    var type by remember { mutableStateOf("SHOW_CAUSE") }
    var jur by remember { mutableStateOf(lookups.jurisdictions.firstOrNull()) }
    var subject by remember { mutableStateOf("") }
    var body by remember { mutableStateOf("") }
    var recipient by remember { mutableStateOf("") }
    var mobile by remember { mutableStateOf("") }
    var email by remember { mutableStateOf("") }

    AlertDialog(
      onDismissRequest = { showCreate = false },
      title = { Text("Create Notice") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          if (templates.isNotEmpty()) {
            DropdownPickerField(
              label = "Template (optional)",
              selectedLabel = selectedTpl?.name.orEmpty(),
              items = templates,
              itemLabel = { it.name },
              onSelect = {
                selectedTpl = it
                type = it.noticeType
                subject = it.subjectTemplate
                body = it.bodyTemplate
              },
            )
          }
          DropdownPickerField("Notice Type", type, listOf("SHOW_CAUSE", "HEARING_NOTICE", "SUMMONS", "DIRECTION", "REMINDER"), { it }, { type = it })
          DropdownPickerField("Jurisdiction *", jur?.name.orEmpty(), lookups.jurisdictions, { it.name }, { jur = it })
          OutlinedTextField(value = subject, onValueChange = { subject = it }, label = { Text("Subject *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = body, onValueChange = { body = it }, label = { Text("Notice Body *") }, minLines = 3, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = recipient, onValueChange = { recipient = it }, label = { Text("Recipient Name *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = mobile, onValueChange = { mobile = it }, label = { Text("Recipient Mobile") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Recipient Email") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(
          enabled = jur != null && subject.isNotBlank() && body.isNotBlank() && recipient.isNotBlank(),
          onClick = {
            showCreate = false
            onCreateNotice(type, jur!!.id, subject.trim(), body.trim(), recipient.trim(), mobile.trim(), email.trim())
          },
        ) { Text("Create") }
      },
      dismissButton = { TextButton(onClick = { showCreate = false }) { Text("Cancel") } },
    )
  }
}

@Composable
fun NoticeDetailScreen(
  session: SessionState,
  detail: NoticeDetailModel?,
  busy: Boolean,
  onUpdateNotice: (subject: String, body: String) -> Unit,
  onGenerate: () -> Unit,
  onIssue: () -> Unit,
  onRemind: () -> Unit,
  onCancel: (String) -> Unit,
  onLogDelivery: (recipientId: String, channel: String, status: String) -> Unit,
) {
  if (detail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) { LoadingStateCard("Loading notice…") }
    return
  }

  var showEdit by remember { mutableStateOf(false) }
  var showCancel by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("notice_detail_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.7f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(detail.noticeNumber, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
            StatusPill(detail.status)
          }
          Text(detail.subject, style = MaterialTheme.typography.titleLarge)
          Text(detail.body, style = MaterialTheme.typography.bodyMedium)
          Text("Deliveries logged: ${detail.deliveryCount}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
        }
      }
    }

    item {
      Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
        if (session.hasPermission("NOTICE_CREATE") && detail.status == "DRAFT") {
          OutlinedButton(onClick = { showEdit = true }, enabled = !busy) { Text("Edit") }
        }
        if (session.hasPermission("NOTICE_GENERATE") && detail.status == "DRAFT") {
          Button(onClick = onGenerate, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Generate") }
        }
        if (session.hasPermission("NOTICE_ISSUE") && (detail.status == "DRAFT" || detail.status == "GENERATED")) {
          Button(onClick = onIssue, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Issue") }
        }
        if (detail.status == "ISSUED") {
          OutlinedButton(onClick = onRemind, enabled = !busy, modifier = Modifier.weight(1f)) {
            Icon(Icons.Default.NotificationsActive, contentDescription = null, modifier = Modifier.size(16.dp))
            Spacer(Modifier.width(4.dp))
            Text("Remind")
          }
        }
        if (session.hasPermission("NOTICE_CANCEL") && detail.status != "CANCELLED") {
          OutlinedButton(onClick = { showCancel = true }, enabled = !busy) { Text("Cancel") }
        }
      }
    }

    item { Text("Recipients (${detail.recipients.size})", style = MaterialTheme.typography.titleMedium) }
    items(detail.recipients, key = { it.id }) { rec ->
      Card(
        shape = RoundedCornerShape(14.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.6f)),
      ) {
        Row(
          modifier = Modifier.fillMaxWidth().padding(14.dp),
          verticalAlignment = Alignment.CenterVertically,
          horizontalArrangement = Arrangement.SpaceBetween,
        ) {
          Column(modifier = Modifier.weight(1f)) {
            Text(rec.name, style = MaterialTheme.typography.titleSmall)
            Text(listOfNotNull(rec.recipientType, rec.mobile, rec.email).joinToString(" · "), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          }
          if (session.hasPermission("NOTICE_DELIVERY_MANAGE")) {
            TextButton(onClick = { onLogDelivery(rec.id, "IN_PERSON", "DELIVERED") }) {
              Icon(Icons.Default.CheckCircle, contentDescription = null, modifier = Modifier.size(16.dp))
              Spacer(Modifier.width(4.dp))
              Text("Delivered")
            }
          } else {
            StatusPill(rec.status)
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showEdit) {
    var subject by remember(detail) { mutableStateOf(detail.subject) }
    var body by remember(detail) { mutableStateOf(detail.body) }
    AlertDialog(
      onDismissRequest = { showEdit = false },
      title = { Text("Edit Draft Notice") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = subject, onValueChange = { subject = it }, label = { Text("Subject *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = body, onValueChange = { body = it }, label = { Text("Notice Body *") }, minLines = 4, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = subject.isNotBlank() && body.isNotBlank(), onClick = {
          showEdit = false
          onUpdateNotice(subject.trim(), body.trim())
        }) { Text("Save") }
      },
      dismissButton = { TextButton(onClick = { showEdit = false }) { Text("Cancel") } },
    )
  }

  if (showCancel) {
    var reason by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showCancel = false },
      title = { Text("Cancel Notice") },
      text = {
        OutlinedTextField(value = reason, onValueChange = { reason = it }, label = { Text("Cancellation Reason *") }, minLines = 2, modifier = Modifier.fillMaxWidth())
      },
      confirmButton = {
        TextButton(enabled = reason.trim().length >= 3, onClick = {
          showCancel = false
          onCancel(reason.trim())
        }) { Text("Cancel Notice") }
      },
      dismissButton = { TextButton(onClick = { showCancel = false }) { Text("Dismiss") } },
    )
  }
}
