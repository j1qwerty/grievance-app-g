package com.example.ui.screens

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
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
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Assignment
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.AddCircleOutline
import androidx.compose.material.icons.filled.AssignmentInd
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.ErrorOutline
import androidx.compose.material.icons.filled.FolderOpen
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.HourglassTop
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Schedule
import androidx.compose.material.icons.filled.Shield
import androidx.compose.material.icons.filled.TrendingUp
import androidx.compose.material.icons.filled.WarningAmber
import androidx.compose.material.icons.filled.Workspaces
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.FilterChip
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.pulltorefresh.PullToRefreshBox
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
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.example.R
import com.example.data.model.AppLookups
import com.example.data.model.CaseSummary
import com.example.data.model.InternalDashboardModel
import com.example.data.model.SessionState
import com.example.data.model.formatStatusLabel
import com.example.ui.components.AppTopTabBar
import com.example.ui.components.AppTopTabItem
import com.example.ui.components.BarBreakdownCard
import com.example.ui.components.CaseSummaryCard
import com.example.ui.components.CollapsibleSearchFilterSortBar
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.SectionHeader
import com.example.ui.components.SlaDonutSummaryCard
import com.example.ui.components.SpotlightKpiCard
import com.example.ui.components.adaptiveToneColors
import com.example.ui.components.appCardShadow
import com.example.ui.theme.OfficerNavyEnd
import com.example.ui.theme.OfficerNavyStart
import com.example.ui.theme.StatusAmberFg
import com.example.ui.theme.StatusBlueFg
import com.example.ui.theme.StatusGreenFg
import com.example.ui.theme.StatusPurpleFg
import com.example.ui.theme.StatusRedFg

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun OfficerDashboardScreen(
  session: SessionState,
  dashboard: InternalDashboardModel,
  busy: Boolean,
  onOpenQueue: (String) -> Unit,
  onOpenOperations: () -> Unit,
  onOpenHelpdesk: () -> Unit,
  onOpenCase: (String) -> Unit,
  onRefresh: () -> Unit,
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  val canHelpdesk = session.hasPermission("CASE_CREATE_HELPDESK")
  var selectedTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 3)) }
  LaunchedEffect(initialTab, tabNavTick) { selectedTab = initialTab.coerceIn(0, 3) }
  var recentSearch by remember { mutableStateOf("") }
  var recentStatus by remember { mutableStateOf("") }
  var recentSort by remember { mutableStateOf("newest") }

  val tabs = remember(dashboard.recent.size) {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("analytics", "Analytics"),
      AppTopTabItem("workload", "Workload"),
      AppTopTabItem("recent", "Recent Cases", dashboard.recent.size),
    )
  }

  val filteredRecent = remember(dashboard.recent, recentSearch, recentStatus, recentSort) {
    val list = dashboard.recent.filter { c ->
      val matchQ = recentSearch.isBlank() ||
        c.referenceNo.contains(recentSearch, true) ||
        c.title.contains(recentSearch, true) ||
        (c.requesterName?.contains(recentSearch, true) == true)
      val matchSt = recentStatus.isBlank() || c.status.equals(recentStatus, true)
      matchQ && matchSt
    }
    when (recentSort) {
      "oldest" -> list.sortedBy { it.createdAt.orEmpty() }
      "sla" -> list.sortedBy { it.slaDueAt ?: "9999" }
      "ref" -> list.sortedBy { it.referenceNo }
      else -> list.sortedByDescending { it.createdAt.orEmpty() }
    }
  }

  Column(modifier = Modifier.fillMaxSize()) {
    AppTopTabBar(
      tabs = tabs,
      selectedIndex = selectedTab,
      onSelect = { selectedTab = it },
      testTagPrefix = "officer_dash_tab",
    )

    PullToRefreshBox(
      isRefreshing = busy,
      onRefresh = onRefresh,
      modifier = Modifier.weight(1f).fillMaxWidth(),
    ) {
      LazyColumn(
        modifier = Modifier.fillMaxSize().testTag("officer_dashboard_screen"),
        contentPadding = PaddingValues(vertical = 14.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp),
      ) {
        when (selectedTab) {
          0 -> {
            // OVERVIEW TAB
            item {
              val heroShape = RoundedCornerShape(26.dp)
              Box(
                modifier = Modifier
                  .padding(horizontal = 16.dp)
                  .fillMaxWidth()
                  .appCardShadow(elevation = 12.dp, shape = heroShape)
                  .clip(heroShape)
                  .background(OfficerNavyStart),
              ) {
                Image(
                  painter = painterResource(id = R.drawable.img_officer_banner_1796806274546),
                  contentDescription = null,
                  contentScale = ContentScale.Crop,
                  modifier = Modifier.matchParentSize(),
                )
                Box(
                  modifier = Modifier
                    .matchParentSize()
                    .background(
                      Brush.linearGradient(
                        colors = listOf(
                          OfficerNavyStart.copy(alpha = 0.88f),
                          OfficerNavyStart.copy(alpha = 0.68f),
                          OfficerNavyEnd.copy(alpha = 0.56f),
                        )
                      )
                    ),
                )
                Column(modifier = Modifier.padding(20.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                  Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.SpaceBetween,
                    verticalAlignment = Alignment.Top,
                  ) {
                    Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                      Text("OFFICER COMMAND CENTER", style = MaterialTheme.typography.labelSmall, color = Color(0xFFA7EAEE))
                      Text(session.user.fullName, style = MaterialTheme.typography.headlineSmall, color = Color.White, fontWeight = FontWeight.ExtraBold)
                      val officeLine = listOfNotNull(session.user.designationName, session.user.jurisdictionName).joinToString(" · ")
                      if (officeLine.isNotBlank()) {
                        Text(officeLine, style = MaterialTheme.typography.bodySmall, color = Color.White.copy(alpha = 0.86f))
                      }
                    }
                    IconButton(onClick = onRefresh, modifier = Modifier.testTag("officer_dashboard_refresh")) {
                      Icon(Icons.Default.Refresh, contentDescription = "Refresh dashboard", tint = Color.White)
                    }
                  }

                  if (session.roles.isNotEmpty()) {
                    Row(
                      modifier = Modifier.horizontalScroll(rememberScrollState()),
                      horizontalArrangement = Arrangement.spacedBy(6.dp),
                    ) {
                      session.roles.take(4).forEach { role ->
                        Surface(color = Color.White.copy(alpha = 0.15f), shape = RoundedCornerShape(999.dp)) {
                          Text(
                            text = role.replace('_', ' '),
                            style = MaterialTheme.typography.labelSmall,
                            color = Color.White,
                            modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp),
                          )
                        }
                      }
                    }
                  }

                  Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                    Button(
                      onClick = { onOpenQueue("assigned") },
                      colors = ButtonDefaults.buttonColors(containerColor = Color.White, contentColor = OfficerNavyStart),
                      shape = RoundedCornerShape(14.dp),
                      modifier = Modifier.weight(1f).testTag("officer_hero_queue_button"),
                    ) {
                      Icon(Icons.AutoMirrored.Filled.Assignment, contentDescription = null, modifier = Modifier.size(18.dp))
                      Spacer(Modifier.width(6.dp))
                      Text("Work Queue", fontWeight = FontWeight.Bold)
                    }
                    OutlinedButton(
                      onClick = onOpenOperations,
                      border = BorderStroke(1.dp, Color.White.copy(alpha = 0.58f)),
                      colors = ButtonDefaults.outlinedButtonColors(contentColor = Color.White),
                      shape = RoundedCornerShape(14.dp),
                      modifier = Modifier.weight(1f).testTag("officer_hero_ops_button"),
                    ) {
                      Icon(Icons.Default.Workspaces, contentDescription = null, modifier = Modifier.size(18.dp))
                      Spacer(Modifier.width(6.dp))
                      Text("Operations")
                    }
                  }

                  if (canHelpdesk) {
                    OutlinedButton(
                      onClick = onOpenHelpdesk,
                      border = BorderStroke(1.dp, Color(0xFFA7EAEE).copy(alpha = 0.55f)),
                      colors = ButtonDefaults.outlinedButtonColors(contentColor = Color(0xFFE0F9FB)),
                      shape = RoundedCornerShape(14.dp),
                      modifier = Modifier.fillMaxWidth().testTag("officer_hero_helpdesk_button"),
                    ) {
                      Icon(Icons.Default.AddCircleOutline, contentDescription = null, modifier = Modifier.size(18.dp))
                      Spacer(Modifier.width(6.dp))
                      Text("Register Walk-In / Helpdesk Grievance")
                    }
                  }
                }
              }
            }

            // Near-Breach Warning Banner (matching InternalDashboardPage.tsx)
            if (dashboard.nearBreach > 0 || dashboard.slaBreached > 0) {
              item {
                val (amberBg, amberFg) = adaptiveToneColors("amber")
                Surface(
                  color = amberBg,
                  shape = RoundedCornerShape(18.dp),
                  shadowElevation = 4.dp,
                  border = BorderStroke(1.dp, amberFg.copy(alpha = 0.35f)),
                  modifier = Modifier
                    .padding(horizontal = 16.dp)
                    .fillMaxWidth()
                    .clickable { onOpenQueue(if (dashboard.slaBreached > 0) "sla-breached" else "sla-warning") },
                ) {
                  Row(
                    modifier = Modifier.padding(14.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(10.dp),
                  ) {
                    Icon(Icons.Default.WarningAmber, contentDescription = null, tint = amberFg)
                    Column(modifier = Modifier.weight(1f)) {
                      Text("SLA Attention Required", style = MaterialTheme.typography.titleSmall, color = amberFg, fontWeight = FontWeight.Bold)
                      Text(
                        "${dashboard.slaBreached} breached · ${dashboard.nearBreach} approaching SLA deadline. Tap to review.",
                        style = MaterialTheme.typography.bodySmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                      )
                    }
                    Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, contentDescription = null, tint = amberFg)
                  }
                }
              }
            }

            if (busy && dashboard.total == 0 && dashboard.recent.isEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  LoadingStateCard("Loading officer KPI summary…")
                }
              }
            }

            item {
              Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  SectionHeader(eyebrow = "LIVE KPI DECK", title = "Operational Pulse", actionLabel = "Swipe →")
                }
                LazyRow(
                  contentPadding = PaddingValues(horizontal = 16.dp, vertical = 8.dp),
                  horizontalArrangement = Arrangement.spacedBy(12.dp),
                  modifier = Modifier.testTag("officer_kpi_carousel"),
                ) {
                  item { SpotlightKpiCard("Assigned", dashboard.assigned.toString(), "On your desk", Icons.Default.AssignmentInd, MaterialTheme.colorScheme.primary) { onOpenQueue("assigned") } }
                  item { SpotlightKpiCard("SLA Breached", dashboard.slaBreached.toString(), "Immediate action", Icons.Default.ErrorOutline, StatusRedFg) { onOpenQueue("sla-breached") } }
                  item { SpotlightKpiCard("Near SLA", dashboard.nearBreach.toString(), "Due soon", Icons.Default.Schedule, StatusAmberFg) { onOpenQueue("sla-warning") } }
                  item { SpotlightKpiCard("Escalated", dashboard.escalated.toString(), "Priority review", Icons.Default.WarningAmber, StatusRedFg) { onOpenQueue("escalated") } }
                  item { SpotlightKpiCard("Open / Active", (dashboard.inProgress + dashboard.open).toString(), "Active queue", Icons.Default.HourglassTop, StatusBlueFg) { onOpenQueue("all") } }
                  item { SpotlightKpiCard("Disposed", (dashboard.resolved + dashboard.closed).toString(), "Resolved & closed", Icons.Default.CheckCircle, StatusGreenFg) { onOpenQueue("all") } }
                  item { SpotlightKpiCard("Transferred", dashboard.transferred.toString(), "Routed across units", Icons.Default.TrendingUp, StatusPurpleFg) { onOpenQueue("all") } }
                  item { SpotlightKpiCard("Total Cases", dashboard.total.toString(), "All accessible", Icons.Default.FolderOpen, StatusBlueFg) { onOpenQueue("all") } }
                }
              }
            }

            item {
              Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                SlaDonutSummaryCard(
                  resolved = dashboard.resolved + dashboard.closed,
                  active = (dashboard.open + dashboard.assigned + dashboard.inProgress).coerceAtLeast(0),
                  nearSla = dashboard.nearBreach,
                  breached = dashboard.slaBreached,
                )
              }
            }

            if (dashboard.hearingUpcoming != null || dashboard.legalActive != null || dashboard.complianceOverdue != null) {
              item {
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                  Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                    SectionHeader(eyebrow = "CONNECTED MODULES", title = "Hearings, Legal & Compliance")
                  }
                  LazyRow(
                    contentPadding = PaddingValues(horizontal = 16.dp, vertical = 8.dp),
                    horizontalArrangement = Arrangement.spacedBy(12.dp),
                  ) {
                    dashboard.hearingUpcoming?.let {
                      item { SpotlightKpiCard("Hearings", it.toString(), "Upcoming sittings", Icons.Default.Gavel, StatusBlueFg, onClick = onOpenOperations) }
                    }
                    dashboard.legalActive?.let {
                      item { SpotlightKpiCard("Legal Cases", it.toString(), "Active matters", Icons.Default.Gavel, StatusPurpleFg, onClick = onOpenOperations) }
                    }
                    dashboard.complianceOverdue?.let {
                      item { SpotlightKpiCard("Compliance", it.toString(), "Overdue ATRs", Icons.Default.Shield, StatusRedFg, onClick = onOpenOperations) }
                    }
                    dashboard.complianceContempt?.let {
                      item { SpotlightKpiCard("Contempt", it.toString(), "Flagged review", Icons.Default.WarningAmber, StatusAmberFg, onClick = onOpenOperations) }
                    }
                  }
                }
              }
            }
          }

          1 -> {
            // ANALYTICS TAB
            item {
              Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                SlaDonutSummaryCard(
                  resolved = dashboard.resolved + dashboard.closed,
                  active = (dashboard.open + dashboard.assigned + dashboard.inProgress).coerceAtLeast(0),
                  nearSla = dashboard.nearBreach,
                  breached = dashboard.slaBreached,
                )
              }
            }
            if (dashboard.byStatus.isNotEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  BarBreakdownCard("Cases by Status", dashboard.byStatus, MaterialTheme.colorScheme.primary, ::formatStatusLabel)
                }
              }
            }
            if (dashboard.byPriority.isNotEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  BarBreakdownCard("Cases by Priority", dashboard.byPriority, StatusAmberFg)
                }
              }
            }
            if (dashboard.byCategory.isNotEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  BarBreakdownCard("Top Service Categories", dashboard.byCategory, StatusBlueFg)
                }
              }
            }
            if (dashboard.byStatus.isEmpty() && dashboard.byCategory.isEmpty() && dashboard.byPriority.isEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  EmptyStateCard("No analytics yet", "Sync with the server to view status, priority, and category distributions.")
                }
              }
            }
          }

          2 -> {
            // WORKLOAD & JURISDICTIONS TAB
            if (dashboard.districts.isNotEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  BarBreakdownCard("Jurisdiction / District Breakdown", dashboard.districts, StatusPurpleFg)
                }
              }
            }
            if (dashboard.officerPerformance.isNotEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  BarBreakdownCard("Officer Workload & Resolution", dashboard.officerPerformance, StatusGreenFg)
                }
              }
            }
            if (dashboard.districts.isEmpty() && dashboard.officerPerformance.isEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  EmptyStateCard("No workload metrics available", "District and officer performance breakdowns appear here for supervisory scopes.")
                }
              }
            }
          }

          else -> {
            // RECENT CASES TAB
            item {
              Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                CollapsibleSearchFilterSortBar(
                  summaryText = "${filteredRecent.size} recent case${if (filteredRecent.size == 1) "" else "s"}",
                  searchQuery = recentSearch,
                  onSearchQueryChange = { recentSearch = it },
                  searchPlaceholder = "Search ref, title, citizen…",
                  activeFilterCount = if (recentStatus.isNotBlank()) 1 else 0,
                  sortOptions = listOf(
                    "newest" to "Newest",
                    "oldest" to "Oldest",
                    "sla" to "SLA Due",
                    "ref" to "Reference",
                  ),
                  selectedSort = recentSort,
                  defaultSort = "newest",
                  onSelectSort = { recentSort = it },
                  onResetAll = {
                    recentSearch = ""
                    recentStatus = ""
                    recentSort = "newest"
                  },
                  testTagPrefix = "dash_recent",
                  filterContent = {
                    val statuses = dashboard.recent.map { it.status }.distinct()
                    Text("STATUS", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                    Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                      FilterChip(selected = recentStatus.isBlank(), onClick = { recentStatus = "" }, label = { Text("All") })
                      statuses.forEach { st ->
                        FilterChip(selected = recentStatus == st, onClick = { recentStatus = if (recentStatus == st) "" else st }, label = { Text(formatStatusLabel(st)) })
                      }
                    }
                  },
                )
              }
            }
            if (filteredRecent.isEmpty()) {
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  EmptyStateCard(
                    title = "No matching recent cases",
                    message = "Cases assigned to you or within your jurisdiction will appear here.",
                    actionLabel = "Open Work Queue",
                    onAction = { onOpenQueue("all") },
                  )
                }
              }
            } else {
              items(filteredRecent, key = { it.id }) { item ->
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  CaseSummaryCard(item = item, showOfficerMeta = true, onClick = { onOpenCase(item.id) })
                }
              }
            }
          }
        }

        item { Spacer(Modifier.height(72.dp)) }
      }
    }
  }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun OfficerQueueScreen(
  session: SessionState,
  lookups: AppLookups,
  queueKind: String,
  cases: List<CaseSummary>,
  nextCursor: String?,
  busy: Boolean,
  onSelectQueue: (String) -> Unit,
  onFilterCases: (queueKind: String, search: String, status: String) -> Unit,
  onLoadMore: (search: String, status: String) -> Unit,
  onOpenCase: (String) -> Unit,
  onOpenHelpdesk: () -> Unit,
) {
  var searchQuery by remember { mutableStateOf("") }
  var selectedStatus by remember { mutableStateOf("") }
  var selectedPriority by remember { mutableStateOf("") }
  var selectedCategory by remember { mutableStateOf("") }
  var selectedJurisdiction by remember { mutableStateOf("") }
  var selectedFlag by remember { mutableStateOf("") }
  var selectedSort by remember { mutableStateOf("newest") }

  val queueOptions = remember(session.permissions) {
    buildList {
      add("assigned" to "Assigned")
      if (session.hasAnyPermission("CASE_VIEW_JURISDICTION", "CASE_VIEW_STATE")) {
        add("jurisdiction" to "Jurisdiction")
      }
      add("escalated" to "Escalated")
      add("sla-warning" to "Near SLA")
      add("sla-breached" to "Breached")
      add("all" to "All")
    }
  }

  val selectedQueueIdx = queueOptions.indexOfFirst { it.first == queueKind }.coerceAtLeast(0)
  val topTabs = remember(queueOptions) {
    queueOptions.map { (key, label) -> AppTopTabItem(key, label) }
  }

  val statusOptions = remember(lookups.statuses) {
    val raw = lookups.statuses.ifEmpty {
      listOf("OPEN", "ASSIGNED", "IN_PROGRESS", "MORE_INFO_REQUIRED", "UNDER_REVIEW", "ESCALATED", "RESOLVED", "CLOSED")
    }
    listOf("" to "All") + raw.map { it to formatStatusLabel(it) }
  }

  val priorities = remember(cases) { cases.map { it.priorityName }.filter { it.isNotBlank() }.distinct().sorted() }
  val categories = remember(cases) { cases.map { it.categoryName }.filter { it.isNotBlank() }.distinct().sorted() }
  val jurisdictions = remember(cases) { cases.map { it.jurisdictionName }.filter { it.isNotBlank() }.distinct().sorted() }

  val activeFilterCount = listOf(selectedStatus, selectedPriority, selectedCategory, selectedJurisdiction, selectedFlag).count { it.isNotBlank() }

  val visibleCases = remember(cases, searchQuery, selectedPriority, selectedCategory, selectedJurisdiction, selectedFlag, selectedSort) {
    val base = cases.filter { c ->
      val matchQ = searchQuery.isBlank() ||
        c.referenceNo.contains(searchQuery, true) ||
        c.title.contains(searchQuery, true) ||
        (c.requesterName?.contains(searchQuery, true) == true) ||
        (c.requesterMobile?.contains(searchQuery, true) == true)
      val matchPri = selectedPriority.isBlank() || c.priorityName == selectedPriority
      val matchCat = selectedCategory.isBlank() || c.categoryName == selectedCategory
      val matchJur = selectedJurisdiction.isBlank() || c.jurisdictionName == selectedJurisdiction
      val matchFlag = when (selectedFlag) {
        "citizen_update" -> c.hasUnreadCitizenUpdate
        "transfer" -> c.hasPendingTransferRequest
        "escalated" -> c.escalationLevel > 0
        else -> true
      }
      matchQ && matchPri && matchCat && matchJur && matchFlag
    }
    when (selectedSort) {
      "oldest" -> base.sortedBy { it.createdAt.orEmpty() }
      "sla" -> base.sortedBy { it.slaDueAt ?: "9999" }
      "escalation" -> base.sortedByDescending { it.escalationLevel }
      "ref" -> base.sortedBy { it.referenceNo }
      else -> base.sortedByDescending { it.createdAt.orEmpty() }
    }
  }

  Column(modifier = Modifier.fillMaxSize()) {
    // Queue Top Tabs
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = selectedQueueIdx,
      onSelect = { idx ->
        val key = queueOptions[idx].first
        selectedStatus = ""
        selectedPriority = ""
        selectedCategory = ""
        selectedJurisdiction = ""
        selectedFlag = ""
        onSelectQueue(key)
      },
      testTagPrefix = "queue_tab",
    )

    PullToRefreshBox(
      isRefreshing = busy,
      onRefresh = { onFilterCases(queueKind, searchQuery.trim(), selectedStatus) },
      modifier = Modifier.weight(1f).fillMaxWidth(),
    ) {
      LazyColumn(
        modifier = Modifier.fillMaxSize().testTag("officer_queue_screen"),
        contentPadding = PaddingValues(start = 16.dp, end = 16.dp, top = 12.dp, bottom = 84.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
      ) {
        item {
          CollapsibleSearchFilterSortBar(
            summaryText = "${visibleCases.size} case${if (visibleCases.size == 1) "" else "s"} in ${queueOptions[selectedQueueIdx].second}",
            searchQuery = searchQuery,
            onSearchQueryChange = { searchQuery = it },
            searchPlaceholder = "Search ref no., title, citizen, mobile…",
            onSearchSubmit = { onFilterCases(queueKind, searchQuery.trim(), selectedStatus) },
            activeFilterCount = activeFilterCount,
            sortOptions = listOf(
              "newest" to "Newest",
              "oldest" to "Oldest",
              "sla" to "SLA Due",
              "escalation" to "Escalation",
              "ref" to "Reference",
            ),
            selectedSort = selectedSort,
            defaultSort = "newest",
            onSelectSort = { selectedSort = it },
            onResetAll = {
              searchQuery = ""
              selectedStatus = ""
              selectedPriority = ""
              selectedCategory = ""
              selectedJurisdiction = ""
              selectedFlag = ""
              selectedSort = "newest"
              onFilterCases(queueKind, "", "")
            },
            testTagPrefix = "officer_queue",
            trailingExtra = if (session.hasPermission("CASE_CREATE_HELPDESK")) {
              {
                IconButton(onClick = onOpenHelpdesk, modifier = Modifier.testTag("queue_helpdesk_button")) {
                  Icon(Icons.Default.AddCircleOutline, contentDescription = "Helpdesk intake", tint = MaterialTheme.colorScheme.primary)
                }
              }
            } else null,
            filterContent = {
              Text("STATUS", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                statusOptions.forEach { (code, label) ->
                  FilterChip(
                    selected = selectedStatus == code,
                    onClick = {
                      selectedStatus = code
                      onFilterCases(queueKind, searchQuery.trim(), code)
                    },
                    label = { Text(label) },
                  )
                }
              }
              Text("FLAGS", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                listOf("" to "Any", "citizen_update" to "Citizen Update", "transfer" to "Pending Transfer", "escalated" to "Escalated").forEach { (k, l) ->
                  FilterChip(selected = selectedFlag == k, onClick = { selectedFlag = if (selectedFlag == k) "" else k }, label = { Text(l) })
                }
              }
              if (priorities.isNotEmpty()) {
                Text("PRIORITY", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                  FilterChip(selected = selectedPriority.isBlank(), onClick = { selectedPriority = "" }, label = { Text("All") })
                  priorities.forEach { p ->
                    FilterChip(selected = selectedPriority == p, onClick = { selectedPriority = if (selectedPriority == p) "" else p }, label = { Text(p) })
                  }
                }
              }
              if (categories.isNotEmpty()) {
                Text("CATEGORY", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                  FilterChip(selected = selectedCategory.isBlank(), onClick = { selectedCategory = "" }, label = { Text("All") })
                  categories.forEach { cat ->
                    FilterChip(selected = selectedCategory == cat, onClick = { selectedCategory = if (selectedCategory == cat) "" else cat }, label = { Text(cat) })
                  }
                }
              }
              if (jurisdictions.isNotEmpty()) {
                Text("JURISDICTION", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                  FilterChip(selected = selectedJurisdiction.isBlank(), onClick = { selectedJurisdiction = "" }, label = { Text("All") })
                  jurisdictions.forEach { j ->
                    FilterChip(selected = selectedJurisdiction == j, onClick = { selectedJurisdiction = if (selectedJurisdiction == j) "" else j }, label = { Text(j) })
                  }
                }
              }
            },
          )
        }

        if (busy && visibleCases.isEmpty()) {
          item { LoadingStateCard("Loading work queue…") }
        } else if (visibleCases.isEmpty()) {
          item {
            EmptyStateCard(
              title = "Queue is clear",
              message = "No cases match this queue filter right now.",
              actionLabel = "Refresh Queue",
              onAction = { onFilterCases(queueKind, searchQuery.trim(), selectedStatus) },
            )
          }
        } else {
          items(visibleCases, key = { it.id }) { item ->
            CaseSummaryCard(
              item = item,
              showOfficerMeta = true,
              onClick = { onOpenCase(item.id) },
            )
          }

          if (!nextCursor.isNullOrBlank()) {
            item {
              OutlinedButton(
                onClick = { onLoadMore(searchQuery.trim(), selectedStatus) },
                enabled = !busy,
                modifier = Modifier.fillMaxWidth().testTag("officer_queue_load_more"),
              ) {
                Text(if (busy) "Loading more…" else "Load More Cases")
              }
            }
          }
        }
      }
    }
  }
}
