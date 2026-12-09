package com.example.ui.screens

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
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
import androidx.compose.material.icons.filled.AddCircleOutline
import androidx.compose.material.icons.filled.AssignmentInd
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Clear
import androidx.compose.material.icons.filled.ErrorOutline
import androidx.compose.material.icons.filled.FolderOpen
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.HourglassTop
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Schedule
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.Shield
import androidx.compose.material.icons.filled.TrendingUp
import androidx.compose.material.icons.filled.WarningAmber
import androidx.compose.material.icons.filled.Workspaces
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.FilterChip
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.pulltorefresh.PullToRefreshBox
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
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
import com.example.ui.components.BarBreakdownCard
import com.example.ui.components.CaseSummaryCard
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.SectionHeader
import com.example.ui.components.SlaDonutSummaryCard
import com.example.ui.components.SpotlightKpiCard
import com.example.ui.components.appCardBorder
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
) {
  val canHelpdesk = session.hasPermission("CASE_CREATE_HELPDESK")

  PullToRefreshBox(
    isRefreshing = busy,
    onRefresh = onRefresh,
    modifier = Modifier.fillMaxSize(),
  ) {
    LazyColumn(
      modifier = Modifier.fillMaxSize().testTag("officer_dashboard_screen"),
      contentPadding = PaddingValues(vertical = 14.dp),
      verticalArrangement = Arrangement.spacedBy(16.dp),
    ) {
      // Illustrated Executive Command Hero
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
                Text(
                  text = "OFFICER COMMAND CENTER",
                  style = MaterialTheme.typography.labelSmall,
                  color = Color(0xFFA7EAEE),
                )
                Text(
                  text = session.user.fullName,
                  style = MaterialTheme.typography.headlineSmall,
                  color = Color.White,
                  fontWeight = FontWeight.ExtraBold,
                )
                val officeLine = listOfNotNull(
                  session.user.designationName,
                  session.user.jurisdictionName,
                ).joinToString(" · ")
                if (officeLine.isNotBlank()) {
                  Text(
                    text = officeLine,
                    style = MaterialTheme.typography.bodySmall,
                    color = Color.White.copy(alpha = 0.86f),
                  )
                }
              }
              IconButton(
                onClick = onRefresh,
                modifier = Modifier.testTag("officer_dashboard_refresh"),
              ) {
                Icon(Icons.Default.Refresh, contentDescription = "Refresh dashboard", tint = Color.White)
              }
            }

            if (session.roles.isNotEmpty()) {
              Row(
                modifier = Modifier.horizontalScroll(rememberScrollState()),
                horizontalArrangement = Arrangement.spacedBy(6.dp),
              ) {
                session.roles.take(4).forEach { role ->
                  Surface(
                    color = Color.White.copy(alpha = 0.15f),
                    shape = RoundedCornerShape(999.dp),
                  ) {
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
                colors = ButtonDefaults.buttonColors(
                  containerColor = Color.White,
                  contentColor = OfficerNavyStart,
                ),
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

      if (busy && dashboard.total == 0 && dashboard.recent.isEmpty()) {
        item {
          Box(modifier = Modifier.padding(horizontal = 16.dp)) {
            LoadingStateCard("Loading officer KPI summary…")
          }
        }
      }

      // Horizontally Scrollable Mobile KPI Spotlight Carousel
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
            item {
              SpotlightKpiCard(
                label = "Assigned",
                value = dashboard.assigned.toString(),
                subtitle = "On your desk",
                icon = Icons.Default.AssignmentInd,
                accentColor = MaterialTheme.colorScheme.primary,
                onClick = { onOpenQueue("assigned") },
              )
            }
            item {
              SpotlightKpiCard(
                label = "SLA Breached",
                value = dashboard.slaBreached.toString(),
                subtitle = "Immediate action",
                icon = Icons.Default.ErrorOutline,
                accentColor = StatusRedFg,
                onClick = { onOpenQueue("sla-breached") },
              )
            }
            item {
              SpotlightKpiCard(
                label = "Near SLA",
                value = dashboard.nearBreach.toString(),
                subtitle = "Due soon",
                icon = Icons.Default.Schedule,
                accentColor = StatusAmberFg,
                onClick = { onOpenQueue("sla-warning") },
              )
            }
            item {
              SpotlightKpiCard(
                label = "Escalated",
                value = dashboard.escalated.toString(),
                subtitle = "Priority review",
                icon = Icons.Default.WarningAmber,
                accentColor = StatusRedFg,
                onClick = { onOpenQueue("escalated") },
              )
            }
            item {
              SpotlightKpiCard(
                label = "In Progress",
                value = (dashboard.inProgress + dashboard.open).toString(),
                subtitle = "Active queue",
                icon = Icons.Default.HourglassTop,
                accentColor = StatusBlueFg,
                onClick = { onOpenQueue("all") },
              )
            }
            item {
              SpotlightKpiCard(
                label = "Disposed",
                value = (dashboard.resolved + dashboard.closed).toString(),
                subtitle = "Resolved & closed",
                icon = Icons.Default.CheckCircle,
                accentColor = StatusGreenFg,
                onClick = { onOpenQueue("all") },
              )
            }
            item {
              SpotlightKpiCard(
                label = "Transferred",
                value = dashboard.transferred.toString(),
                subtitle = "Routed across units",
                icon = Icons.Default.TrendingUp,
                accentColor = StatusPurpleFg,
                onClick = { onOpenQueue("all") },
              )
            }
            item {
              SpotlightKpiCard(
                label = "Total Cases",
                value = dashboard.total.toString(),
                subtitle = "All accessible",
                icon = Icons.Default.FolderOpen,
                accentColor = StatusBlueFg,
                onClick = { onOpenQueue("all") },
              )
            }
          }
        }
      }

      // Custom Radial SLA Donut Summary Card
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

      // Optional Connected Module Strip (Horizontal Scroll)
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
                item {
                  SpotlightKpiCard(
                    label = "Hearings",
                    value = it.toString(),
                    subtitle = "Upcoming sittings",
                    icon = Icons.Default.Gavel,
                    accentColor = StatusBlueFg,
                    onClick = onOpenOperations,
                  )
                }
              }
              dashboard.legalActive?.let {
                item {
                  SpotlightKpiCard(
                    label = "Legal Cases",
                    value = it.toString(),
                    subtitle = "Active matters",
                    icon = Icons.Default.Gavel,
                    accentColor = StatusPurpleFg,
                    onClick = onOpenOperations,
                  )
                }
              }
              dashboard.complianceOverdue?.let {
                item {
                  SpotlightKpiCard(
                    label = "Compliance",
                    value = it.toString(),
                    subtitle = "Overdue ATRs",
                    icon = Icons.Default.Shield,
                    accentColor = StatusRedFg,
                    onClick = onOpenOperations,
                  )
                }
              }
            }
          }
        }
      }

      // Breakdown charts
      if (dashboard.byStatus.isNotEmpty()) {
        item {
          Box(modifier = Modifier.padding(horizontal = 16.dp)) {
            BarBreakdownCard(
              title = "Cases by Status",
              items = dashboard.byStatus,
              accentColor = MaterialTheme.colorScheme.primary,
              formatLabel = ::formatStatusLabel,
            )
          }
        }
      }
      if (dashboard.byCategory.isNotEmpty()) {
        item {
          Box(modifier = Modifier.padding(horizontal = 16.dp)) {
            BarBreakdownCard(
              title = "Top Categories",
              items = dashboard.byCategory,
              accentColor = StatusBlueFg,
            )
          }
        }
      }
      if (dashboard.districts.isNotEmpty()) {
        item {
          Box(modifier = Modifier.padding(horizontal = 16.dp)) {
            BarBreakdownCard(
              title = "Jurisdiction Breakdown",
              items = dashboard.districts,
              accentColor = StatusPurpleFg,
            )
          }
        }
      }
      if (dashboard.officerPerformance.isNotEmpty()) {
        item {
          Box(modifier = Modifier.padding(horizontal = 16.dp)) {
            BarBreakdownCard(
              title = "Officer Workload & Resolution",
              items = dashboard.officerPerformance,
              accentColor = StatusGreenFg,
            )
          }
        }
      }

      // Recent Cases
      item {
        Box(modifier = Modifier.padding(horizontal = 16.dp)) {
          SectionHeader(
            eyebrow = "LATEST ACTIVITY",
            title = "Recent Cases",
            actionLabel = "View Queue",
            onAction = { onOpenQueue("assigned") },
          )
        }
      }
      if (dashboard.recent.isEmpty()) {
        item {
          Box(modifier = Modifier.padding(horizontal = 16.dp)) {
            EmptyStateCard(
              title = "No recent cases",
              message = "Cases assigned to you or within your jurisdiction will appear here.",
              actionLabel = "Open Work Queue",
              onAction = { onOpenQueue("all") },
            )
          }
        }
      } else {
        items(dashboard.recent, key = { it.id }) { item ->
          Box(modifier = Modifier.padding(horizontal = 16.dp)) {
            CaseSummaryCard(
              item = item,
              showOfficerMeta = true,
              onClick = { onOpenCase(item.id) },
            )
          }
        }
      }

      item { Spacer(Modifier.height(72.dp)) }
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

  val statusOptions = remember(lookups.statuses) {
    val raw = lookups.statuses.ifEmpty {
      listOf("OPEN", "ASSIGNED", "IN_PROGRESS", "MORE_INFO_REQUIRED", "UNDER_REVIEW", "ESCALATED", "RESOLVED", "CLOSED")
    }
    listOf("" to "All Statuses") + raw.map { it to formatStatusLabel(it) }
  }

  PullToRefreshBox(
    isRefreshing = busy,
    onRefresh = { onFilterCases(queueKind, searchQuery.trim(), selectedStatus) },
    modifier = Modifier.fillMaxSize(),
  ) {
    LazyColumn(
      modifier = Modifier.fillMaxSize().testTag("officer_queue_screen"),
      contentPadding = PaddingValues(start = 16.dp, end = 16.dp, top = 16.dp, bottom = 84.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        Row(
          modifier = Modifier.fillMaxWidth(),
          horizontalArrangement = Arrangement.SpaceBetween,
          verticalAlignment = Alignment.CenterVertically,
        ) {
          Column(modifier = Modifier.weight(1f)) {
            Text("WORK QUEUES", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
            Text("Grievance Processing", style = MaterialTheme.typography.headlineSmall)
          }
          if (session.hasPermission("CASE_CREATE_HELPDESK")) {
            OutlinedButton(
              onClick = onOpenHelpdesk,
              shape = RoundedCornerShape(12.dp),
              modifier = Modifier.testTag("queue_helpdesk_button"),
            ) {
              Icon(Icons.Default.AddCircleOutline, contentDescription = null, modifier = Modifier.size(16.dp))
              Spacer(Modifier.width(4.dp))
              Text("Helpdesk")
            }
          }
        }
      }

      // Queue kind tabs (horizontal scroll)
      item {
        Row(
          modifier = Modifier.fillMaxWidth().horizontalScroll(rememberScrollState()),
          horizontalArrangement = Arrangement.spacedBy(8.dp),
        ) {
          queueOptions.forEach { (key, label) ->
            FilterChip(
              selected = queueKind == key,
              onClick = {
                selectedStatus = ""
                onSelectQueue(key)
              },
              label = { Text(label) },
              modifier = Modifier.testTag("queue_chip_$key"),
            )
          }
        }
      }

      // Search + Status filters
      item {
        val filterShape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = filterShape),
          shape = filterShape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalAlignment = Alignment.CenterVertically) {
              OutlinedTextField(
                value = searchQuery,
                onValueChange = { searchQuery = it },
                placeholder = { Text("Search ref no., title, or citizen…") },
                leadingIcon = { Icon(Icons.Default.Search, contentDescription = null) },
                trailingIcon = {
                  if (searchQuery.isNotBlank()) {
                    IconButton(onClick = {
                      searchQuery = ""
                      onFilterCases(queueKind, "", selectedStatus)
                    }) {
                      Icon(Icons.Default.Clear, contentDescription = "Clear search")
                    }
                  }
                },
                singleLine = true,
                shape = RoundedCornerShape(12.dp),
                modifier = Modifier.weight(1f).testTag("officer_queue_search"),
              )
              Button(
                onClick = { onFilterCases(queueKind, searchQuery.trim(), selectedStatus) },
                shape = RoundedCornerShape(12.dp),
                modifier = Modifier.height(54.dp).testTag("officer_queue_search_btn"),
              ) {
                Text("Find")
              }
            }

            Row(
              modifier = Modifier.fillMaxWidth().horizontalScroll(rememberScrollState()),
              horizontalArrangement = Arrangement.spacedBy(6.dp),
            ) {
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
          }
        }
      }

      if (busy && cases.isEmpty()) {
        item { LoadingStateCard("Loading work queue…") }
      } else if (cases.isEmpty()) {
        item {
          EmptyStateCard(
            title = "Queue is clear",
            message = "No cases match this queue filter right now.",
            actionLabel = "Refresh Queue",
            onAction = { onFilterCases(queueKind, searchQuery.trim(), selectedStatus) },
          )
        }
      } else {
        items(cases, key = { it.id }) { item ->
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
