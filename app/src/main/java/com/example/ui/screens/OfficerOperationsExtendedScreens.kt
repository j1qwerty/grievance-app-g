package com.example.ui.screens

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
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
import androidx.compose.material.icons.filled.Balance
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
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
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
import com.example.ui.components.AppTopTabBar
import com.example.ui.components.AppTopTabItem
import com.example.ui.components.BarBreakdownCard
import com.example.ui.components.CollapsibleSearchFilterSortBar
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.MetricCard
import com.example.ui.components.StatusPill
import com.example.ui.components.TimelineSectionCard
import com.example.ui.components.appCardBorder
import com.example.ui.components.appCardShadow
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
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var activeTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 3)) }
  LaunchedEffect(initialTab, tabNavTick) { activeTab = initialTab.coerceIn(0, 3) }
  var searchQuery by remember { mutableStateOf("") }
  var sectionFilter by remember { mutableStateOf<String?>(null) }
  var sortBy by remember { mutableStateOf("newest") }
  var showDispatch by remember { mutableStateOf(false) }

  val inTransitCount = remember(movements) { movements.count { it.status.equals("IN_TRANSIT", true) } }
  val receivedCount = remember(movements) { movements.count { it.status.equals("RECEIVED", true) } }
  val returnedCount = remember(movements) { movements.count { it.status.equals("RETURNED", true) } }
  val sections = remember(movements) { movements.map { it.toSection }.filter { it.isNotBlank() }.distinct().sorted() }

  val topTabs = remember(movements.size, inTransitCount, receivedCount, returnedCount) {
    listOf(
      AppTopTabItem("all", "All", movements.size),
      AppTopTabItem("in_transit", "In Transit", inTransitCount),
      AppTopTabItem("received", "Received", receivedCount),
      AppTopTabItem("returned", "Returned", returnedCount),
    )
  }

  val filtered = remember(movements, activeTab, searchQuery, sectionFilter, sortBy) {
    val q = searchQuery.trim().lowercase()
    val statusForTab = when (activeTab) {
      1 -> "IN_TRANSIT"
      2 -> "RECEIVED"
      3 -> "RETURNED"
      else -> null
    }
    val list = movements.filter { m ->
      val matchTab = statusForTab == null || m.status.equals(statusForTab, true)
      val matchSection = sectionFilter == null || m.toSection.equals(sectionFilter, true)
      val matchQ = q.isEmpty() ||
        m.fileReference.lowercase().contains(q) ||
        (m.grievanceReference?.lowercase()?.contains(q) == true) ||
        (m.caseNumber?.lowercase()?.contains(q) == true) ||
        (m.fromSection?.lowercase()?.contains(q) == true) ||
        m.toSection.lowercase().contains(q) ||
        m.purpose.lowercase().contains(q)
      matchTab && matchSection && matchQ
    }
    when (sortBy) {
      "oldest" -> list.sortedBy { it.dispatchedAt ?: "" }
      "ref" -> list.sortedBy { it.fileReference }
      else -> list.sortedByDescending { it.dispatchedAt ?: "" }
    }
  }

  Column(modifier = Modifier.fillMaxSize().testTag("file_movements_workspace")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "movements_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      if (session.hasAnyPermission("FILE_MOVEMENT_MANAGE", "FILE_MOVEMENT_DISPATCH")) {
        item {
          Button(onClick = { showDispatch = true }, shape = RoundedCornerShape(14.dp), modifier = Modifier.fillMaxWidth()) {
            Icon(Icons.Default.LocalShipping, contentDescription = null)
            Spacer(Modifier.width(6.dp))
            Text("Dispatch Physical File")
          }
        }
      }

      item {
        CollapsibleSearchFilterSortBar(
          summaryText = "${filtered.size} of ${movements.size} files",
          searchQuery = searchQuery,
          onSearchQueryChange = { searchQuery = it },
          searchPlaceholder = "Search file ref, section, purpose…",
          activeFilterCount = if (sectionFilter != null) 1 else 0,
          sortOptions = listOf("newest" to "Newest Dispatch", "oldest" to "Oldest First", "ref" to "File Reference"),
          selectedSort = sortBy,
          defaultSort = "newest",
          onSelectSort = { sortBy = it },
          onResetAll = {
            searchQuery = ""
            sectionFilter = null
            sortBy = "newest"
          },
          testTagPrefix = "movements",
          filterContent = {
            if (sections.isNotEmpty()) {
              DropdownPickerField(
                label = "Destination Section",
                selectedLabel = sectionFilter ?: "All Sections",
                items = listOf("All Sections") + sections,
                itemLabel = { it },
                onSelect = { sectionFilter = if (it == "All Sections") null else it },
              )
            } else {
              Text("No section filters available yet.", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
          },
        )
      }

      if (busy && movements.isEmpty()) {
        item { LoadingStateCard("Loading file movements…") }
      } else if (filtered.isEmpty()) {
        item { EmptyStateCard("No file movements match", "Physical docket dispatches and receipts appear here.") }
      } else {
        items(filtered, key = { it.id }) { m ->
          val shape = RoundedCornerShape(18.dp)
          Card(
            modifier = Modifier
              .fillMaxWidth()
              .appCardShadow(elevation = 6.dp, shape = shape)
              .clickable { onOpenMovement(m.id) },
            shape = shape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
              Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                Text(m.fileReference, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                StatusPill(m.status)
              }
              Text("${m.fromSection ?: "Desk"} → ${m.toSection}", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
              Text(m.purpose, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
              Text(
                listOfNotNull(
                  "Dispatched ${formatShortDate(m.dispatchedAt)}",
                  m.currentHolderName?.let { "Holder: $it" },
                ).joinToString(" · "),
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
              )
            }
          }
        }
      }
      item { Spacer(Modifier.height(24.dp)) }
    }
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
  var activeTab by remember { mutableIntStateOf(0) }
  var actionMode by remember { mutableStateOf<String?>(null) }

  val topTabs = remember(detail.trail.size) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("trail", "Custody Trail", detail.trail.size),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("file_movement_detail")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "movement_detail_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        val shape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
          shape = shape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
              Text(detail.movement.fileReference, style = MaterialTheme.typography.titleMedium, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
              StatusPill(detail.movement.status)
            }
            Text("${detail.movement.fromSection ?: "Desk"} → ${detail.movement.toSection}", style = MaterialTheme.typography.titleLarge)
            if (session.hasAnyPermission("FILE_MOVEMENT_MANAGE", "FILE_MOVEMENT_DISPATCH")) {
              Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                Button(onClick = { actionMode = "RECEIVE" }, enabled = !busy, shape = RoundedCornerShape(10.dp), modifier = Modifier.weight(1f)) { Text("Mark Received") }
                OutlinedButton(onClick = { actionMode = "RETURN" }, enabled = !busy, shape = RoundedCornerShape(10.dp), modifier = Modifier.weight(1f)) { Text("Return File") }
              }
            }
          }
        }
      }

      if (activeTab == 0) {
        item {
          val shape = RoundedCornerShape(18.dp)
          Card(
            modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
            shape = shape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
              Text("Movement Details", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
              OpsDetailMetaRow("Purpose", detail.movement.purpose)
              OpsDetailMetaRow("Current Holder", detail.movement.currentHolderName ?: "—")
              OpsDetailMetaRow("Linked Grievance", detail.movement.grievanceReference ?: "—")
              OpsDetailMetaRow("Linked Case", detail.movement.caseNumber ?: "—")
              OpsDetailMetaRow("Dispatched At", formatShortDate(detail.movement.dispatchedAt))
              OpsDetailMetaRow("Received At", formatShortDate(detail.movement.receivedAt))
              detail.movement.remarks?.takeIf { it.isNotBlank() }?.let {
                HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
                Text("Remarks: $it", style = MaterialTheme.typography.bodySmall)
              }
            }
          }
        }
      } else {
        if (detail.trail.isEmpty()) {
          item { EmptyStateCard("No trail entries", "Handover hops for this docket will appear here.") }
        } else {
          items(detail.trail, key = { it.id }) { hop ->
            val shape = RoundedCornerShape(16.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                  Text("${hop.fromSection ?: "Origin"} → ${hop.toSection}", style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                  StatusPill(hop.status)
                }
                Text(hop.purpose, style = MaterialTheme.typography.bodySmall)
                Text("Dispatched ${formatShortDate(hop.dispatchedAt)} · Received ${formatShortDate(hop.receivedAt)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
              }
            }
          }
        }
      }
      item { Spacer(Modifier.height(24.dp)) }
    }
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
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var activeTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 3)) }
  LaunchedEffect(initialTab, tabNavTick) { activeTab = initialTab.coerceIn(0, 3) }
  var searchQuery by remember { mutableStateOf("") }
  var categoryFilter by remember { mutableStateOf<String?>(null) }
  var scanFilter by remember { mutableStateOf<String?>(null) }
  var sortBy by remember { mutableStateOf("newest") }
  var showUpload by remember { mutableStateOf(false) }

  val internalCount = remember(documents) { documents.count { it.visibility.equals("INTERNAL", true) } }
  val publicCount = remember(documents) { documents.count { it.visibility.equals("PUBLIC", true) } }
  val restrictedCount = remember(documents) { documents.count { it.visibility.equals("RESTRICTED", true) } }

  val topTabs = remember(documents.size, internalCount, publicCount, restrictedCount) {
    listOf(
      AppTopTabItem("all", "All", documents.size),
      AppTopTabItem("internal", "Internal", internalCount),
      AppTopTabItem("public", "Public", publicCount),
      AppTopTabItem("restricted", "Restricted", restrictedCount),
    )
  }

  val filtered = remember(documents, activeTab, searchQuery, categoryFilter, scanFilter, sortBy) {
    val q = searchQuery.trim().lowercase()
    val visForTab = when (activeTab) {
      1 -> "INTERNAL"
      2 -> "PUBLIC"
      3 -> "RESTRICTED"
      else -> null
    }
    val list = documents.filter { d ->
      val matchTab = visForTab == null || d.visibility.equals(visForTab, true)
      val matchCat = categoryFilter == null || d.category.equals(categoryFilter, true)
      val matchScan = scanFilter == null || d.scanStatus.equals(scanFilter, true)
      val matchQ = q.isEmpty() ||
        d.documentNumber.lowercase().contains(q) ||
        d.title.lowercase().contains(q) ||
        d.originalName.lowercase().contains(q) ||
        d.jurisdictionName.lowercase().contains(q)
      matchTab && matchCat && matchScan && matchQ
    }
    when (sortBy) {
      "oldest" -> list.sortedBy { it.createdAt ?: "" }
      "title" -> list.sortedBy { it.title }
      "size" -> list.sortedByDescending { it.sizeBytes }
      else -> list.sortedByDescending { it.createdAt ?: "" }
    }
  }

  Column(modifier = Modifier.fillMaxSize().testTag("doc_repo_workspace")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "doc_repo_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      if (session.hasPermission("DOC_REPO_UPLOAD")) {
        item {
          Button(onClick = { showUpload = true }, shape = RoundedCornerShape(14.dp), modifier = Modifier.fillMaxWidth()) {
            Icon(Icons.Default.UploadFile, contentDescription = null)
            Spacer(Modifier.width(6.dp))
            Text("Upload Repository Document")
          }
        }
      }

      item {
        val activeFilters = listOfNotNull(categoryFilter, scanFilter).size
        CollapsibleSearchFilterSortBar(
          summaryText = "${filtered.size} of ${documents.size} documents",
          searchQuery = searchQuery,
          onSearchQueryChange = { searchQuery = it },
          searchPlaceholder = "Search doc no, title, filename…",
          activeFilterCount = activeFilters,
          sortOptions = listOf(
            "newest" to "Newest First",
            "oldest" to "Oldest First",
            "title" to "Title A–Z",
            "size" to "Largest File",
          ),
          selectedSort = sortBy,
          defaultSort = "newest",
          onSelectSort = { sortBy = it },
          onResetAll = {
            searchQuery = ""
            categoryFilter = null
            scanFilter = null
            sortBy = "newest"
          },
          testTagPrefix = "doc_repo",
          filterContent = {
            Text("Document Category", style = MaterialTheme.typography.labelMedium)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
              FilterChip(selected = categoryFilter == null, onClick = { categoryFilter = null }, label = { Text("All") })
              listOf("ORDER", "CIRCULAR", "LEGAL_OPINION", "ATR", "EVIDENCE", "REPORT").forEach { c ->
                FilterChip(
                  selected = categoryFilter == c,
                  onClick = { categoryFilter = if (categoryFilter == c) null else c },
                  label = { Text(formatStatusLabel(c)) },
                )
              }
            }
            Text("Scan Status", style = MaterialTheme.typography.labelMedium)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
              FilterChip(selected = scanFilter == null, onClick = { scanFilter = null }, label = { Text("All") })
              listOf("CLEAN", "PENDING", "FLAGGED").forEach { s ->
                FilterChip(
                  selected = scanFilter == s,
                  onClick = { scanFilter = if (scanFilter == s) null else s },
                  label = { Text(formatStatusLabel(s)) },
                )
              }
            }
          },
        )
      }

      if (busy && documents.isEmpty()) {
        item { LoadingStateCard("Loading document repository…") }
      } else if (filtered.isEmpty()) {
        item { EmptyStateCard("No repository documents match", "Official circulars, orders, and case records appear here.") }
      } else {
        items(filtered, key = { it.id }) { d ->
          val shape = RoundedCornerShape(18.dp)
          Card(
            modifier = Modifier
              .fillMaxWidth()
              .appCardShadow(elevation = 6.dp, shape = shape)
              .clickable { onOpenDoc(d.id) },
            shape = shape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
              Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                Text("${d.documentNumber} · v${d.currentVersion}", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                StatusPill(d.visibility)
              }
              Text(d.title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
              Text(
                "${formatStatusLabel(d.category)} · ${d.originalName} · ${(d.sizeBytes / 1024).coerceAtLeast(1)} KB",
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
              )
            }
          }
        }
      }
      item { Spacer(Modifier.height(24.dp)) }
    }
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
          DropdownPickerField("Category", category, listOf("ORDER", "CIRCULAR", "LEGAL_OPINION", "ATR", "EVIDENCE", "REPORT"), { formatStatusLabel(it) }, { category = it })
          DropdownPickerField("Visibility", visibility, listOf("INTERNAL", "RESTRICTED", "PUBLIC"), { formatStatusLabel(it) }, { visibility = it })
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
  var activeTab by remember { mutableIntStateOf(0) }
  val ctx = LocalContext.current
  val versionPicker = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
    if (uri != null) readUriToSelectedFile(ctx, uri).getOrNull()?.let(onAddVersion)
  }

  val topTabs = remember(detail.versions.size) {
    listOf(
      AppTopTabItem("details", "Details"),
      AppTopTabItem("versions", "Version History", detail.versions.size),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("repo_doc_detail")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "repo_doc_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        val shape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
          shape = shape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
              Text("${detail.doc.documentNumber} · v${detail.doc.currentVersion}", style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
              StatusPill(detail.doc.visibility)
            }
            Text(detail.doc.title, style = MaterialTheme.typography.titleLarge)
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              if (session.hasPermission("DOC_REPO_DOWNLOAD")) {
                Button(onClick = { onDownload(detail.doc.originalName, null) }, enabled = !busy, shape = RoundedCornerShape(10.dp), modifier = Modifier.weight(1f)) {
                  Icon(Icons.Default.Download, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(4.dp))
                  Text("Download Latest")
                }
              }
              if (session.hasPermission("DOC_REPO_VERSION")) {
                OutlinedButton(onClick = { versionPicker.launch(arrayOf("application/pdf", "image/*", "*/*")) }, enabled = !busy, shape = RoundedCornerShape(10.dp), modifier = Modifier.weight(1f)) {
                  Text("New Version")
                }
              }
            }
          }
        }
      }

      if (activeTab == 0) {
        item {
          val shape = RoundedCornerShape(18.dp)
          Card(
            modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
            shape = shape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
              Text("Document Metadata", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
              OpsDetailMetaRow("Document No.", detail.doc.documentNumber)
              OpsDetailMetaRow("Category", formatStatusLabel(detail.doc.category))
              OpsDetailMetaRow("Visibility", formatStatusLabel(detail.doc.visibility))
              OpsDetailMetaRow("File Name", detail.doc.originalName)
              OpsDetailMetaRow("MIME Type", detail.doc.mimeType)
              OpsDetailMetaRow("File Size", "${(detail.doc.sizeBytes / 1024).coerceAtLeast(1)} KB")
              OpsDetailMetaRow("Security Scan", formatStatusLabel(detail.doc.scanStatus))
              OpsDetailMetaRow("Jurisdiction", detail.doc.jurisdictionName.ifBlank { "—" })
              OpsDetailMetaRow("Uploaded At", formatShortDate(detail.doc.createdAt))
            }
          }
        }
      } else {
        if (detail.versions.isEmpty()) {
          item { EmptyStateCard("No version entries", "Uploaded revisions of this document appear here.") }
        } else {
          items(detail.versions, key = { it.id }) { v ->
            val shape = RoundedCornerShape(16.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Row(modifier = Modifier.fillMaxWidth().padding(14.dp), verticalAlignment = Alignment.CenterVertically) {
                Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
                  Text("Version ${v.versionNumber} · ${v.originalName}", style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                  Text(
                    "${(v.sizeBytes / 1024).coerceAtLeast(1)} KB · ${formatStatusLabel(v.scanStatus)} · ${formatShortDate(v.createdAt)}",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                  )
                }
                if (session.hasPermission("DOC_REPO_DOWNLOAD")) {
                  IconButton(onClick = { onDownload(v.originalName, v.versionNumber) }) {
                    Icon(Icons.Default.Download, contentDescription = "Download version")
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
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var tab by remember { mutableIntStateOf(initialTab.coerceIn(0, 3)) }
  LaunchedEffect(initialTab, tabNavTick) { tab = initialTab.coerceIn(0, 3) }
  var showAddAdviser by remember { mutableStateOf(false) }

  var caseSearch by remember { mutableStateOf("") }
  var caseStatus by remember { mutableStateOf<String?>(null) }
  var caseSort by remember { mutableStateOf("number") }

  var actionSearch by remember { mutableStateOf("") }
  var actionStatus by remember { mutableStateOf<String?>(null) }
  var actionSort by remember { mutableStateOf("due") }

  var adviserSearch by remember { mutableStateOf("") }
  var adviserType by remember { mutableStateOf<String?>(null) }
  var adviserSort by remember { mutableStateOf("name") }

  val topTabs = remember(dashboard.cases.size, dashboard.pendingActionsList.size, advisers.size) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("cases", "Cases", dashboard.cases.size),
      AppTopTabItem("actions", "Pending Actions", dashboard.pendingActionsList.size),
      AppTopTabItem("advisers", "Advisers", advisers.size),
    )
  }

  val filteredCases = remember(dashboard.cases, caseSearch, caseStatus, caseSort) {
    val q = caseSearch.trim().lowercase()
    val list = dashboard.cases.filter { c ->
      val matchStatus = caseStatus == null || c.status.equals(caseStatus, true)
      val matchQ = q.isEmpty() || c.caseNumber.lowercase().contains(q) || c.title.lowercase().contains(q) || c.jurisdictionName.lowercase().contains(q)
      matchStatus && matchQ
    }
    when (caseSort) {
      "title" -> list.sortedBy { it.title }
      else -> list.sortedByDescending { it.caseNumber }
    }
  }

  val filteredActions = remember(dashboard.pendingActionsList, actionSearch, actionStatus, actionSort) {
    val q = actionSearch.trim().lowercase()
    val list = dashboard.pendingActionsList.filter { act ->
      val matchStatus = actionStatus == null || act.status.equals(actionStatus, true)
      val matchQ = q.isEmpty() || act.title.lowercase().contains(q) || act.caseNumber.lowercase().contains(q) || act.adviserName.lowercase().contains(q)
      matchStatus && matchQ
    }
    when (actionSort) {
      "progress" -> list.sortedByDescending { it.progressPercentage }
      else -> list.sortedBy { it.dueDate ?: "9999" }
    }
  }

  val filteredAdvisers = remember(advisers, adviserSearch, adviserType, adviserSort) {
    val q = adviserSearch.trim().lowercase()
    val list = advisers.filter { a ->
      val matchType = adviserType == null || a.adviserType.equals(adviserType, true)
      val matchQ = q.isEmpty() || a.name.lowercase().contains(q) || (a.specialization?.lowercase()?.contains(q) == true) || a.jurisdictionName.lowercase().contains(q)
      matchType && matchQ
    }
    when (adviserSort) {
      "workload" -> list.sortedByDescending { it.activeAssignmentCount }
      else -> list.sortedBy { it.name }
    }
  }

  Column(modifier = Modifier.fillMaxSize().testTag("legal_mgmt_workspace")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = tab,
      onSelect = { tab = it },
      testTagPrefix = "legal_mgmt_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      when (tab) {
        0 -> {
          item {
            Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
              Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                MetricCard("Total Cases", dashboard.totalCases.toString(), Icons.Default.Balance, StatusBlueFg, Modifier.weight(1f)) { tab = 1 }
                MetricCard("Active Cases", dashboard.activeCases.toString(), Icons.Default.Gavel, StatusPurpleFg, Modifier.weight(1f)) { tab = 1 }
              }
              Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                MetricCard("Pending Actions", dashboard.pendingActions.toString(), Icons.Default.WarningAmber, StatusAmberFg, Modifier.weight(1f)) { tab = 2 }
                MetricCard("Opinions", dashboard.submittedOpinions.toString(), Icons.Default.CheckCircle, StatusGreenFg, Modifier.weight(1f)) { tab = 1 }
              }
            }
          }
          if (dashboard.pendingActionsList.isNotEmpty()) {
            item { Text("Urgent Legal Actions", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold) }
            items(dashboard.pendingActionsList.take(4), key = { it.id }) { act ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier
                  .fillMaxWidth()
                  .appCardShadow(elevation = 5.dp, shape = shape)
                  .clickable { onOpenLegalCase(act.legalCaseId) },
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                    Text(act.caseNumber.ifBlank { formatStatusLabel(act.actionType) }, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                    StatusPill(act.status)
                  }
                  Text(act.title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                  Text("Due ${formatShortDate(act.dueDate)} · ${act.progressPercentage}% · ${act.adviserName.ifBlank { "Unassigned" }}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
          }
          if (dashboard.cases.isNotEmpty()) {
            item { Text("Recent Legal Cases", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold) }
            items(dashboard.cases.take(4), key = { it.id }) { c ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier
                  .fillMaxWidth()
                  .appCardShadow(elevation = 5.dp, shape = shape)
                  .clickable { onOpenLegalCase(c.id) },
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                    Text(c.caseNumber, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                    StatusPill(c.status)
                  }
                  Text(c.title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                }
              }
            }
          }
        }

        1 -> {
          item {
            CollapsibleSearchFilterSortBar(
              summaryText = "${filteredCases.size} of ${dashboard.cases.size} legal cases",
              searchQuery = caseSearch,
              onSearchQueryChange = { caseSearch = it },
              searchPlaceholder = "Search case number, title, jurisdiction…",
              activeFilterCount = if (caseStatus != null) 1 else 0,
              sortOptions = listOf("number" to "Case Number", "title" to "Title A–Z"),
              selectedSort = caseSort,
              defaultSort = "number",
              onSelectSort = { caseSort = it },
              onResetAll = {
                caseSearch = ""
                caseStatus = null
                caseSort = "number"
              },
              testTagPrefix = "legal_mgmt_cases",
              filterContent = {
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                  FilterChip(selected = caseStatus == null, onClick = { caseStatus = null }, label = { Text("All") })
                  listOf("OPEN", "HEARING_SCHEDULED", "ADJOURNED", "DISPOSED", "CLOSED").forEach { st ->
                    FilterChip(selected = caseStatus == st, onClick = { caseStatus = if (caseStatus == st) null else st }, label = { Text(formatStatusLabel(st)) })
                  }
                }
              },
            )
          }
          if (busy && dashboard.cases.isEmpty()) {
            item { LoadingStateCard("Loading legal cases…") }
          } else if (filteredCases.isEmpty()) {
            item { EmptyStateCard("No legal cases linked", "Cases escalated for legal review appear here.") }
          } else {
            items(filteredCases, key = { it.id }) { c ->
              val shape = RoundedCornerShape(18.dp)
              Card(
                modifier = Modifier
                  .fillMaxWidth()
                  .appCardShadow(elevation = 6.dp, shape = shape)
                  .clickable { onOpenLegalCase(c.id) },
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(c.caseNumber, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                    StatusPill(c.status)
                  }
                  Text(c.title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                  Text("${formatStatusLabel(c.caseType)} · ${c.jurisdictionName}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
          }
        }

        2 -> {
          item {
            CollapsibleSearchFilterSortBar(
              summaryText = "${filteredActions.size} of ${dashboard.pendingActionsList.size} actions",
              searchQuery = actionSearch,
              onSearchQueryChange = { actionSearch = it },
              searchPlaceholder = "Search action title, case no, adviser…",
              activeFilterCount = if (actionStatus != null) 1 else 0,
              sortOptions = listOf("due" to "Due Soonest", "progress" to "Highest Progress"),
              selectedSort = actionSort,
              defaultSort = "due",
              onSelectSort = { actionSort = it },
              onResetAll = {
                actionSearch = ""
                actionStatus = null
                actionSort = "due"
              },
              testTagPrefix = "legal_mgmt_actions",
              filterContent = {
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                  FilterChip(selected = actionStatus == null, onClick = { actionStatus = null }, label = { Text("All") })
                  listOf("OPEN", "IN_PROGRESS", "COMPLETED", "OVERDUE").forEach { st ->
                    FilterChip(selected = actionStatus == st, onClick = { actionStatus = if (actionStatus == st) null else st }, label = { Text(formatStatusLabel(st)) })
                  }
                }
              },
            )
          }
          if (filteredActions.isEmpty()) {
            item { EmptyStateCard("No pending legal actions", "Filings, replies, and affidavit tasks across your legal cases appear here.") }
          } else {
            items(filteredActions, key = { it.id }) { act ->
              val shape = RoundedCornerShape(18.dp)
              Card(
                modifier = Modifier
                  .fillMaxWidth()
                  .appCardShadow(elevation = 6.dp, shape = shape)
                  .clickable { onOpenLegalCase(act.legalCaseId) },
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(act.caseNumber.ifBlank { formatStatusLabel(act.actionType) }, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                    StatusPill(act.status)
                  }
                  Text(act.title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                  Text(
                    "${formatStatusLabel(act.actionType)} · Due ${formatShortDate(act.dueDate)} · ${act.progressPercentage}% · ${act.adviserName.ifBlank { "Unassigned" }}",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                  )
                }
              }
            }
          }
        }

        3 -> {
          if (session.hasAnyPermission("LEGAL_ADVISER_MANAGE", "LEGAL_ASSIGN")) {
            item {
              Button(onClick = { showAddAdviser = true }, shape = RoundedCornerShape(14.dp), modifier = Modifier.fillMaxWidth()) {
                Icon(Icons.Default.Add, contentDescription = null)
                Spacer(Modifier.width(6.dp))
                Text("Register Legal Adviser")
              }
            }
          }
          item {
            CollapsibleSearchFilterSortBar(
              summaryText = "${filteredAdvisers.size} of ${advisers.size} advisers",
              searchQuery = adviserSearch,
              onSearchQueryChange = { adviserSearch = it },
              searchPlaceholder = "Search adviser name, specialization…",
              activeFilterCount = if (adviserType != null) 1 else 0,
              sortOptions = listOf("name" to "Name A–Z", "workload" to "Active Workload"),
              selectedSort = adviserSort,
              defaultSort = "name",
              onSelectSort = { adviserSort = it },
              onResetAll = {
                adviserSearch = ""
                adviserType = null
                adviserSort = "name"
              },
              testTagPrefix = "legal_mgmt_advisers",
              filterContent = {
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                  FilterChip(selected = adviserType == null, onClick = { adviserType = null }, label = { Text("All Types") })
                  listOf("PANEL_COUNSEL", "LAW_OFFICER", "STANDING_COUNSEL", "SPECIAL_PROSECUTOR").forEach { tp ->
                    FilterChip(selected = adviserType == tp, onClick = { adviserType = if (adviserType == tp) null else tp }, label = { Text(formatStatusLabel(tp)) })
                  }
                }
              },
            )
          }
          if (filteredAdvisers.isEmpty()) {
            item { EmptyStateCard("No legal advisers listed", "Panel counsels and law officers will appear here.") }
          } else {
            items(filteredAdvisers, key = { it.id }) { a ->
              val shape = RoundedCornerShape(18.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(a.name, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold, modifier = Modifier.weight(1f))
                    StatusPill(a.adviserType)
                  }
                  Text("${a.specialization ?: "General"} · ${a.activeAssignmentCount} active · ${a.jurisdictionName}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  if (!a.mobile.isNullOrBlank() || !a.email.isNullOrBlank()) {
                    Text(listOfNotNull(a.mobile, a.email).joinToString(" · "), style = MaterialTheme.typography.labelSmall)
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
          DropdownPickerField("Adviser Type", type, listOf("PANEL_COUNSEL", "LAW_OFFICER", "STANDING_COUNSEL", "SPECIAL_PROSECUTOR"), { formatStatusLabel(it) }, { type = it })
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
  var activeTab by remember { mutableIntStateOf(0) }
  var showAssign by remember { mutableStateOf(false) }
  var showOpinion by remember { mutableStateOf(false) }
  var showAction by remember { mutableStateOf(false) }
  var progressAssignmentId by remember { mutableStateOf<String?>(null) }

  val topTabs = remember(detail.assignments.size, detail.opinions.size, detail.actions.size) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("team", "Legal Team", detail.assignments.size),
      AppTopTabItem("opinions", "Opinions", detail.opinions.size),
      AppTopTabItem("actions", "Actions", detail.actions.size),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("legal_mgmt_detail")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "legal_mgmt_detail_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        val shape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
          shape = shape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
              Text(detail.caseNumber, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
              StatusPill(detail.status)
            }
            Text(detail.title, style = MaterialTheme.typography.titleLarge)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              if (session.hasPermission("LEGAL_ASSIGN")) {
                Button(onClick = { showAssign = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Assign Adviser") }
              }
              if (session.hasPermission("LEGAL_OPINION_SUBMIT")) {
                OutlinedButton(onClick = { showOpinion = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Submit Opinion") }
              }
              if (session.hasPermission("LEGAL_ACTION_MANAGE")) {
                OutlinedButton(onClick = { showAction = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Add Legal Action") }
              }
            }
          }
        }
      }

      when (activeTab) {
        0 -> {
          item {
            Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
              MetricCard("Advisers", detail.assignments.size.toString(), Icons.Default.Balance, StatusBlueFg, Modifier.weight(1f)) { activeTab = 1 }
              MetricCard("Opinions", detail.opinions.size.toString(), Icons.Default.CheckCircle, StatusGreenFg, Modifier.weight(1f)) { activeTab = 2 }
              MetricCard("Actions", detail.actions.size.toString(), Icons.Default.Gavel, StatusPurpleFg, Modifier.weight(1f)) { activeTab = 3 }
            }
          }
        }

        1 -> {
          if (detail.assignments.isEmpty()) {
            item { EmptyStateCard("No advisers assigned", "Assign a panel counsel or law officer to this case.") }
          } else {
            items(detail.assignments, key = { it.id }) { a ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Row(modifier = Modifier.fillMaxWidth().padding(14.dp), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                  Column(modifier = Modifier.weight(1f)) {
                    Text(a.adviserName, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                    Text("${formatStatusLabel(a.adviserType)} · Progress ${a.progressPercentage}%", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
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
          }
        }

        2 -> {
          if (detail.opinions.isEmpty()) {
            item { EmptyStateCard("No legal opinions", "Submitted opinions and legal recommendations appear here.") }
          } else {
            items(detail.opinions, key = { it.id }) { o ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(o.subject, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold, modifier = Modifier.weight(1f))
                    StatusPill(o.status)
                  }
                  Text(o.opinionText, style = MaterialTheme.typography.bodySmall)
                  o.recommendation?.takeIf { it.isNotBlank() }?.let {
                    Text("Recommendation: $it", style = MaterialTheme.typography.labelMedium, color = MaterialTheme.colorScheme.primary)
                  }
                }
              }
            }
          }
        }

        3 -> {
          if (detail.actions.isEmpty()) {
            item { EmptyStateCard("No legal actions", "Track court filings, replies, and arguments here.") }
          } else {
            items(detail.actions, key = { it.id }) { act ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(act.title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold, modifier = Modifier.weight(1f))
                    StatusPill(act.status)
                  }
                  Text("${formatStatusLabel(act.actionType)} · Due ${formatShortDate(act.dueDate)} · ${act.progressPercentage}%", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  if (session.hasPermission("LEGAL_ACTION_MANAGE") && act.status != "COMPLETED") {
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                      TextButton(onClick = { onUpdateAction(act.id, "IN_PROGRESS", 50) }) { Text("In Progress") }
                      TextButton(onClick = { onUpdateAction(act.id, "COMPLETED", 100) }) { Text("Mark Done") }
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
          DropdownPickerField("Adviser *", picked?.name.orEmpty(), advisers, { "${it.name} (${formatStatusLabel(it.adviserType)})" }, { picked = it })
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
          DropdownPickerField("Action Type", type, listOf("FILING", "REPLY", "AFFIDAVIT", "ARGUMENT", "APPEAL"), { formatStatusLabel(it) }, { type = it })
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
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var activeTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 4)) }
  LaunchedEffect(initialTab, tabNavTick) { activeTab = initialTab.coerceIn(0, 4) }
  var searchQuery by remember { mutableStateOf("") }
  var priorityFilter by remember { mutableStateOf<String?>(null) }
  var statusFilter by remember { mutableStateOf<String?>(null) }
  var sortBy by remember { mutableStateOf("due") }
  var showCreate by remember { mutableStateOf(false) }

  val activeCount = remember(obligations) { obligations.count { !it.status.equals("CLOSED", true) && !it.status.equals("COMPLIED", true) } }
  val overdueCount = remember(obligations) { obligations.count { it.status.equals("OVERDUE", true) } }
  val escalatedCount = remember(obligations) { obligations.count { it.escalationLevel > 0 || it.status.equals("ESCALATED", true) } }
  val contemptCount = remember(obligations) { obligations.count { it.contemptCandidate || !it.contemptReviewStatus.equals("NOT_FLAGGED", true) } }

  val topTabs = remember(obligations.size, activeCount, overdueCount, escalatedCount, contemptCount) {
    listOf(
      AppTopTabItem("all", "All", obligations.size),
      AppTopTabItem("active", "Active", activeCount),
      AppTopTabItem("overdue", "Overdue", overdueCount),
      AppTopTabItem("escalated", "Escalated", escalatedCount),
      AppTopTabItem("contempt", "Contempt", contemptCount),
    )
  }

  val filtered = remember(obligations, activeTab, searchQuery, priorityFilter, statusFilter, sortBy) {
    val q = searchQuery.trim().lowercase()
    val list = obligations.filter { ob ->
      val matchTab = when (activeTab) {
        1 -> !ob.status.equals("CLOSED", true) && !ob.status.equals("COMPLIED", true)
        2 -> ob.status.equals("OVERDUE", true)
        3 -> ob.escalationLevel > 0 || ob.status.equals("ESCALATED", true)
        4 -> ob.contemptCandidate || !ob.contemptReviewStatus.equals("NOT_FLAGGED", true)
        else -> true
      }
      val matchPriority = priorityFilter == null || ob.priority.equals(priorityFilter, true)
      val matchStatus = statusFilter == null || ob.status.equals(statusFilter, true)
      val matchQ = q.isEmpty() ||
        ob.complianceNumber.lowercase().contains(q) ||
        ob.title.lowercase().contains(q) ||
        ob.obligatedPartyName.lowercase().contains(q) ||
        ob.caseNumber.lowercase().contains(q)
      matchTab && matchPriority && matchStatus && matchQ
    }
    when (sortBy) {
      "priority" -> list.sortedBy {
        when (it.priority.uppercase()) {
          "CRITICAL" -> 0
          "HIGH" -> 1
          "MEDIUM" -> 2
          else -> 3
        }
      }
      "escalation" -> list.sortedByDescending { it.escalationLevel }
      "number" -> list.sortedBy { it.complianceNumber }
      else -> list.sortedBy { it.dueDate }
    }
  }

  Column(modifier = Modifier.fillMaxSize().testTag("compliance_workspace")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "compliance_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
            MetricCard("Active", dashboard.active.toString(), Icons.Default.Shield, StatusBlueFg, Modifier.weight(1f)) { activeTab = 1 }
            MetricCard("Overdue", dashboard.overdue.toString(), Icons.Default.ErrorOutline, StatusRedFg, Modifier.weight(1f)) { activeTab = 2 }
          }
          Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
            MetricCard("Escalated", dashboard.escalated.toString(), Icons.Default.WarningAmber, StatusAmberFg, Modifier.weight(1f)) { activeTab = 3 }
            MetricCard("Contempt Flag", dashboard.contemptCandidates.toString(), Icons.Default.Gavel, StatusRedFg, Modifier.weight(1f)) { activeTab = 4 }
          }
        }
      }

      if (session.hasPermission("COMPLIANCE_MANAGE")) {
        item {
          Button(onClick = { showCreate = true }, shape = RoundedCornerShape(14.dp), modifier = Modifier.fillMaxWidth()) {
            Icon(Icons.Default.Add, contentDescription = null)
            Spacer(Modifier.width(6.dp))
            Text("Create Compliance Obligation")
          }
        }
      }

      item {
        val activeFilters = listOfNotNull(priorityFilter, statusFilter).size
        CollapsibleSearchFilterSortBar(
          summaryText = "${filtered.size} of ${obligations.size} obligations",
          searchQuery = searchQuery,
          onSearchQueryChange = { searchQuery = it },
          searchPlaceholder = "Search compliance no, directive, department…",
          activeFilterCount = activeFilters,
          sortOptions = listOf(
            "due" to "Due Date",
            "priority" to "Highest Priority",
            "escalation" to "Escalation Level",
            "number" to "Compliance No.",
          ),
          selectedSort = sortBy,
          defaultSort = "due",
          onSelectSort = { sortBy = it },
          onResetAll = {
            searchQuery = ""
            priorityFilter = null
            statusFilter = null
            sortBy = "due"
          },
          testTagPrefix = "compliance",
          filterContent = {
            Text("Priority", style = MaterialTheme.typography.labelMedium)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
              FilterChip(selected = priorityFilter == null, onClick = { priorityFilter = null }, label = { Text("All") })
              listOf("CRITICAL", "HIGH", "MEDIUM", "LOW").forEach { p ->
                FilterChip(selected = priorityFilter == p, onClick = { priorityFilter = if (priorityFilter == p) null else p }, label = { Text(formatStatusLabel(p)) })
              }
            }
            Text("Status", style = MaterialTheme.typography.labelMedium)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
              FilterChip(selected = statusFilter == null, onClick = { statusFilter = null }, label = { Text("All") })
              listOf("PENDING", "IN_PROGRESS", "OVERDUE", "ESCALATED", "COMPLIED", "CLOSED").forEach { st ->
                FilterChip(selected = statusFilter == st, onClick = { statusFilter = if (statusFilter == st) null else st }, label = { Text(formatStatusLabel(st)) })
              }
            }
          },
        )
      }

      if (busy && obligations.isEmpty()) {
        item { LoadingStateCard("Loading compliance obligations…") }
      } else if (filtered.isEmpty()) {
        item { EmptyStateCard("No compliance obligations match", "Tracked directives and ATR obligations appear here.") }
      } else {
        items(filtered, key = { it.id }) { ob ->
          val shape = RoundedCornerShape(18.dp)
          Card(
            modifier = Modifier
              .fillMaxWidth()
              .appCardShadow(elevation = 6.dp, shape = shape)
              .clickable { onOpenCompliance(ob.id) },
            shape = shape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
              Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                Text("${ob.complianceNumber} · ${formatStatusLabel(ob.priority)}", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                StatusPill(ob.status)
              }
              Text(ob.title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
              Text(
                "Obligated: ${ob.obligatedPartyName} · Due ${formatShortDate(ob.dueDate)}",
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
              )
            }
          }
        }
      }
      item { Spacer(Modifier.height(24.dp)) }
    }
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
          DropdownPickerField("Priority", priority, listOf("CRITICAL", "HIGH", "MEDIUM", "LOW"), { formatStatusLabel(it) }, { priority = it })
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

  var activeTab by remember { mutableIntStateOf(0) }
  var showAtr by remember { mutableStateOf(false) }
  var showEscalate by remember { mutableStateOf(false) }
  var showContempt by remember { mutableStateOf(false) }
  var showClose by remember { mutableStateOf(false) }

  val topTabs = remember(detail.atrs.size, detail.events.size) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("atrs", "ATRs", detail.atrs.size),
      AppTopTabItem("audit", "Audit Trail", detail.events.size),
      AppTopTabItem("actions", "Contempt & Actions"),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("compliance_detail_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "compliance_detail_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        val shape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
          shape = shape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
              Text(detail.obligation.complianceNumber, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
              StatusPill(detail.obligation.status)
            }
            Text(detail.obligation.title, style = MaterialTheme.typography.titleLarge)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              if (session.hasPermission("COMPLIANCE_ATR_SUBMIT")) {
                Button(onClick = { showAtr = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Submit ATR") }
              }
              if (session.hasPermission("COMPLIANCE_ESCALATE")) {
                OutlinedButton(onClick = { showEscalate = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Escalate") }
              }
              if (session.hasPermission("COMPLIANCE_CONTEMPT_REVIEW")) {
                OutlinedButton(onClick = { showContempt = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Contempt") }
              }
              if (session.hasPermission("COMPLIANCE_MANAGE")) {
                OutlinedButton(onClick = { showClose = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Close") }
              }
            }
          }
        }
      }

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
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text("Obligation Details", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                Text(detail.obligation.description, style = MaterialTheme.typography.bodyMedium)
                HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
                OpsDetailMetaRow("Obligated Party", detail.obligation.obligatedPartyName)
                OpsDetailMetaRow("Linked Case", detail.obligation.caseNumber.ifBlank { "—" })
                OpsDetailMetaRow("Jurisdiction", detail.obligation.jurisdictionName.ifBlank { "—" })
                OpsDetailMetaRow("Due Date", formatShortDate(detail.obligation.dueDate))
                OpsDetailMetaRow("Priority", formatStatusLabel(detail.obligation.priority))
                OpsDetailMetaRow("Escalation Level", "L${detail.obligation.escalationLevel}")
                OpsDetailMetaRow("Contempt Status", formatStatusLabel(detail.obligation.contemptReviewStatus))
              }
            }
          }
        }

        1 -> {
          if (detail.atrs.isEmpty()) {
            item { EmptyStateCard("No ATRs submitted", "Action Taken Reports filed by obligated departments appear here.") }
          } else {
            items(detail.atrs, key = { it.id }) { atr ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text("${atr.reportNumber} · ${formatStatusLabel(atr.complianceResult)}", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                    StatusPill(atr.status)
                  }
                  Text(atr.reportText, style = MaterialTheme.typography.bodyMedium)
                  atr.reviewerNote?.takeIf { it.isNotBlank() }?.let {
                    Text("Reviewer note: $it", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  }
                  if (session.hasPermission("COMPLIANCE_ATR_REVIEW") && atr.status == "SUBMITTED") {
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                      TextButton(onClick = { onReviewAtr(atr.id, "ACCEPTED", "Verified and accepted.") }) { Text("Accept ATR") }
                      TextButton(onClick = { onReviewAtr(atr.id, "REJECTED", "Insufficient evidence; resubmit.") }) { Text("Reject ATR") }
                    }
                  }
                }
              }
            }
          }
        }

        2 -> {
          item { TimelineSectionCard(title = "Compliance Audit Trail", entries = detail.events) }
        }

        3 -> {
          item {
            val shape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Text("Contempt & Enforcement Controls", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                OpsDetailMetaRow("Contempt Candidate", if (detail.obligation.contemptCandidate) "Yes" else "No")
                OpsDetailMetaRow("Review Status", formatStatusLabel(detail.obligation.contemptReviewStatus))
                OpsDetailMetaRow("Current Escalation", "Level ${detail.obligation.escalationLevel}")
                HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
                if (session.hasPermission("COMPLIANCE_ATR_SUBMIT")) {
                  Button(onClick = { showAtr = true }, enabled = !busy, modifier = Modifier.fillMaxWidth(), shape = RoundedCornerShape(12.dp)) {
                    Text("Submit Action Taken Report")
                  }
                }
                if (session.hasPermission("COMPLIANCE_ESCALATE")) {
                  OutlinedButton(onClick = { showEscalate = true }, enabled = !busy, modifier = Modifier.fillMaxWidth(), shape = RoundedCornerShape(12.dp)) {
                    Text("Escalate Non-Compliance")
                  }
                }
                if (session.hasPermission("COMPLIANCE_CONTEMPT_REVIEW")) {
                  OutlinedButton(onClick = { showContempt = true }, enabled = !busy, modifier = Modifier.fillMaxWidth(), shape = RoundedCornerShape(12.dp)) {
                    Text("Record Contempt Review")
                  }
                }
                if (session.hasPermission("COMPLIANCE_MANAGE")) {
                  OutlinedButton(onClick = { showClose = true }, enabled = !busy, modifier = Modifier.fillMaxWidth(), shape = RoundedCornerShape(12.dp)) {
                    Text("Close Obligation")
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

  if (showAtr) {
    var result by remember { mutableStateOf("COMPLIED") }
    var text by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showAtr = false },
      title = { Text("Submit Action Taken Report") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          DropdownPickerField("Compliance Result", result, listOf("COMPLIED", "PARTIALLY_COMPLIED", "NON_COMPLIED"), { formatStatusLabel(it) }, { result = it })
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
          DropdownPickerField("Contempt Status", status, listOf("UNDER_REVIEW", "CONFIRMED", "CLEARED"), { formatStatusLabel(it) }, { status = it })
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
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  val canExport = session.hasPermission("REPORT_EXPORT")
  var activeTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 3)) }
  LaunchedEffect(initialTab, tabNavTick) { activeTab = initialTab.coerceIn(0, 3) }
  var searchQuery by remember { mutableStateOf("") }
  var frequencyFilter by remember { mutableStateOf<String?>(null) }
  var sortBy by remember { mutableStateOf("value") }
  var showCreateSchedule by remember { mutableStateOf(false) }

  val topTabs = remember(schedules.size) {
    listOf(
      AppTopTabItem("mis", "MIS Analytics"),
      AppTopTabItem("summary", "Case Summary"),
      AppTopTabItem("breakdowns", "Breakdowns"),
      AppTopTabItem("schedules", "Schedules", schedules.size),
    )
  }

  val filteredJurMetrics = remember(mis.byJurisdiction, summary.byJurisdiction, searchQuery, sortBy) {
    val src = mis.byJurisdiction.ifEmpty { summary.byJurisdiction }
    val q = searchQuery.trim().lowercase()
    val list = src.filter { q.isEmpty() || it.name.lowercase().contains(q) }
    if (sortBy == "name") list.sortedBy { it.name } else list.sortedByDescending { it.value }
  }

  val filteredCatMetrics = remember(mis.byCategory, summary.byCategory, searchQuery, sortBy) {
    val src = mis.byCategory.ifEmpty { summary.byCategory }
    val q = searchQuery.trim().lowercase()
    val list = src.filter { q.isEmpty() || it.name.lowercase().contains(q) }
    if (sortBy == "name") list.sortedBy { it.name } else list.sortedByDescending { it.value }
  }

  val filteredSchedules = remember(schedules, searchQuery, frequencyFilter, sortBy) {
    val q = searchQuery.trim().lowercase()
    val list = schedules.filter { sc ->
      val matchFreq = frequencyFilter == null || sc.frequency.equals(frequencyFilter, true)
      val matchQ = q.isEmpty() || sc.name.lowercase().contains(q) || sc.reportType.lowercase().contains(q) || sc.recipientEmails.lowercase().contains(q)
      matchFreq && matchQ
    }
    if (sortBy == "name") list.sortedBy { it.name } else list
  }

  Column(modifier = Modifier.fillMaxSize().testTag("reports_mis_workspace")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "reports_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        val periodLabel = when (misPeriod) {
          "day" -> "Daily"
          "year" -> "Yearly"
          else -> "Monthly"
        }
        val activeFilterCount = (if (misPeriod != "month") 1 else 0) + (if (frequencyFilter != null) 1 else 0)
        CollapsibleSearchFilterSortBar(
          summaryText = if (activeTab == 3) "${filteredSchedules.size} schedules · $periodLabel MIS" else "$periodLabel MIS · ${mis.dateFrom.ifBlank { "Current period" }}",
          searchQuery = searchQuery,
          onSearchQueryChange = { searchQuery = it },
          searchPlaceholder = if (activeTab == 3) "Search schedule name or recipient…" else "Search district or category…",
          activeFilterCount = activeFilterCount,
          sortOptions = listOf("value" to "Highest Count", "name" to "Name A–Z"),
          selectedSort = sortBy,
          defaultSort = "value",
          onSelectSort = { sortBy = it },
          onResetAll = {
            searchQuery = ""
            frequencyFilter = null
            sortBy = "value"
            if (misPeriod != "month") onSelectPeriod("month")
          },
          testTagPrefix = "reports",
          filterContent = {
            Text("MIS Period", style = MaterialTheme.typography.labelMedium)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              listOf("day" to "Daily", "month" to "Monthly", "year" to "Yearly").forEach { (key, label) ->
                FilterChip(selected = misPeriod == key, onClick = { onSelectPeriod(key) }, label = { Text(label) })
              }
            }
            if (activeTab == 3) {
              Text("Schedule Frequency", style = MaterialTheme.typography.labelMedium)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                FilterChip(selected = frequencyFilter == null, onClick = { frequencyFilter = null }, label = { Text("All") })
                listOf("DAILY", "WEEKLY", "MONTHLY").forEach { f ->
                  FilterChip(selected = frequencyFilter == f, onClick = { frequencyFilter = if (frequencyFilter == f) null else f }, label = { Text(formatStatusLabel(f)) })
                }
              }
            }
          },
        )
      }

      when (activeTab) {
        0 -> {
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
          if (mis.legalCasesTotal != null || mis.hearingsUpcoming != null || mis.complianceOverdue != null) {
            item {
              Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                mis.legalCasesTotal?.let { MetricCard("Legal Cases", it.toString(), Icons.Default.Balance, StatusPurpleFg, Modifier.weight(1f)) }
                mis.hearingsUpcoming?.let { MetricCard("Hearings", it.toString(), Icons.Default.Gavel, StatusBlueFg, Modifier.weight(1f)) }
                mis.complianceOverdue?.let { MetricCard("Overdue Comp.", it.toString(), Icons.Default.Shield, StatusRedFg, Modifier.weight(1f)) }
              }
            }
          }
          if (canExport) {
            item {
              val shape = RoundedCornerShape(18.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                  Text("Export MIS Analytics", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                  Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    OutlinedButton(onClick = { onExport(true, "csv") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("MIS CSV") }
                    OutlinedButton(onClick = { onExport(true, "xlsx") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("MIS XLSX") }
                    OutlinedButton(onClick = { onExport(true, "pdf") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("MIS PDF") }
                  }
                }
              }
            }
          }
          if (mis.byStatus.isNotEmpty()) {
            item { BarBreakdownCard("MIS by Status", mis.byStatus, MaterialTheme.colorScheme.primary, ::formatStatusLabel) }
          }
        }

        1 -> {
          item {
            Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
              Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                MetricCard("Total Register", summary.total.toString(), Icons.Default.FolderOpen, StatusBlueFg, Modifier.weight(1f))
                MetricCard("Resolved", summary.resolved.toString(), Icons.Default.CheckCircle, StatusGreenFg, Modifier.weight(1f))
              }
              Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                MetricCard("SLA Breached", summary.breached.toString(), Icons.Default.ErrorOutline, StatusRedFg, Modifier.weight(1f))
                MetricCard("Resolution %", "${summary.resolutionRate.toInt()}%", Icons.Default.Assessment, StatusPurpleFg, Modifier.weight(1f))
              }
            }
          }
          if (canExport) {
            item {
              val shape = RoundedCornerShape(18.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                  Text("Export Case Register", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                  Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    OutlinedButton(onClick = { onExport(false, "csv") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Cases CSV") }
                    OutlinedButton(onClick = { onExport(false, "xlsx") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Cases XLSX") }
                    OutlinedButton(onClick = { onExport(false, "pdf") }, enabled = !busy, modifier = Modifier.weight(1f)) { Text("Cases PDF") }
                  }
                }
              }
            }
          }
        }

        2 -> {
          if (filteredJurMetrics.isNotEmpty()) {
            item { BarBreakdownCard("By Jurisdiction", filteredJurMetrics, StatusBlueFg) }
          }
          if (filteredCatMetrics.isNotEmpty()) {
            item { BarBreakdownCard("By Category", filteredCatMetrics, StatusPurpleFg) }
          }
          if (filteredJurMetrics.isEmpty() && filteredCatMetrics.isEmpty()) {
            item { EmptyStateCard("No breakdown metrics match", "Try clearing your search filter or changing the MIS period.") }
          }
        }

        3 -> {
          if (canExport) {
            item {
              Button(onClick = { showCreateSchedule = true }, shape = RoundedCornerShape(14.dp), modifier = Modifier.fillMaxWidth()) {
                Icon(Icons.Default.Add, contentDescription = null)
                Spacer(Modifier.width(6.dp))
                Text("Create Report Schedule")
              }
            }
          }
          if (filteredSchedules.isEmpty()) {
            item { EmptyStateCard("No scheduled reports", "Configure automated daily, weekly, or monthly report emails.") }
          } else {
            items(filteredSchedules, key = { it.id }) { sc ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Row(modifier = Modifier.fillMaxWidth().padding(14.dp), verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
                    Text(sc.name, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                    Text("${sc.reportType} · ${formatStatusLabel(sc.frequency)} · ${sc.format.uppercase()}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    if (sc.recipientEmails.isNotBlank()) {
                      Text(sc.recipientEmails, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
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
        }
      }
      item { Spacer(Modifier.height(24.dp)) }
    }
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
          DropdownPickerField("Frequency", freq, listOf("DAILY", "WEEKLY", "MONTHLY"), { formatStatusLabel(it) }, { freq = it })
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
