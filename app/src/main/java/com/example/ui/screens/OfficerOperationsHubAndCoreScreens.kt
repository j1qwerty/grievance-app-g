package com.example.ui.screens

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
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Assessment
import androidx.compose.material.icons.filled.Balance
import androidx.compose.material.icons.filled.Campaign
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.Edit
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
import com.example.data.model.formatStatusLabel
import com.example.ui.components.AppTopTabBar
import com.example.ui.components.AppTopTabItem
import com.example.ui.components.CollapsibleSearchFilterSortBar
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.StatusPill
import com.example.ui.components.appCardBorder
import com.example.ui.components.appCardShadow
import com.example.ui.theme.StatusAmberFg
import com.example.ui.theme.StatusBlueFg
import com.example.ui.theme.StatusGreenFg
import com.example.ui.theme.StatusPurpleFg
import com.example.ui.theme.StatusRedFg

private data class OpsModuleTile(
  val id: String,
  val title: String,
  val subtitle: String,
  val group: String,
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
  var searchQuery by remember { mutableStateOf("") }
  var selectedGroup by remember { mutableStateOf("ALL") }
  var sortBy by remember { mutableStateOf("default") }

  val allTiles = remember(session.permissions, session.modules) {
    buildList {
      if (session.hasPermission("CASE_CREATE_HELPDESK")) {
        add(
          OpsModuleTile(
            id = "helpdesk",
            title = "Helpdesk Intake",
            subtitle = "Register walk-in & phone grievances on behalf of citizens",
            group = "CORE",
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
            group = "CORE",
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
            group = "CORE",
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
            group = "RECORDS",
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
            group = "RECORDS",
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
            group = "SPECIALIZED",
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
            group = "SPECIALIZED",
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
            group = "RECORDS",
            icon = Icons.Default.Assessment,
            tint = StatusGreenFg,
          )
        )
      }
    }
  }

  val visibleTiles = remember(allTiles, searchQuery, selectedGroup, sortBy) {
    val q = searchQuery.trim().lowercase()
    val filtered = allTiles.filter { tile ->
      val matchGroup = selectedGroup == "ALL" || tile.group == selectedGroup
      val matchQuery = q.isEmpty() || tile.title.lowercase().contains(q) || tile.subtitle.lowercase().contains(q)
      matchGroup && matchQuery
    }
    when (sortBy) {
      "az" -> filtered.sortedBy { it.title }
      else -> filtered
    }
  }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("officer_operations_hub"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(12.dp),
  ) {
    item {
      Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
        Text("OFFICER OPERATIONS", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
        Text("Operational Modules", style = MaterialTheme.typography.headlineSmall)
        Text(
          text = "Modules shown below match your role permissions and enabled Commission services.",
          style = MaterialTheme.typography.bodySmall,
          color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
      }
    }

    if (allTiles.isNotEmpty()) {
      item {
        CollapsibleSearchFilterSortBar(
          summaryText = "${visibleTiles.size} of ${allTiles.size} modules",
          searchQuery = searchQuery,
          onSearchQueryChange = { searchQuery = it },
          searchPlaceholder = "Search operational modules…",
          activeFilterCount = if (selectedGroup != "ALL") 1 else 0,
          sortOptions = listOf("default" to "Recommended", "az" to "A–Z"),
          selectedSort = sortBy,
          defaultSort = "default",
          onSelectSort = { sortBy = it },
          onResetAll = {
            searchQuery = ""
            selectedGroup = "ALL"
            sortBy = "default"
          },
          testTagPrefix = "ops_hub",
          filterContent = {
            Row(
              modifier = Modifier.horizontalScroll(rememberScrollState()),
              horizontalArrangement = Arrangement.spacedBy(8.dp),
            ) {
              listOf("ALL" to "All", "CORE" to "Core Desk", "RECORDS" to "Records & MIS", "SPECIALIZED" to "Legal & Compliance").forEach { (key, label) ->
                FilterChip(
                  selected = selectedGroup == key,
                  onClick = { selectedGroup = key },
                  label = { Text(label) },
                )
              }
            }
          },
        )
      }
    }

    if (visibleTiles.isEmpty()) {
      item {
        EmptyStateCard(
          title = if (allTiles.isEmpty()) "No additional modules assigned" else "No matching modules",
          message = if (allTiles.isEmpty()) {
            "Your current officer role uses the Dashboard and Work Queue tabs for case processing."
          } else {
            "Try clearing your search or module group filter."
          },
        )
      }
    } else {
      items(visibleTiles, key = { it.id }) { tile ->
        val shape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier
            .fillMaxWidth()
            .appCardShadow(elevation = 6.dp, shape = shape)
            .clickable { if (tile.isHelpdesk) onOpenHelpdesk() else onOpenModule(tile.id) }
            .testTag("ops_tile_${tile.id}"),
          shape = shape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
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
                .background(tile.tint.copy(alpha = 0.14f)),
              contentAlignment = Alignment.Center,
            ) {
              Icon(tile.icon, contentDescription = null, tint = tile.tint, modifier = Modifier.size(24.dp))
            }
            Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
              Text(tile.title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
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
        Text("HELPDESK DESK", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
        Text("Register Assisted Grievance", style = MaterialTheme.typography.headlineSmall)
      }
    }
    item {
      val shape = RoundedCornerShape(18.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
        shape = shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("1. Citizen Information", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
          OutlinedTextField(value = name, onValueChange = { name = it }, label = { Text("Citizen Full Name *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = mobile, onValueChange = { mobile = it.filter { ch -> ch.isDigit() }.take(10) }, label = { Text("10-digit Mobile *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Email (optional)") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = address, onValueChange = { address = it }, label = { Text("Address") }, modifier = Modifier.fillMaxWidth())
        }
      }
    }
    item {
      val shape = RoundedCornerShape(18.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
        shape = shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("2. Grievance Details", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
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
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var tab by remember { mutableIntStateOf(initialTab.coerceIn(0, 1)) }
  LaunchedEffect(initialTab, tabNavTick) { tab = initialTab.coerceIn(0, 1) }
  var showCreateDialog by remember { mutableStateOf(false) }

  // Cause list filters
  var hearingSearch by remember { mutableStateOf("") }
  var hearingStatus by remember { mutableStateOf<String?>(null) }
  var hearingMode by remember { mutableStateOf<String?>(null) }
  var hearingSort by remember { mutableStateOf("soonest") }

  // Legal cases filters
  var caseSearch by remember { mutableStateOf("") }
  var caseStatus by remember { mutableStateOf<String?>(null) }
  var caseType by remember { mutableStateOf<String?>(null) }
  var caseJurisdiction by remember { mutableStateOf<String?>(null) }
  var caseSort by remember { mutableStateOf("number") }

  val canCreate = session.hasPermission("CASEMGMT_CREATE")

  val filteredHearings = remember(causeList, hearingSearch, hearingStatus, hearingMode, hearingSort) {
    val q = hearingSearch.trim().lowercase()
    val list = causeList.filter { h ->
      val matchQ = q.isEmpty() ||
        h.caseNumber.lowercase().contains(q) ||
        h.title.lowercase().contains(q) ||
        h.caseTitle.lowercase().contains(q) ||
        (h.venue?.lowercase()?.contains(q) == true) ||
        (h.jurisdictionName?.lowercase()?.contains(q) == true)
      val matchStatus = hearingStatus == null || h.status.equals(hearingStatus, true)
      val matchMode = hearingMode == null || h.mode.equals(hearingMode, true)
      matchQ && matchStatus && matchMode
    }
    when (hearingSort) {
      "latest" -> list.sortedByDescending { it.scheduledAt }
      "case_no" -> list.sortedBy { it.caseNumber }
      else -> list.sortedBy { it.scheduledAt }
    }
  }

  val filteredCases = remember(legalCases, caseSearch, caseStatus, caseType, caseJurisdiction, caseSort) {
    val q = caseSearch.trim().lowercase()
    val list = legalCases.filter { c ->
      val matchQ = q.isEmpty() ||
        c.caseNumber.lowercase().contains(q) ||
        c.title.lowercase().contains(q) ||
        (c.courtName?.lowercase()?.contains(q) == true) ||
        (c.petitioner?.lowercase()?.contains(q) == true) ||
        (c.respondent?.lowercase()?.contains(q) == true) ||
        c.jurisdictionName.lowercase().contains(q)
      val matchStatus = caseStatus == null || c.status.equals(caseStatus, true)
      val matchType = caseType == null || c.caseType.equals(caseType, true)
      val matchJur = caseJurisdiction == null || c.jurisdictionName.equals(caseJurisdiction, true)
      matchQ && matchStatus && matchType && matchJur
    }
    when (caseSort) {
      "next_hearing" -> list.sortedBy { it.nextHearingAt ?: "9999" }
      "title" -> list.sortedBy { it.title }
      else -> list.sortedByDescending { it.caseNumber }
    }
  }

  val topTabs = remember(causeList.size, legalCases.size) {
    listOf(
      AppTopTabItem("cause_list", "Cause List", causeList.size),
      AppTopTabItem("legal_cases", "Legal Cases", legalCases.size),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("hearings_workspace_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = tab,
      onSelect = { tab = it },
      testTagPrefix = "hearings_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      if (canCreate) {
        item {
          Button(
            onClick = { showCreateDialog = true },
            shape = RoundedCornerShape(14.dp),
            modifier = Modifier.fillMaxWidth().testTag("create_legal_case_btn"),
          ) {
            Icon(Icons.Default.Add, contentDescription = null)
            Spacer(Modifier.width(6.dp))
            Text("Register Legal Case")
          }
        }
      }

      if (tab == 0) {
        item {
          val activeCount = listOfNotNull(hearingStatus, hearingMode).size
          CollapsibleSearchFilterSortBar(
            summaryText = "${filteredHearings.size} of ${causeList.size} hearings",
            searchQuery = hearingSearch,
            onSearchQueryChange = { hearingSearch = it },
            searchPlaceholder = "Search case no, hearing title, venue…",
            activeFilterCount = activeCount,
            sortOptions = listOf(
              "soonest" to "Soonest Date",
              "latest" to "Latest Date",
              "case_no" to "Case Number",
            ),
            selectedSort = hearingSort,
            defaultSort = "soonest",
            onSelectSort = { hearingSort = it },
            onResetAll = {
              hearingSearch = ""
              hearingStatus = null
              hearingMode = null
              hearingSort = "soonest"
            },
            testTagPrefix = "cause_list",
            filterContent = {
              Text("Hearing Status", style = MaterialTheme.typography.labelMedium)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                FilterChip(selected = hearingStatus == null, onClick = { hearingStatus = null }, label = { Text("All") })
                listOf("SCHEDULED", "ADJOURNED", "COMPLETED", "CANCELLED").forEach { st ->
                  FilterChip(
                    selected = hearingStatus == st,
                    onClick = { hearingStatus = if (hearingStatus == st) null else st },
                    label = { Text(formatStatusLabel(st)) },
                  )
                }
              }
              Text("Hearing Mode", style = MaterialTheme.typography.labelMedium)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                FilterChip(selected = hearingMode == null, onClick = { hearingMode = null }, label = { Text("All") })
                listOf("PHYSICAL", "ONLINE", "HYBRID").forEach { m ->
                  FilterChip(
                    selected = hearingMode == m,
                    onClick = { hearingMode = if (hearingMode == m) null else m },
                    label = { Text(formatStatusLabel(m)) },
                  )
                }
              }
            },
          )
        }
      } else {
        item {
          val activeCount = listOfNotNull(caseStatus, caseType, caseJurisdiction).size
          val jurisdictions = remember(legalCases) { legalCases.map { it.jurisdictionName }.filter { it.isNotBlank() }.distinct().sorted() }
          CollapsibleSearchFilterSortBar(
            summaryText = "${filteredCases.size} of ${legalCases.size} legal cases",
            searchQuery = caseSearch,
            onSearchQueryChange = { caseSearch = it },
            searchPlaceholder = "Search case no, title, court, parties…",
            activeFilterCount = activeCount,
            sortOptions = listOf(
              "number" to "Case Number",
              "next_hearing" to "Next Hearing",
              "title" to "Title A–Z",
            ),
            selectedSort = caseSort,
            defaultSort = "number",
            onSelectSort = { caseSort = it },
            onResetAll = {
              caseSearch = ""
              caseStatus = null
              caseType = null
              caseJurisdiction = null
              caseSort = "number"
            },
            testTagPrefix = "legal_cases",
            filterContent = {
              Text("Status", style = MaterialTheme.typography.labelMedium)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                FilterChip(selected = caseStatus == null, onClick = { caseStatus = null }, label = { Text("All") })
                listOf("OPEN", "HEARING_SCHEDULED", "ADJOURNED", "DISPOSED", "CLOSED").forEach { st ->
                  FilterChip(
                    selected = caseStatus == st,
                    onClick = { caseStatus = if (caseStatus == st) null else st },
                    label = { Text(formatStatusLabel(st)) },
                  )
                }
              }
              Text("Case Type", style = MaterialTheme.typography.labelMedium)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                FilterChip(selected = caseType == null, onClick = { caseType = null }, label = { Text("All") })
                listOf("COMMISSION_HEARING", "WRIT_PETITION", "APPEAL", "ENQUIRY", "SUO_MOTO").forEach { tp ->
                  FilterChip(
                    selected = caseType == tp,
                    onClick = { caseType = if (caseType == tp) null else tp },
                    label = { Text(formatStatusLabel(tp)) },
                  )
                }
              }
              if (jurisdictions.isNotEmpty()) {
                DropdownPickerField(
                  label = "Jurisdiction",
                  selectedLabel = caseJurisdiction ?: "All Jurisdictions",
                  items = listOf("All Jurisdictions") + jurisdictions,
                  itemLabel = { it },
                  onSelect = { caseJurisdiction = if (it == "All Jurisdictions") null else it },
                )
              }
            },
          )
        }
      }

      if (busy && causeList.isEmpty() && legalCases.isEmpty()) {
        item { LoadingStateCard("Loading cause list & cases…") }
      } else if (tab == 0) {
        if (filteredHearings.isEmpty()) {
          item { EmptyStateCard("No hearings match", "Upcoming and recent hearings on your cause list will appear here.") }
        } else {
          items(filteredHearings, key = { it.id }) { h ->
            val shape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier
                .fillMaxWidth()
                .appCardShadow(elevation = 6.dp, shape = shape)
                .clickable { onOpenLegalCase(h.legalCaseId) },
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                  Text(h.caseNumber.ifBlank { "Hearing" }, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                  StatusPill(h.status)
                }
                Text(h.title.ifBlank { h.caseTitle }, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                Text(
                  listOfNotNull(formatShortDate(h.scheduledAt), formatStatusLabel(h.mode), h.venue ?: h.meetingProvider.takeIf { it != "NONE" }, h.jurisdictionName).joinToString(" · "),
                  style = MaterialTheme.typography.bodySmall,
                  color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  OutlinedButton(onClick = { onOpenLegalCase(h.legalCaseId) }, shape = RoundedCornerShape(10.dp)) { Text("Open Case") }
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
        if (filteredCases.isEmpty()) {
          item { EmptyStateCard("No legal cases match", "Registered court or commission cases matching your filters will appear here.") }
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
                Text(
                  listOfNotNull(formatStatusLabel(c.caseType), c.courtName, c.jurisdictionName.ifBlank { null }).joinToString(" · "),
                  style = MaterialTheme.typography.bodySmall,
                  color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
                if (!c.petitioner.isNullOrBlank() || !c.respondent.isNullOrBlank() || c.nextHearingAt != null) {
                  Text(
                    listOfNotNull(
                      if (!c.petitioner.isNullOrBlank() || !c.respondent.isNullOrBlank()) "${c.petitioner ?: "—"} vs ${c.respondent ?: "—"}" else null,
                      c.nextHearingAt?.let { "Next: ${formatShortDate(it)}" },
                    ).joinToString(" · "),
                    style = MaterialTheme.typography.labelSmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                  )
                }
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
        DropdownPickerField("Case Type", type, listOf("COMMISSION_HEARING", "WRIT_PETITION", "APPEAL", "ENQUIRY", "SUO_MOTO"), { formatStatusLabel(it) }, { type = it })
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

  var activeTab by remember { mutableIntStateOf(0) }
  var showEditCase by remember { mutableStateOf(false) }
  var showSchedule by remember { mutableStateOf(false) }
  var showOrder by remember { mutableStateOf(false) }
  var updateTarget by remember { mutableStateOf<CauseListHearing?>(null) }
  var proceedingTarget by remember { mutableStateOf<CauseListHearing?>(null) }

  val topTabs = remember(detail.hearings.size, detail.proceedings.size, detail.orders.size) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("hearings", "Hearings", detail.hearings.size),
      AppTopTabItem("proceedings", "Proceedings", detail.proceedings.size),
      AppTopTabItem("orders", "Orders", detail.orders.size),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("legal_case_detail_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "legal_case_tab",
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
              if (session.hasPermission("HEARING_CREATE")) {
                Button(onClick = { showSchedule = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) {
                  Text("Schedule Hearing")
                }
              }
              if (session.hasPermission("ORDER_MANAGE")) {
                OutlinedButton(onClick = { showOrder = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) {
                  Text("Record Order")
                }
              }
              if (session.hasAnyPermission("CASEMGMT_CREATE", "CASEMGMT_UPDATE")) {
                OutlinedButton(onClick = { showEditCase = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) {
                  Icon(Icons.Default.Edit, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(4.dp))
                  Text("Edit")
                }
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
                Text("Case Details", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                if (detail.description.isNotBlank()) {
                  Text(detail.description, style = MaterialTheme.typography.bodyMedium)
                  HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
                }
                OpsDetailMetaRow("Case Type", formatStatusLabel(detail.caseType))
                OpsDetailMetaRow("Court / Bench", detail.courtName ?: "—")
                OpsDetailMetaRow("Jurisdiction", detail.jurisdictionName.ifBlank { "—" })
                OpsDetailMetaRow("Filing Date", formatShortDate(detail.filingDate))
                OpsDetailMetaRow("Petitioner", detail.petitioner ?: "—")
                OpsDetailMetaRow("Respondent", detail.respondent ?: "—")
                OpsDetailMetaRow("Contact Mobile", detail.contactMobile ?: "—")
              }
            }
          }
        }

        1 -> {
          if (detail.hearings.isEmpty()) {
            item { EmptyStateCard("No hearings scheduled", "Use Schedule Hearing to add a sitting date.") }
          } else {
            items(detail.hearings, key = { it.id }) { h ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(h.title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold, modifier = Modifier.weight(1f))
                    StatusPill(h.status)
                  }
                  Text("${formatShortDate(h.scheduledAt)} · ${formatStatusLabel(h.mode)} · ${h.venue ?: h.meetingLink ?: "—"}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  h.agenda?.takeIf { it.isNotBlank() }?.let {
                    Text("Agenda: $it", style = MaterialTheme.typography.bodySmall)
                  }
                  Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                    if (session.hasAnyPermission("HEARING_UPDATE", "HEARING_COMPLETE")) {
                      TextButton(onClick = { updateTarget = h }) { Text("Update Status") }
                    }
                    if (session.hasPermission("PROCEEDING_ADD")) {
                      TextButton(onClick = { proceedingTarget = h }) { Text("Add Proceeding") }
                    }
                    if (session.hasPermission("HEARING_INVITE")) {
                      TextButton(onClick = { onShareWhatsApp(h.id, detail.contactMobile) }) {
                        Icon(Icons.Default.Share, contentDescription = null, modifier = Modifier.size(16.dp))
                        Spacer(Modifier.width(4.dp))
                        Text("Share")
                      }
                    }
                  }
                }
              }
            }
          }
        }

        2 -> {
          if (detail.proceedings.isEmpty()) {
            item { EmptyStateCard("No proceedings recorded", "Record sitting notes from any scheduled hearing.") }
          } else {
            items(detail.proceedings, key = { it.id }) { p ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Text(p.note, style = MaterialTheme.typography.bodyMedium)
                  Text("${p.createdByName ?: "Officer"} · ${formatShortDate(p.createdAt)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
          }
        }

        3 -> {
          if (detail.orders.isEmpty()) {
            item { EmptyStateCard("No orders recorded", "Interim orders, directions, and final orders appear here.") }
          } else {
            items(detail.orders, key = { it.id }) { o ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Text("${formatStatusLabel(o.orderType)} · ${o.orderNumber ?: "Unnumbered"}", style = MaterialTheme.typography.labelMedium, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                  Text(o.title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                  Text(o.summary, style = MaterialTheme.typography.bodySmall)
                  Text("Dated ${formatShortDate(o.orderDate)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
          }
        }
      }

      item { Spacer(Modifier.height(24.dp)) }
    }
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
          DropdownPickerField("Status", status, listOf("OPEN", "HEARING_SCHEDULED", "ADJOURNED", "DISPOSED", "CLOSED"), { formatStatusLabel(it) }, { status = it })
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
          DropdownPickerField("Mode", mode, listOf("PHYSICAL", "ONLINE", "HYBRID"), { formatStatusLabel(it) }, { mode = it })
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
          DropdownPickerField("Status", status, listOf("SCHEDULED", "ADJOURNED", "COMPLETED", "CANCELLED"), { formatStatusLabel(it) }, { status = it })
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
          DropdownPickerField("Order Type", orderType, listOf("INTERIM_ORDER", "FINAL_ORDER", "DIRECTION", "DISMISSAL"), { formatStatusLabel(it) }, { orderType = it })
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
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var activeTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 5)) }
  LaunchedEffect(initialTab, tabNavTick) { activeTab = initialTab.coerceIn(0, 5) }
  var searchQuery by remember { mutableStateOf("") }
  var typeFilter by remember { mutableStateOf<String?>(null) }
  var sortBy by remember { mutableStateOf("newest") }
  var showCreate by remember { mutableStateOf(false) }
  var prefillTemplate by remember { mutableStateOf<NoticeTemplateItem?>(null) }

  val draftCount = remember(notices) { notices.count { it.status.equals("DRAFT", true) } }
  val generatedCount = remember(notices) { notices.count { it.status.equals("GENERATED", true) } }
  val issuedCount = remember(notices) { notices.count { it.status.equals("ISSUED", true) } }
  val cancelledCount = remember(notices) { notices.count { it.status.equals("CANCELLED", true) } }

  val topTabs = remember(notices.size, draftCount, generatedCount, issuedCount, cancelledCount, templates.size) {
    listOf(
      AppTopTabItem("all", "All", notices.size),
      AppTopTabItem("draft", "Draft", draftCount),
      AppTopTabItem("generated", "Generated", generatedCount),
      AppTopTabItem("issued", "Issued", issuedCount),
      AppTopTabItem("cancelled", "Cancelled", cancelledCount),
      AppTopTabItem("templates", "Templates", templates.size),
    )
  }

  val filteredNotices = remember(notices, activeTab, searchQuery, typeFilter, sortBy) {
    val q = searchQuery.trim().lowercase()
    val statusForTab = when (activeTab) {
      1 -> "DRAFT"
      2 -> "GENERATED"
      3 -> "ISSUED"
      4 -> "CANCELLED"
      else -> null
    }
    val list = notices.filter { n ->
      val matchTab = statusForTab == null || n.status.equals(statusForTab, true)
      val matchType = typeFilter == null || n.noticeType.equals(typeFilter, true)
      val matchQ = q.isEmpty() ||
        n.noticeNumber.lowercase().contains(q) ||
        n.subject.lowercase().contains(q) ||
        n.jurisdictionName.lowercase().contains(q) ||
        (n.caseNumber?.lowercase()?.contains(q) == true) ||
        (n.grievanceReference?.lowercase()?.contains(q) == true)
      matchTab && matchType && matchQ
    }
    when (sortBy) {
      "oldest" -> list.sortedBy { it.createdAt ?: "" }
      "number" -> list.sortedBy { it.noticeNumber }
      else -> list.sortedByDescending { it.createdAt ?: "" }
    }
  }

  val filteredTemplates = remember(templates, searchQuery, typeFilter) {
    val q = searchQuery.trim().lowercase()
    templates.filter { tpl ->
      val matchType = typeFilter == null || tpl.noticeType.equals(typeFilter, true)
      val matchQ = q.isEmpty() ||
        tpl.name.lowercase().contains(q) ||
        tpl.code.lowercase().contains(q) ||
        tpl.subjectTemplate.lowercase().contains(q)
      matchType && matchQ
    }
  }

  Column(modifier = Modifier.fillMaxSize().testTag("notices_workspace_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "notices_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      if (session.hasPermission("NOTICE_CREATE")) {
        item {
          Button(
            onClick = {
              prefillTemplate = null
              showCreate = true
            },
            shape = RoundedCornerShape(14.dp),
            modifier = Modifier.fillMaxWidth().testTag("create_notice_btn"),
          ) {
            Icon(Icons.Default.PostAdd, contentDescription = null)
            Spacer(Modifier.width(6.dp))
            Text("Draft Official Notice")
          }
        }
      }

      item {
        CollapsibleSearchFilterSortBar(
          summaryText = if (activeTab == 5) "${filteredTemplates.size} of ${templates.size} templates" else "${filteredNotices.size} of ${notices.size} notices",
          searchQuery = searchQuery,
          onSearchQueryChange = { searchQuery = it },
          searchPlaceholder = if (activeTab == 5) "Search template name or code…" else "Search notice no, subject, case ref…",
          activeFilterCount = if (typeFilter != null) 1 else 0,
          sortOptions = if (activeTab == 5) emptyList() else listOf(
            "newest" to "Newest First",
            "oldest" to "Oldest First",
            "number" to "Notice Number",
          ),
          selectedSort = sortBy,
          defaultSort = "newest",
          onSelectSort = { sortBy = it },
          onResetAll = {
            searchQuery = ""
            typeFilter = null
            sortBy = "newest"
          },
          testTagPrefix = "notices",
          filterContent = {
            Text("Notice Type", style = MaterialTheme.typography.labelMedium)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
              FilterChip(selected = typeFilter == null, onClick = { typeFilter = null }, label = { Text("All Types") })
              listOf("SHOW_CAUSE", "HEARING_NOTICE", "SUMMONS", "DIRECTION", "REMINDER").forEach { tp ->
                FilterChip(
                  selected = typeFilter == tp,
                  onClick = { typeFilter = if (typeFilter == tp) null else tp },
                  label = { Text(formatStatusLabel(tp)) },
                )
              }
            }
          },
        )
      }

      if (activeTab == 5) {
        if (filteredTemplates.isEmpty()) {
          item { EmptyStateCard("No notice templates", "Standard Commission notice templates appear here.") }
        } else {
          items(filteredTemplates, key = { it.id }) { tpl ->
            val shape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                  Text(tpl.code, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                  StatusPill(tpl.noticeType)
                }
                Text(tpl.name, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                Text(tpl.subjectTemplate, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                if (session.hasPermission("NOTICE_CREATE")) {
                  OutlinedButton(
                    onClick = {
                      prefillTemplate = tpl
                      showCreate = true
                    },
                    shape = RoundedCornerShape(10.dp),
                  ) {
                    Icon(Icons.Default.Description, contentDescription = null, modifier = Modifier.size(16.dp))
                    Spacer(Modifier.width(6.dp))
                    Text("Use Template")
                  }
                }
              }
            }
          }
        }
      } else if (busy && notices.isEmpty()) {
        item { LoadingStateCard("Loading notices…") }
      } else if (filteredNotices.isEmpty()) {
        item { EmptyStateCard("No notices found", "Drafted and issued official notices matching your filters appear here.") }
      } else {
        items(filteredNotices, key = { it.id }) { n ->
          val shape = RoundedCornerShape(18.dp)
          Card(
            modifier = Modifier
              .fillMaxWidth()
              .appCardShadow(elevation = 6.dp, shape = shape)
              .clickable { onOpenNotice(n.id) },
            shape = shape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
              Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                Text(n.noticeNumber, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                StatusPill(n.status)
              }
              Text(n.subject, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
              Text(
                listOfNotNull(
                  formatStatusLabel(n.noticeType),
                  "${n.recipientCount} recipients",
                  n.jurisdictionName.ifBlank { null },
                  n.caseNumber ?: n.grievanceReference,
                ).joinToString(" · "),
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
    var selectedTpl by remember(prefillTemplate) { mutableStateOf(prefillTemplate) }
    var type by remember(prefillTemplate) { mutableStateOf(prefillTemplate?.noticeType ?: "SHOW_CAUSE") }
    var jur by remember { mutableStateOf(lookups.jurisdictions.firstOrNull()) }
    var subject by remember(prefillTemplate) { mutableStateOf(prefillTemplate?.subjectTemplate.orEmpty()) }
    var body by remember(prefillTemplate) { mutableStateOf(prefillTemplate?.bodyTemplate.orEmpty()) }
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
          DropdownPickerField("Notice Type", type, listOf("SHOW_CAUSE", "HEARING_NOTICE", "SUMMONS", "DIRECTION", "REMINDER"), { formatStatusLabel(it) }, { type = it })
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

  var activeTab by remember { mutableIntStateOf(0) }
  var showEdit by remember { mutableStateOf(false) }
  var showCancel by remember { mutableStateOf(false) }

  val topTabs = remember(detail.recipients.size) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("content", "Notice Content"),
      AppTopTabItem("recipients", "Recipients", detail.recipients.size),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("notice_detail_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "notice_detail_tab",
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
              Text(detail.noticeNumber, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
              StatusPill(detail.status)
            }
            Text(detail.subject, style = MaterialTheme.typography.titleLarge)
            Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              if (session.hasPermission("NOTICE_CREATE") && detail.status == "DRAFT") {
                OutlinedButton(onClick = { showEdit = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Edit") }
              }
              if (session.hasPermission("NOTICE_GENERATE") && detail.status == "DRAFT") {
                Button(onClick = onGenerate, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Generate") }
              }
              if (session.hasPermission("NOTICE_ISSUE") && (detail.status == "DRAFT" || detail.status == "GENERATED")) {
                Button(onClick = onIssue, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Issue") }
              }
              if (detail.status == "ISSUED") {
                OutlinedButton(onClick = onRemind, enabled = !busy, shape = RoundedCornerShape(10.dp)) {
                  Icon(Icons.Default.NotificationsActive, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(4.dp))
                  Text("Remind")
                }
              }
              if (session.hasPermission("NOTICE_CANCEL") && detail.status != "CANCELLED") {
                OutlinedButton(onClick = { showCancel = true }, enabled = !busy, shape = RoundedCornerShape(10.dp)) { Text("Cancel") }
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
                Text("Notice Metadata", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                OpsDetailMetaRow("Notice Number", detail.noticeNumber)
                OpsDetailMetaRow("Notice Type", formatStatusLabel(detail.noticeType))
                OpsDetailMetaRow("Status", formatStatusLabel(detail.status))
                OpsDetailMetaRow("Jurisdiction", detail.jurisdictionName.ifBlank { "—" })
                OpsDetailMetaRow("Recipients", "${detail.recipients.size}")
                OpsDetailMetaRow("Deliveries Logged", "${detail.deliveryCount}")
              }
            }
          }
        }

        1 -> {
          item {
            val shape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Text("Subject", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                Text(detail.subject, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
                Text("Official Text", style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                Text(detail.body, style = MaterialTheme.typography.bodyMedium)
              }
            }
          }
        }

        2 -> {
          if (detail.recipients.isEmpty()) {
            item { EmptyStateCard("No recipients listed", "Recipients attached to this official notice will appear here.") }
          } else {
            items(detail.recipients, key = { it.id }) { rec ->
              val shape = RoundedCornerShape(16.dp)
              Card(
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = shape),
                shape = shape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Row(
                  modifier = Modifier.fillMaxWidth().padding(14.dp),
                  verticalAlignment = Alignment.CenterVertically,
                  horizontalArrangement = Arrangement.SpaceBetween,
                ) {
                  Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
                    Text(rec.name, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
                    Text(
                      listOfNotNull(formatStatusLabel(rec.recipientType), rec.mobile, rec.email).joinToString(" · "),
                      style = MaterialTheme.typography.bodySmall,
                      color = MaterialTheme.colorScheme.onSurfaceVariant,
                    )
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
          }
        }
      }

      item { Spacer(Modifier.height(24.dp)) }
    }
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

@Composable
internal fun OpsDetailMetaRow(label: String, value: String) {
  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
    Text(label, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    Spacer(Modifier.width(12.dp))
    Text(value, style = MaterialTheme.typography.bodySmall, fontWeight = FontWeight.Medium)
  }
}
