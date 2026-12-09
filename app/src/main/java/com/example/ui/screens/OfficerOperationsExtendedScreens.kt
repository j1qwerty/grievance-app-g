package com.example.ui.screens

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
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
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Assessment
import androidx.compose.material.icons.filled.AttachFile
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Download
import androidx.compose.material.icons.filled.ErrorOutline
import androidx.compose.material.icons.filled.FolderOpen
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.LocalShipping
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.Shield
import androidx.compose.material.icons.filled.UploadFile
import androidx.compose.material.icons.filled.WarningAmber
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Switch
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
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.unit.dp
import com.example.data.model.AppLookups
import com.example.data.model.ComplianceDashboardModel
import com.example.data.model.ComplianceDetailModel
import com.example.data.model.ComplianceObligationModel
import com.example.data.model.FileMovementDetailModel
import com.example.data.model.FileMovementSummary
import com.example.data.model.LegalAdviserModel
import com.example.data.model.LegalDashboardModel
import com.example.data.model.LegalManagementCaseDetailModel
import com.example.data.model.MisReportModel
import com.example.data.model.RepoDocumentDetailModel
import com.example.data.model.RepoDocumentSummary
import com.example.data.model.ReportScheduleModel
import com.example.data.model.ReportSummaryModel
import com.example.data.model.SelectedFile
import com.example.data.model.SessionState
import com.example.data.model.formatShortDate
import com.example.data.model.formatStatusLabel
import com.example.ui.components.BarBreakdownCard
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.MetricCard
import com.example.ui.components.StatusPill
import com.example.ui.components.TimelineSectionCard
import com.example.ui.components.readUriToSelectedFile
import com.example.ui.theme.StatusAmberFg
import com.example.ui.theme.StatusBlueFg
import com.example.ui.theme.StatusGreenFg
import com.example.ui.theme.StatusPurpleFg
import com.example.ui.theme.StatusRedFg

// ---------------- FILE MOVEMENTS ----------------

@Composable
fun FileMovementsWorkspaceScreen(
  session: SessionState,
  movements: List<FileMovementSummary>,
  busy: Boolean,
  onOpenMovement: (String) -> Unit,
  onDispatch: (ref: String, fromSec: String, toSec: String, purpose: String, remarks: String) -> Unit,
) {
  var showDispatch by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("file_movements_workspace"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    if (session.hasPermission("FILE_MOVEMENT_MANAGE")) {
      item {
        Button(onClick = { showDispatch = true }, shape = RoundedCornerShape(12.dp), modifier = Modifier.fillMaxWidth()) {
          Icon(Icons.Default.LocalShipping, contentDescription = null)
          Spacer(Modifier.width(6.dp))
          Text("Dispatch Physical File")
        }
      }
    }
    if (busy && movements.isEmpty()) {
      item { LoadingStateCard("Loading file movements…") }
    } else if (movements.isEmpty()) {
      item { EmptyStateCard("No file movements", "Physical docket dispatches and receipts appear here.") }
    } else {
      items(movements, key = { it.id }) { m ->
        Card(
          modifier = Modifier.fillMaxWidth().clickable { onOpenMovement(m.id) },
          shape = RoundedCornerShape(16.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
              Text(m.fileReference, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
              StatusPill(m.status)
            }
            Text("${m.fromSection ?: "Desk"} → ${m.toSection}", style = MaterialTheme.typography.titleMedium)
            Text(m.purpose, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            Text("Dispatched: ${formatShortDate(m.dispatchedAt)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showDispatch) {
    var ref by remember { mutableStateOf("") }
    var fromSec by remember { mutableStateOf("") }
    var toSec by remember { mutableStateOf("") }
    var purpose by remember { mutableStateOf("") }
    var remarks by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showDispatch = false },
      title = { Text("Dispatch Physical File") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = ref, onValueChange = { ref = it }, label = { Text("File Reference *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = fromSec, onValueChange = { fromSec = it }, label = { Text("From Section *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = toSec, onValueChange = { toSec = it }, label = { Text("To Section *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = purpose, onValueChange = { purpose = it }, label = { Text("Purpose *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = remarks, onValueChange = { remarks = it }, label = { Text("Remarks") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = ref.isNotBlank() && toSec.isNotBlank() && purpose.isNotBlank(), onClick = {
          showDispatch = false
          onDispatch(ref.trim(), fromSec.trim(), toSec.trim(), purpose.trim(), remarks.trim())
        }) { Text("Dispatch") }
      },
      dismissButton = { TextButton(onClick = { showDispatch = false }) { Text("Cancel") } },
    )
  }
}

@Composable
fun FileMovementDetailScreen(
  session: SessionState,
  detail: FileMovementDetailModel?,
  busy: Boolean,
  onReceive: (String) -> Unit,
  onReturn: (String) -> Unit,
) {
  if (detail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) { LoadingStateCard("Loading file custody trail…") }
    return
  }
  var actionMode by remember { mutableStateOf<String?>(null) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("file_movement_detail"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.7f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(detail.movement.fileReference, style = MaterialTheme.typography.titleMedium, color = MaterialTheme.colorScheme.primary)
            StatusPill(detail.movement.status)
          }
          Text("${detail.movement.fromSection ?: "Desk"} → ${detail.movement.toSection}", style = MaterialTheme.typography.titleLarge)
          Text("Purpose: ${detail.movement.purpose}", style = MaterialTheme.typography.bodyMedium)
          detail.movement.remarks?.takeIf { it.isNotBlank() }?.let { Text("Remarks: $it", style = MaterialTheme.typography.bodySmall) }
        }
      }
    }

    if (session.hasPermission("FILE_MOVEMENT_MANAGE")) {
      item {
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
          Button(onClick = { actionMode = "RECEIVE" }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Mark Received") }
          OutlinedButton(onClick = { actionMode = "RETURN" }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Return File") }
        }
      }
    }

    item { Text("Custody Trail (${detail.trail.size})", style = MaterialTheme.typography.titleMedium) }
    items(detail.trail, key = { it.id }) { hop ->
      Card(
        shape = RoundedCornerShape(14.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.55f)),
      ) {
        Column(modifier = Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text("${hop.fromSection ?: "Origin"} → ${hop.toSection}", style = MaterialTheme.typography.titleSmall)
            StatusPill(hop.status)
          }
          Text(hop.purpose, style = MaterialTheme.typography.bodySmall)
          Text("Dispatched ${formatShortDate(hop.dispatchedAt)} · Received ${formatShortDate(hop.receivedAt)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  actionMode?.let { mode ->
    var remarks by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { actionMode = null },
      title = { Text(if (mode == "RECEIVE") "Receive File" else "Return File") },
      text = {
        OutlinedTextField(value = remarks, onValueChange = { remarks = it }, label = { Text("Handover Remarks") }, minLines = 2, modifier = Modifier.fillMaxWidth())
      },
      confirmButton = {
        TextButton(onClick = {
          actionMode = null
          if (mode == "RECEIVE") onReceive(remarks.trim()) else onReturn(remarks.trim())
        }) { Text("Confirm") }
      },
      dismissButton = { TextButton(onClick = { actionMode = null }) { Text("Cancel") } },
    )
  }
}

// ---------------- DOCUMENT REPOSITORY ----------------

@Composable
fun DocumentRepositoryWorkspaceScreen(
  session: SessionState,
  lookups: AppLookups,
  documents: List<RepoDocumentSummary>,
  busy: Boolean,
  onOpenDoc: (String) -> Unit,
  onUpload: (title: String, category: String, visibility: String, jurId: String, file: SelectedFile) -> Unit,
) {
  var showUpload by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("doc_repo_workspace"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    if (session.hasPermission("DOC_REPO_UPLOAD")) {
      item {
        Button(onClick = { showUpload = true }, shape = RoundedCornerShape(12.dp), modifier = Modifier.fillMaxWidth()) {
          Icon(Icons.Default.UploadFile, contentDescription = null)
          Spacer(Modifier.width(6.dp))
          Text("Upload Repository Document")
        }
      }
    }
    if (busy && documents.isEmpty()) {
      item { LoadingStateCard("Loading document repository…") }
    } else if (documents.isEmpty()) {
      item { EmptyStateCard("No repository documents", "Official circulars, orders, and case records appear here.") }
    } else {
      items(documents, key = { it.id }) { d ->
        Card(
          modifier = Modifier.fillMaxWidth().clickable { onOpenDoc(d.id) },
          shape = RoundedCornerShape(16.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
              Text("${d.documentNumber} · v${d.currentVersion}", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
              StatusPill(d.visibility)
            }
            Text(d.title, style = MaterialTheme.typography.titleMedium)
            Text("${d.category} · ${d.originalName} · ${(d.sizeBytes / 1024).coerceAtLeast(1)} KB", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showUpload) {
    val ctx = LocalContext.current
    var title by remember { mutableStateOf("") }
    var category by remember { mutableStateOf("ORDER") }
    var visibility by remember { mutableStateOf("INTERNAL") }
    var jur by remember { mutableStateOf(lookups.jurisdictions.firstOrNull()) }
    var file by remember { mutableStateOf<SelectedFile?>(null) }
    val picker = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
      if (uri != null) file = readUriToSelectedFile(ctx, uri).getOrNull()
    }

    AlertDialog(
      onDismissRequest = { showUpload = false },
      title = { Text("Upload to Repository") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Document Title *") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("Category", category, listOf("ORDER", "CIRCULAR", "LEGAL_OPINION", "ATR", "EVIDENCE", "REPORT"), { it }, { category = it })
          DropdownPickerField("Visibility", visibility, listOf("INTERNAL", "RESTRICTED", "PUBLIC"), { it }, { visibility = it })
          DropdownPickerField("Jurisdiction *", jur?.name.orEmpty(), lookups.jurisdictions, { it.name }, { jur = it })
          OutlinedButton(onClick = { picker.launch(arrayOf("application/pdf", "image/*", "*/*")) }, modifier = Modifier.fillMaxWidth()) {
            Icon(Icons.Default.AttachFile, contentDescription = null, modifier = Modifier.size(16.dp))
            Spacer(Modifier.width(6.dp))
            Text(file?.name ?: "Choose File")
          }
        }
      },
      confirmButton = {
        TextButton(enabled = title.isNotBlank() && jur != null && file != null, onClick = {
          showUpload = false
          onUpload(title.trim(), category, visibility, jur!!.id, file!!)
        }) { Text("Upload") }
      },
      dismissButton = { TextButton(onClick = { showUpload = false }) { Text("Cancel") } },
    )
  }
}

@Composable
fun RepoDocumentDetailScreen(
  session: SessionState,
  detail: RepoDocumentDetailModel?,
  busy: Boolean,
  onAddVersion: (SelectedFile) -> Unit,
  onDownload: (fileName: String, version: Int?) -> Unit,
) {
  if (detail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) { LoadingStateCard("Loading document details…") }
    return
  }
  val ctx = LocalContext.current
  val versionPicker = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
    if (uri != null) readUriToSelectedFile(ctx, uri).getOrNull()?.let(onAddVersion)
  }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("repo_doc_detail"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.7f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text("${detail.doc.documentNumber} · v${detail.doc.currentVersion}", style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
            StatusPill(detail.doc.visibility)
          }
          Text(detail.doc.title, style = MaterialTheme.typography.titleLarge)
          Text("${detail.doc.category} · ${detail.doc.jurisdictionName}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            if (session.hasPermission("DOC_REPO_DOWNLOAD")) {
              Button(onClick = { onDownload(detail.doc.originalName, null) }, enabled = !busy, modifier = Modifier.weight(1f)) {
                Icon(Icons.Default.Download, contentDescription = null, modifier = Modifier.size(16.dp))
                Spacer(Modifier.width(4.dp))
                Text("Download Latest")
              }
            }
            if (session.hasPermission("DOC_REPO_VERSION")) {
              OutlinedButton(onClick = { versionPicker.launch(arrayOf("application/pdf", "image/*", "*/*")) }, enabled = !busy, modifier = Modifier.weight(1f)) {
                Text("New Version")
              }
            }
          }
        }
      }
    }

    item { Text("Version History (${detail.versions.size})", style = MaterialTheme.typography.titleMedium) }
    items(detail.versions, key = { it.id }) { v ->
      Card(
        shape = RoundedCornerShape(14.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.55f)),
      ) {
        Row(modifier = Modifier.fillMaxWidth().padding(14.dp), verticalAlignment = Alignment.CenterVertically) {
          Column(modifier = Modifier.weight(1f)) {
            Text("Version ${v.versionNumber} · ${v.originalName}", style = MaterialTheme.typography.titleSmall)
            Text("${(v.sizeBytes / 1024).coerceAtLeast(1)} KB · ${formatShortDate(v.createdAt)}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          }
          if (session.hasPermission("DOC_REPO_DOWNLOAD")) {
            IconButton(onClick = { onDownload(v.originalName, v.versionNumber) }) {
              Icon(Icons.Default.Download, contentDescription = "Download version")
            }
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }
}

// ---------------- LEGAL MANAGEMENT ----------------

@Composable
fun LegalManagementWorkspaceScreen(
  session: SessionState,
  lookups: AppLookups,
  dashboard: LegalDashboardModel,
  advisers: List<LegalAdviserModel>,
  busy: Boolean,
  onOpenLegalCase: (String) -> Unit,
  onCreateAdviser: (name: String, type: String, enrollment: String, spec: String, mobile: String, email: String, jurId: String) -> Unit,
) {
  var tab by remember { mutableIntStateOf(0) }
  var showAddAdviser by remember { mutableStateOf(false) }

  Column(modifier = Modifier.fillMaxSize().testTag("legal_mgmt_workspace")) {
    TabRow(selectedTabIndex = tab) {
      Tab(selected = tab == 0, onClick = { tab = 0 }, text = { Text("Cases (${dashboard.cases.size})") })
      Tab(selected = tab == 1, onClick = { tab = 1 }, text = { Text("Advisers (${advisers.size})") })
    }
    LazyColumn(
      modifier = Modifier.fillMaxSize(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
          MetricCard("Active Cases", dashboard.activeCases.toString(), Icons.Default.Gavel, StatusPurpleFg, Modifier.weight(1f))
          MetricCard("Pending Actions", dashboard.pendingActions.toString(), Icons.Default.WarningAmber, StatusAmberFg, Modifier.weight(1f))
        }
      }
      if (tab == 1 && session.hasAnyPermission("LEGAL_ADVISER_MANAGE", "LEGAL_ASSIGN")) {
        item {
          Button(onClick = { showAddAdviser = true }, shape = RoundedCornerShape(12.dp), modifier = Modifier.fillMaxWidth()) {
            Icon(Icons.Default.Add, contentDescription = null)
            Spacer(Modifier.width(6.dp))
            Text("Register Legal Adviser")
          }
        }
      }
      if (busy && dashboard.cases.isEmpty() && advisers.isEmpty()) {
        item { LoadingStateCard("Loading legal management…") }
      } else if (tab == 0) {
        if (dashboard.cases.isEmpty()) {
          item { EmptyStateCard("No legal cases linked", "Cases escalated for legal review appear here.") }
        } else {
          items(dashboard.cases, key = { it.id }) { c ->
            Card(
              modifier = Modifier.fillMaxWidth().clickable { onOpenLegalCase(c.id) },
              shape = RoundedCornerShape(16.dp),
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
              border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
            ) {
              Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                  Text(c.caseNumber, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                  StatusPill(c.status)
                }
                Text(c.title, style = MaterialTheme.typography.titleMedium)
                Text("${c.caseType} · ${c.jurisdictionName}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
              }
            }
          }
        }
      } else {
        if (advisers.isEmpty()) {
          item { EmptyStateCard("No legal advisers listed", "Panel counsels and law officers will appear here.") }
        } else {
          items(advisers, key = { it.id }) { a ->
            Card(
              shape = RoundedCornerShape(16.dp),
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
              border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
            ) {
              Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                Text(a.name, style = MaterialTheme.typography.titleMedium)
                Text("${a.adviserType} · ${a.specialization ?: "General"} · ${a.activeAssignmentCount} active", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                if (!a.mobile.isNullOrBlank() || !a.email.isNullOrBlank()) {
                  Text(listOfNotNull(a.mobile, a.email).joinToString(" · "), style = MaterialTheme.typography.labelSmall)
                }
              }
            }
          }
        }
      }
      item { Spacer(Modifier.height(24.dp)) }
    }
  }

  if (showAddAdviser) {
    var name by remember { mutableStateOf("") }
    var type by remember { mutableStateOf("PANEL_COUNSEL") }
    var enroll by remember { mutableStateOf("") }
    var spec by remember { mutableStateOf("") }
    var mob by remember { mutableStateOf("") }
    var email by remember { mutableStateOf("") }
    var jur by remember { mutableStateOf(lookups.jurisdictions.firstOrNull()) }
    AlertDialog(
      onDismissRequest = { showAddAdviser = false },
      title = { Text("Add Legal Adviser") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = name, onValueChange = { name = it }, label = { Text("Full Name *") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("Adviser Type", type, listOf("PANEL_COUNSEL", "LAW_OFFICER", "STANDING_COUNSEL", "SPECIAL_PROSECUTOR"), { it }, { type = it })
          DropdownPickerField("Jurisdiction *", jur?.name.orEmpty(), lookups.jurisdictions, { it.name }, { jur = it })
          OutlinedTextField(value = enroll, onValueChange = { enroll = it }, label = { Text("Bar Enrollment No.") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = spec, onValueChange = { spec = it }, label = { Text("Specialization") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = mob, onValueChange = { mob = it }, label = { Text("Mobile") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Email") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = name.isNotBlank() && jur != null, onClick = {
          showAddAdviser = false
          onCreateAdviser(name.trim(), type, enroll.trim(), spec.trim(), mob.trim(), email.trim(), jur!!.id)
        }) { Text("Register") }
      },
      dismissButton = { TextButton(onClick = { showAddAdviser = false }) { Text("Cancel") } },
    )
  }
}

@Composable
fun LegalMgmtCaseDetailScreen(
  session: SessionState,
  detail: LegalManagementCaseDetailModel?,
  advisers: List<LegalAdviserModel>,
  busy: Boolean,
  onAssignAdviser: (adviserId: String, notes: String) -> Unit,
  onAddProgress: (assignmentId: String, progress: Int, note: String) -> Unit,
  onSubmitOpinion: (subject: String, opinionText: String, recommendation: String) -> Unit,
  onCreateAction: (actionType: String, title: String, desc: String, dueDate: String) -> Unit,
  onUpdateAction: (actionId: String, status: String, progress: Int) -> Unit,
) {
  if (detail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) { LoadingStateCard("Loading legal case…") }
    return
  }
  var showAssign by remember { mutableStateOf(false) }
  var showOpinion by remember { mutableStateOf(false) }
  var showAction by remember { mutableStateOf(false) }
  var progressAssignmentId by remember { mutableStateOf<String?>(null) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("legal_mgmt_detail"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.7f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(detail.caseNumber, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
            StatusPill(detail.status)
          }
          Text(detail.title, style = MaterialTheme.typography.titleLarge)
        }
      }
    }
    item {
      Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        if (session.hasPermission("LEGAL_ASSIGN")) {
          Button(onClick = { showAssign = true }, enabled = !busy) { Text("Assign Adviser") }
        }
        if (session.hasPermission("LEGAL_OPINION_SUBMIT")) {
          OutlinedButton(onClick = { showOpinion = true }, enabled = !busy) { Text("Submit Opinion") }
        }
        if (session.hasPermission("LEGAL_ACTION_MANAGE")) {
          OutlinedButton(onClick = { showAction = true }, enabled = !busy) { Text("Add Legal Action") }
        }
      }
    }
    item { Text("Assigned Advisers (${detail.assignments.size})", style = MaterialTheme.typography.titleMedium) }
    items(detail.assignments, key = { it.id }) { a ->
      Card(shape = RoundedCornerShape(14.dp), colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp), border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.55f))) {
        Row(modifier = Modifier.fillMaxWidth().padding(14.dp), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
          Column(modifier = Modifier.weight(1f)) {
            Text(a.adviserName, style = MaterialTheme.typography.titleSmall)
            Text("${a.adviserType} · Progress ${a.progressPercentage}%", style = MaterialTheme.typography.bodySmall)
          }
          Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(4.dp)) {
            StatusPill(a.status)
            if (session.hasAnyPermission("LEGAL_ASSIGN", "LEGAL_ACTION_MANAGE")) {
              TextButton(onClick = { progressAssignmentId = a.id }) { Text("Update") }
            }
          }
        }
      }
    }
    item { Text("Legal Opinions (${detail.opinions.size})", style = MaterialTheme.typography.titleMedium) }
    items(detail.opinions, key = { it.id }) { o ->
      Card(shape = RoundedCornerShape(14.dp), colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp), border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.55f))) {
        Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(o.subject, style = MaterialTheme.typography.titleSmall, modifier = Modifier.weight(1f))
            StatusPill(o.status)
          }
          Text(o.opinionText, style = MaterialTheme.typography.bodySmall)
          o.recommendation?.takeIf { it.isNotBlank() }?.let { Text("Recommendation: $it", style = MaterialTheme.typography.labelMedium, color = MaterialTheme.colorScheme.primary) }
        }
      }
    }
    item { Text("Legal Actions (${detail.actions.size})", style = MaterialTheme.typography.titleMedium) }
    items(detail.actions, key = { it.id }) { act ->
      Card(shape = RoundedCornerShape(14.dp), colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp), border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.55f))) {
        Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(act.title, style = MaterialTheme.typography.titleSmall, modifier = Modifier.weight(1f))
            StatusPill(act.status)
          }
          Text("${act.actionType} · Due ${formatShortDate(act.dueDate)} · ${act.progressPercentage}%", style = MaterialTheme.typography.bodySmall)
          if (session.hasPermission("LEGAL_ACTION_MANAGE") && act.status != "COMPLETED") {
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              TextButton(onClick = { onUpdateAction(act.id, "IN_PROGRESS", 50) }) { Text("In Progress") }
              TextButton(onClick = { onUpdateAction(act.id, "COMPLETED", 100) }) { Text("Mark Done") }
            }
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  progressAssignmentId?.let { asgId ->
    var pctText by remember { mutableStateOf("50") }
    var note by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { progressAssignmentId = null },
      title = { Text("Log Adviser Progress") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = pctText, onValueChange = { pctText = it.filter(Char::isDigit).take(3) }, label = { Text("Progress % (0–100)") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = note, onValueChange = { note = it }, label = { Text("Progress Note *") }, minLines = 2, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = note.isNotBlank(), onClick = {
          val pct = (pctText.toIntOrNull() ?: 50).coerceIn(0, 100)
          progressAssignmentId = null
          onAddProgress(asgId, pct, note.trim())
        }) { Text("Save") }
      },
      dismissButton = { TextButton(onClick = { progressAssignmentId = null }) { Text("Cancel") } },
    )
  }

  if (showAssign) {
    var picked by remember { mutableStateOf(advisers.firstOrNull()) }
    var notes by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showAssign = false },
      title = { Text("Assign Legal Adviser") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          DropdownPickerField("Adviser *", picked?.name.orEmpty(), advisers, { "${it.name} (${it.adviserType})" }, { picked = it })
          OutlinedTextField(value = notes, onValueChange = { notes = it }, label = { Text("Assignment Brief") }, minLines = 2, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = picked != null, onClick = { showAssign = false; onAssignAdviser(picked!!.id, notes.trim()) }) { Text("Assign") }
      },
      dismissButton = { TextButton(onClick = { showAssign = false }) { Text("Cancel") } },
    )
  }

  if (showOpinion) {
    var subject by remember { mutableStateOf("") }
    var text by remember { mutableStateOf("") }
    var rec by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showOpinion = false },
      title = { Text("Submit Legal Opinion") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = subject, onValueChange = { subject = it }, label = { Text("Subject *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = text, onValueChange = { text = it }, label = { Text("Opinion *") }, minLines = 3, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = rec, onValueChange = { rec = it }, label = { Text("Recommendation") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = subject.isNotBlank() && text.isNotBlank(), onClick = { showOpinion = false; onSubmitOpinion(subject.trim(), text.trim(), rec.trim()) }) { Text("Submit") }
      },
      dismissButton = { TextButton(onClick = { showOpinion = false }) { Text("Cancel") } },
    )
  }

  if (showAction) {
    var type by remember { mutableStateOf("FILING") }
    var title by remember { mutableStateOf("") }
    var desc by remember { mutableStateOf("") }
    var due by remember { mutableStateOf("2026-12-28") }
    AlertDialog(
      onDismissRequest = { showAction = false },
      title = { Text("Add Legal Action") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          DropdownPickerField("Action Type", type, listOf("FILING", "REPLY", "AFFIDAVIT", "ARGUMENT", "APPEAL"), { it }, { type = it })
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Title *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = desc, onValueChange = { desc = it }, label = { Text("Details") }, minLines = 2, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = due, onValueChange = { due = it }, label = { Text("Due Date (YYYY-MM-DD)") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = title.isNotBlank(), onClick = { showAction = false; onCreateAction(type, title.trim(), desc.trim(), due.trim()) }) { Text("Add") }
      },
      dismissButton = { TextButton(onClick = { showAction = false }) { Text("Cancel") } },
    )
  }
}

// ---------------- COMPLIANCE & CONTEMPT ----------------

@Composable
fun ComplianceWorkspaceScreen(
  session: SessionState,
  dashboard: ComplianceDashboardModel,
  obligations: List<ComplianceObligationModel>,
  busy: Boolean,
  onOpenCompliance: (String) -> Unit,
  onCreateObligation: (legalCaseId: String, title: String, desc: String, party: String, dueDate: String, priority: String) -> Unit,
) {
  var showCreate by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("compliance_workspace"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
          MetricCard("Active", dashboard.active.toString(), Icons.Default.Shield, StatusBlueFg, Modifier.weight(1f))
          MetricCard("Overdue", dashboard.overdue.toString(), Icons.Default.ErrorOutline, StatusRedFg, Modifier.weight(1f))
        }
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
          MetricCard("Escalated", dashboard.escalated.toString(), Icons.Default.WarningAmber, StatusAmberFg, Modifier.weight(1f))
          MetricCard("Contempt Flag", dashboard.contemptCandidates.toString(), Icons.Default.Gavel, StatusRedFg, Modifier.weight(1f))
        }
      }
    }
    if (session.hasPermission("COMPLIANCE_MANAGE")) {
      item {
        Button(onClick = { showCreate = true }, shape = RoundedCornerShape(12.dp), modifier = Modifier.fillMaxWidth()) {
          Icon(Icons.Default.Add, contentDescription = null)
          Spacer(Modifier.width(6.dp))
          Text("Create Compliance Obligation")
        }
      }
    }
    item { Text("Compliance Obligations (${obligations.size})", style = MaterialTheme.typography.titleMedium) }
    if (busy && obligations.isEmpty()) {
      item { LoadingStateCard("Loading compliance obligations…") }
    } else if (obligations.isEmpty()) {
      item { EmptyStateCard("No compliance obligations", "Tracked directives and ATR obligations appear here.") }
    } else {
      items(obligations, key = { it.id }) { ob ->
        Card(
          modifier = Modifier.fillMaxWidth().clickable { onOpenCompliance(ob.id) },
          shape = RoundedCornerShape(16.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
              Text(ob.complianceNumber, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
              StatusPill(ob.status)
            }
            Text(ob.title, style = MaterialTheme.typography.titleMedium)
            Text("Obligated: ${ob.obligatedPartyName} · Due ${formatShortDate(ob.dueDate)}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showCreate) {
    var caseId by remember { mutableStateOf("") }
    var title by remember { mutableStateOf("") }
    var desc by remember { mutableStateOf("") }
    var party by remember { mutableStateOf("") }
    var dueDate by remember { mutableStateOf("2026-12-30") }
    var priority by remember { mutableStateOf("HIGH") }
    AlertDialog(
      onDismissRequest = { showCreate = false },
      title = { Text("New Compliance Obligation") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = caseId, onValueChange = { caseId = it }, label = { Text("Legal Case ID *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Directive Title *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = party, onValueChange = { party = it }, label = { Text("Obligated Department / Party *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = dueDate, onValueChange = { dueDate = it }, label = { Text("Due Date (YYYY-MM-DD) *") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("Priority", priority, listOf("CRITICAL", "HIGH", "MEDIUM", "LOW"), { it }, { priority = it })
          OutlinedTextField(value = desc, onValueChange = { desc = it }, label = { Text("Details *") }, minLines = 2, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = caseId.isNotBlank() && title.isNotBlank() && party.isNotBlank() && desc.isNotBlank(), onClick = {
          showCreate = false
          onCreateObligation(caseId.trim(), title.trim(), desc.trim(), party.trim(), dueDate.trim(), priority)
        }) { Text("Create") }
      },
      dismissButton = { TextButton(onClick = { showCreate = false }) { Text("Cancel") } },
    )
  }
}

@Composable
fun ComplianceDetailScreen(
  session: SessionState,
  detail: ComplianceDetailModel?,
  busy: Boolean,
  onSubmitAtr: (result: String, text: String) -> Unit,
  onReviewAtr: (atrId: String, status: String, note: String) -> Unit,
  onEscalate: (reason: String) -> Unit,
  onReviewContempt: (status: String, reason: String) -> Unit,
  onClose: (note: String) -> Unit,
) {
  if (detail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) { LoadingStateCard("Loading compliance obligation…") }
    return
  }

  var showAtr by remember { mutableStateOf(false) }
  var showEscalate by remember { mutableStateOf(false) }
  var showContempt by remember { mutableStateOf(false) }
  var showClose by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("compliance_detail_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Card(
        shape = RoundedCornerShape(18.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.7f)),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(detail.obligation.complianceNumber, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
            StatusPill(detail.obligation.status)
          }
          Text(detail.obligation.title, style = MaterialTheme.typography.titleLarge)
          Text(detail.obligation.description, style = MaterialTheme.typography.bodyMedium)
          HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
          Text("Obligated Party: ${detail.obligation.obligatedPartyName}", style = MaterialTheme.typography.bodySmall)
          Text("Due Date: ${formatShortDate(detail.obligation.dueDate)} · Contempt: ${detail.obligation.contemptReviewStatus}", style = MaterialTheme.typography.bodySmall)
        }
      }
    }

    item {
      Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        if (session.hasPermission("COMPLIANCE_ATR_SUBMIT")) {
          Button(onClick = { showAtr = true }, enabled = !busy) { Text("Submit ATR") }
        }
        if (session.hasPermission("COMPLIANCE_ESCALATE")) {
          OutlinedButton(onClick = { showEscalate = true }, enabled = !busy) { Text("Escalate") }
        }
        if (session.hasPermission("COMPLIANCE_CONTEMPT_REVIEW")) {
          OutlinedButton(onClick = { showContempt = true }, enabled = !busy) { Text("Contempt Review") }
        }
        if (session.hasPermission("COMPLIANCE_MANAGE")) {
          OutlinedButton(onClick = { showClose = true }, enabled = !busy) { Text("Close") }
        }
      }
    }

    item { Text("Action Taken Reports (${detail.atrs.size})", style = MaterialTheme.typography.titleMedium) }
    items(detail.atrs, key = { it.id }) { atr ->
      Card(shape = RoundedCornerShape(14.dp), colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp), border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.6f))) {
        Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text("${atr.reportNumber} · ${atr.complianceResult}", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
            StatusPill(atr.status)
          }
          Text(atr.reportText, style = MaterialTheme.typography.bodyMedium)
          if (session.hasPermission("COMPLIANCE_ATR_REVIEW") && atr.status == "SUBMITTED") {
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              TextButton(onClick = { onReviewAtr(atr.id, "ACCEPTED", "Verified and accepted.") }) { Text("Accept ATR") }
              TextButton(onClick = { onReviewAtr(atr.id, "REJECTED", "Insufficient evidence; resubmit.") }) { Text("Reject ATR") }
            }
          }
        }
      }
    }

    item { TimelineSectionCard(title = "Compliance Audit Trail", entries = detail.events) }
    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showAtr) {
    var result by remember { mutableStateOf("COMPLIED") }
    var text by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showAtr = false },
      title = { Text("Submit Action Taken Report") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          DropdownPickerField("Compliance Result", result, listOf("COMPLIED", "PARTIALLY_COMPLIED", "NON_COMPLIED"), { it }, { result = it })
          OutlinedTextField(value = text, onValueChange = { text = it }, label = { Text("Report Details *") }, minLines = 3, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = { TextButton(enabled = text.trim().length >= 5, onClick = { showAtr = false; onSubmitAtr(result, text.trim()) }) { Text("Submit") } },
      dismissButton = { TextButton(onClick = { showAtr = false }) { Text("Cancel") } },
    )
  }

  if (showEscalate) {
    var reason by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showEscalate = false },
      title = { Text("Escalate Obligation") },
      text = { OutlinedTextField(value = reason, onValueChange = { reason = it }, label = { Text("Reason *") }, minLines = 2, modifier = Modifier.fillMaxWidth()) },
      confirmButton = { TextButton(enabled = reason.trim().length >= 3, onClick = { showEscalate = false; onEscalate(reason.trim()) }) { Text("Escalate") } },
      dismissButton = { TextButton(onClick = { showEscalate = false }) { Text("Cancel") } },
    )
  }

  if (showContempt) {
    var status by remember { mutableStateOf("UNDER_REVIEW") }
    var reason by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showContempt = false },
      title = { Text("Contempt Review") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          DropdownPickerField("Contempt Status", status, listOf("UNDER_REVIEW", "CONFIRMED", "CLEARED"), { it }, { status = it })
          OutlinedTextField(value = reason, onValueChange = { reason = it }, label = { Text("Remarks *") }, minLines = 2, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = { TextButton(enabled = reason.trim().length >= 3, onClick = { showContempt = false; onReviewContempt(status, reason.trim()) }) { Text("Save") } },
      dismissButton = { TextButton(onClick = { showContempt = false }) { Text("Cancel") } },
    )
  }

  if (showClose) {
    var note by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showClose = false },
      title = { Text("Close Compliance Obligation") },
      text = { OutlinedTextField(value = note, onValueChange = { note = it }, label = { Text("Closure Note *") }, minLines = 2, modifier = Modifier.fillMaxWidth()) },
      confirmButton = { TextButton(enabled = note.trim().length >= 3, onClick = { showClose = false; onClose(note.trim()) }) { Text("Close") } },
      dismissButton = { TextButton(onClick = { showClose = false }) { Text("Cancel") } },
    )
  }
}

// ---------------- REPORTS & MIS ----------------

@Composable
fun ReportsAndMisWorkspaceScreen(
  session: SessionState,
  summary: ReportSummaryModel,
  mis: MisReportModel,
  misPeriod: String,
  schedules: List<ReportScheduleModel>,
  busy: Boolean,
  onSelectPeriod: (String) -> Unit,
  onExport: (isMis: Boolean, format: String) -> Unit,
  onCreateSchedule: (name: String, reportType: String, format: String, frequency: String, emails: String) -> Unit,
  onToggleSchedule: (id: String, active: Boolean) -> Unit,
  onRunSchedule: (String) -> Unit,
) {
  val canExport = session.hasPermission("REPORT_EXPORT")
  var showCreateSchedule by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("reports_mis_workspace"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Row(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalAlignment = Alignment.CenterVertically) {
        Text("MIS Period:", style = MaterialTheme.typography.labelLarge)
        listOf("day" to "Daily", "month" to "Monthly", "year" to "Yearly").forEach { (key, label) ->
          FilterChip(selected = misPeriod == key, onClick = { onSelectPeriod(key) }, label = { Text(label) })
        }
      }
    }

    item {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
          MetricCard("Total Cases", mis.totalGrievances.takeIf { it > 0 }?.toString() ?: summary.total.toString(), Icons.Default.FolderOpen, StatusBlueFg, Modifier.weight(1f))
          MetricCard("Disposed", mis.disposedGrievances.takeIf { it > 0 }?.toString() ?: summary.resolved.toString(), Icons.Default.CheckCircle, StatusGreenFg, Modifier.weight(1f))
        }
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
          MetricCard("Pending", mis.pendingGrievances.toString(), Icons.Default.Assessment, StatusAmberFg, Modifier.weight(1f))
          MetricCard("SLA Breached", mis.slaBreached.takeIf { it > 0 }?.toString() ?: summary.breached.toString(), Icons.Default.ErrorOutline, StatusRedFg, Modifier.weight(1f))
        }
      }
    }

    if (canExport) {
      item {
        Card(
          shape = RoundedCornerShape(18.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp),
          border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.65f)),
        ) {
          Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Text("Export MIS Analytics", style = MaterialTheme.typography.titleMedium)
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              OutlinedButton(onClick = { onExport(true, "csv") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("MIS CSV") }
              OutlinedButton(onClick = { onExport(true, "xlsx") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("MIS XLSX") }
              OutlinedButton(onClick = { onExport(true, "pdf") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("MIS PDF") }
            }
            HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.35f))
            Text("Export Case Register", style = MaterialTheme.typography.titleSmall)
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              OutlinedButton(onClick = { onExport(false, "csv") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Cases CSV") }
              OutlinedButton(onClick = { onExport(false, "xlsx") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Cases XLSX") }
              OutlinedButton(onClick = { onExport(false, "pdf") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Cases PDF") }
            }
          }
        }
      }
    }

    if (mis.byStatus.isNotEmpty()) {
      item { BarBreakdownCard("MIS by Status", mis.byStatus, MaterialTheme.colorScheme.primary, ::formatStatusLabel) }
    }
    if (mis.byJurisdiction.isNotEmpty() || summary.byJurisdiction.isNotEmpty()) {
      item { BarBreakdownCard("By Jurisdiction", mis.byJurisdiction.ifEmpty { summary.byJurisdiction }, StatusBlueFg) }
    }
    if (mis.byCategory.isNotEmpty() || summary.byCategory.isNotEmpty()) {
      item { BarBreakdownCard("By Category", mis.byCategory.ifEmpty { summary.byCategory }, StatusPurpleFg) }
    }

    item {
      Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
        Text("Report Schedules (${schedules.size})", style = MaterialTheme.typography.titleMedium)
        if (canExport) {
          TextButton(onClick = { showCreateSchedule = true }) {
            Icon(Icons.Default.Add, contentDescription = null, modifier = Modifier.size(16.dp))
            Spacer(Modifier.width(4.dp))
            Text("New Schedule")
          }
        }
      }
    }
    if (schedules.isEmpty()) {
      item { EmptyStateCard("No scheduled reports", "Configure automated daily, weekly, or monthly report emails.") }
    } else {
      items(schedules, key = { it.id }) { sc ->
        Card(shape = RoundedCornerShape(14.dp), colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface), elevation = CardDefaults.cardElevation(defaultElevation = 4.dp), border = BorderStroke(1.dp, MaterialTheme.colorScheme.outline.copy(alpha = 0.6f))) {
          Row(modifier = Modifier.fillMaxWidth().padding(14.dp), verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            Column(modifier = Modifier.weight(1f)) {
              Text(sc.name, style = MaterialTheme.typography.titleSmall)
              Text("${sc.reportType} · ${sc.frequency} · ${sc.format.uppercase()}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
            if (canExport) {
              Switch(checked = sc.isActive, onCheckedChange = { onToggleSchedule(sc.id, it) })
              IconButton(onClick = { onRunSchedule(sc.id) }) {
                Icon(Icons.Default.PlayArrow, contentDescription = "Run report schedule")
              }
            }
          }
        }
      }
    }
    item { Spacer(Modifier.height(24.dp)) }
  }

  if (showCreateSchedule) {
    var name by remember { mutableStateOf("") }
    var reportType by remember { mutableStateOf("MIS") }
    var format by remember { mutableStateOf("pdf") }
    var freq by remember { mutableStateOf("WEEKLY") }
    var emails by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showCreateSchedule = false },
      title = { Text("Create Report Schedule") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = name, onValueChange = { name = it }, label = { Text("Schedule Name *") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("Report Type", reportType, listOf("MIS", "CASES"), { it }, { reportType = it })
          DropdownPickerField("Format", format, listOf("pdf", "xlsx", "csv"), { it.uppercase() }, { format = it })
          DropdownPickerField("Frequency", freq, listOf("DAILY", "WEEKLY", "MONTHLY"), { it }, { freq = it })
          OutlinedTextField(value = emails, onValueChange = { emails = it }, label = { Text("Recipient Emails (comma-separated) *") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = name.isNotBlank() && emails.isNotBlank(), onClick = {
          showCreateSchedule = false
          onCreateSchedule(name.trim(), reportType, format, freq, emails.trim())
        }) { Text("Create") }
      },
      dismissButton = { TextButton(onClick = { showCreateSchedule = false }) { Text("Cancel") } },
    )
  }
}
