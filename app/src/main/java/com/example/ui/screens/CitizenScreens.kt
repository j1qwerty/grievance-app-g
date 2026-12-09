package com.example.ui.screens

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.animation.AnimatedVisibility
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
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.HelpOutline
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.automirrored.filled.Send
import androidx.compose.material.icons.filled.AccountBalance
import androidx.compose.material.icons.filled.AttachFile
import androidx.compose.material.icons.filled.Badge
import androidx.compose.material.icons.filled.Call
import androidx.compose.material.icons.filled.Campaign
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.CloudUpload
import androidx.compose.material.icons.filled.DeleteOutline
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.Drafts
import androidx.compose.material.icons.filled.Email
import androidx.compose.material.icons.filled.ExpandLess
import androidx.compose.material.icons.filled.ExpandMore
import androidx.compose.material.icons.filled.FolderOpen
import androidx.compose.material.icons.filled.LocationOn
import androidx.compose.material.icons.filled.NoteAdd
import androidx.compose.material.icons.filled.Person
import androidx.compose.material.icons.filled.PhotoLibrary
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Replay
import androidx.compose.material.icons.filled.Save
import androidx.compose.material.icons.filled.Schedule
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.TaskAlt
import androidx.compose.material.icons.filled.VerifiedUser
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.Checkbox
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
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
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.example.R
import com.example.data.model.AppLookups
import com.example.data.model.CaseSummary
import com.example.data.model.NamedMetric
import com.example.data.model.OfflineDraftModel
import com.example.data.model.PublicDashboardModel
import com.example.data.model.SelectedFile
import com.example.data.model.UserProfile
import com.example.data.model.formatStatusLabel
import com.example.ui.components.AppTopTabBar
import com.example.ui.components.AppTopTabItem
import com.example.ui.components.BarBreakdownCard
import com.example.ui.components.CaseSummaryCard
import com.example.ui.components.CollapsibleSearchFilterSortBar
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.SectionHeader
import com.example.ui.components.SpotlightKpiCard
import com.example.ui.components.appCardBorder
import com.example.ui.components.appCardShadow
import com.example.ui.components.readUriToSelectedFile
import com.example.ui.theme.HeroTealEnd
import com.example.ui.theme.HeroTealStart
import com.example.ui.theme.StatusAmberFg
import com.example.ui.theme.StatusBlueFg
import com.example.ui.theme.StatusGreenFg
import com.example.ui.theme.StatusPurpleFg

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun CitizenHomeScreen(
  user: UserProfile?,
  dashboard: PublicDashboardModel,
  cases: List<CaseSummary>,
  drafts: List<OfflineDraftModel>,
  isOnline: Boolean,
  busy: Boolean,
  onRefresh: () -> Unit,
  onSubmitClick: () -> Unit,
  onTrackClick: () -> Unit,
  onCitizenSignIn: () -> Unit,
  onOfficerSignIn: () -> Unit,
  onViewAllCases: () -> Unit,
  onOpenCase: (String) -> Unit,
  onResumeDraft: (OfflineDraftModel) -> Unit,
  onSubmitDraftNow: (OfflineDraftModel) -> Unit,
  onDeleteDraft: (Long) -> Unit,
  onOpenHelp: () -> Unit,
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var selectedTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 2)) }
  LaunchedEffect(initialTab, tabNavTick) { selectedTab = initialTab.coerceIn(0, 2) }
  val topTabs = remember {
    listOf(
      AppTopTabItem("overview", "Overview"),
      AppTopTabItem("portal", "Portal & Notices"),
      AppTopTabItem("how_it_works", "How It Works"),
    )
  }

  Column(modifier = Modifier.fillMaxSize()) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = selectedTab,
      onSelect = { selectedTab = it },
      testTagPrefix = "citizen_home_tab",
    )

    PullToRefreshBox(
      isRefreshing = busy,
      onRefresh = onRefresh,
      modifier = Modifier.weight(1f).fillMaxWidth(),
    ) {
      LazyColumn(
        modifier = Modifier.fillMaxSize().testTag("citizen_home_list"),
        contentPadding = PaddingValues(vertical = 14.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp),
      ) {
        when (selectedTab) {
          0 -> {
            // Illustrated Hero Card
            item {
              val heroShape = RoundedCornerShape(26.dp)
              Box(
                modifier = Modifier
                  .padding(horizontal = 16.dp)
                  .fillMaxWidth()
                  .appCardShadow(elevation = 12.dp, shape = heroShape)
                  .clip(heroShape)
                  .background(HeroTealStart),
              ) {
                Image(
                  painter = painterResource(id = R.drawable.img_civic_hero_1796806272909),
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
                          HeroTealStart.copy(alpha = 0.88f),
                          HeroTealStart.copy(alpha = 0.65f),
                          HeroTealEnd.copy(alpha = 0.50f),
                        )
                      )
                    ),
                )
                Column(
                  modifier = Modifier.padding(22.dp),
                  verticalArrangement = Arrangement.spacedBy(12.dp),
                ) {
                  Surface(
                    color = Color.White.copy(alpha = 0.16f),
                    shape = RoundedCornerShape(999.dp),
                  ) {
                    Row(
                      modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp),
                      verticalAlignment = Alignment.CenterVertically,
                      horizontalArrangement = Arrangement.spacedBy(5.dp),
                    ) {
                      Icon(Icons.Default.VerifiedUser, contentDescription = null, tint = Color(0xFFB5F2F8), modifier = Modifier.size(14.dp))
                      Text(
                        text = "CITIZEN REDRESSAL PORTAL",
                        style = MaterialTheme.typography.labelSmall,
                        color = Color(0xFFE0FAFC),
                      )
                    }
                  }
                  Text(
                    text = if (user != null) "Hello, ${user.fullName.substringBefore(" ")}" else "Your voice matters.",
                    style = MaterialTheme.typography.displaySmall,
                    fontWeight = FontWeight.ExtraBold,
                    color = Color.White,
                  )
                  Text(
                    text = "File concerns with evidence, get transparent timelines, and view every update even offline.",
                    style = MaterialTheme.typography.bodyMedium,
                    color = Color.White.copy(alpha = 0.9f),
                  )
                  Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                    Button(
                      onClick = { if (user != null) onSubmitClick() else onCitizenSignIn() },
                      colors = ButtonDefaults.buttonColors(containerColor = Color.White, contentColor = HeroTealStart),
                      shape = RoundedCornerShape(14.dp),
                      modifier = Modifier.weight(1f).height(48.dp).testTag("hero_submit_btn"),
                    ) {
                      Icon(Icons.Default.NoteAdd, contentDescription = null, modifier = Modifier.size(18.dp))
                      Spacer(Modifier.width(6.dp))
                      Text(if (user != null) "File Grievance" else "Sign In", fontWeight = FontWeight.Bold)
                    }
                    OutlinedButton(
                      onClick = onTrackClick,
                      border = BorderStroke(1.dp, Color.White.copy(alpha = 0.65f)),
                      colors = ButtonDefaults.outlinedButtonColors(contentColor = Color.White),
                      shape = RoundedCornerShape(14.dp),
                      modifier = Modifier.height(48.dp).testTag("hero_track_btn"),
                    ) {
                      Icon(Icons.Default.Search, contentDescription = null, modifier = Modifier.size(18.dp))
                      Spacer(Modifier.width(4.dp))
                      Text("Track")
                    }
                  }
                }
              }
            }

            // Mobile Horizontal Quick-Action Service Strip
            item {
              LazyRow(
                contentPadding = PaddingValues(horizontal = 16.dp, vertical = 6.dp),
                horizontalArrangement = Arrangement.spacedBy(12.dp),
                modifier = Modifier.testTag("citizen_quick_actions_row"),
              ) {
                item {
                  MobileQuickServiceTile(
                    label = "New Case",
                    icon = Icons.Default.NoteAdd,
                    tint = MaterialTheme.colorScheme.primary,
                    onClick = { if (user != null) onSubmitClick() else onCitizenSignIn() },
                  )
                }
                item {
                  MobileQuickServiceTile(
                    label = "Track ID",
                    icon = Icons.Default.Search,
                    tint = StatusBlueFg,
                    onClick = onTrackClick,
                  )
                }
                item {
                  MobileQuickServiceTile(
                    label = if (user != null) "My Cases" else "Citizen OTP",
                    icon = if (user != null) Icons.Default.FolderOpen else Icons.Default.Person,
                    tint = StatusGreenFg,
                    onClick = { if (user != null) onViewAllCases() else onCitizenSignIn() },
                  )
                }
                if (user == null) {
                  item {
                    MobileQuickServiceTile(
                      label = "Officer",
                      icon = Icons.Default.Badge,
                      tint = StatusPurpleFg,
                      onClick = onOfficerSignIn,
                    )
                  }
                }
                item {
                  MobileQuickServiceTile(
                    label = "Help Guide",
                    icon = Icons.AutoMirrored.Filled.HelpOutline,
                    tint = StatusAmberFg,
                    onClick = onOpenHelp,
                  )
                }
              }
            }

            if (user != null) {
              item {
                val totalCount = if (dashboard.total > 0) dashboard.total else cases.size
                val activeCount = if (dashboard.total > 0) dashboard.pending else cases.count { it.status !in listOf("RESOLVED", "CLOSED", "REJECTED") }
                val resolvedCount = if (dashboard.total > 0) dashboard.resolved else cases.count { it.status == "RESOLVED" }
                val closedCount = if (dashboard.total > 0) dashboard.closed else cases.count { it.status == "CLOSED" }
                val reopenedCount = dashboard.reopened

                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                  Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                    SectionHeader("YOUR OVERVIEW", "At a Glance", actionLabel = "Swipe →")
                  }
                  LazyRow(
                    contentPadding = PaddingValues(horizontal = 16.dp, vertical = 8.dp),
                    horizontalArrangement = Arrangement.spacedBy(12.dp),
                    modifier = Modifier.testTag("citizen_kpi_carousel"),
                  ) {
                    item {
                      SpotlightKpiCard(
                        label = "Active Cases",
                        value = activeCount.toString(),
                        subtitle = "In progress",
                        icon = Icons.Default.Schedule,
                        accentColor = StatusBlueFg,
                        onClick = onViewAllCases,
                      )
                    }
                    item {
                      SpotlightKpiCard(
                        label = "Resolved",
                        value = resolvedCount.toString(),
                        subtitle = "Awaiting closure",
                        icon = Icons.Default.CheckCircle,
                        accentColor = StatusGreenFg,
                        onClick = onViewAllCases,
                      )
                    }
                    item {
                      SpotlightKpiCard(
                        label = "Total Filed",
                        value = totalCount.toString(),
                        subtitle = "All submissions",
                        icon = Icons.Default.FolderOpen,
                        accentColor = MaterialTheme.colorScheme.primary,
                        onClick = onViewAllCases,
                      )
                    }
                    item {
                      SpotlightKpiCard(
                        label = "Closed",
                        value = closedCount.toString(),
                        subtitle = "Completed",
                        icon = Icons.Default.TaskAlt,
                        accentColor = StatusPurpleFg,
                        onClick = onViewAllCases,
                      )
                    }
                    if (reopenedCount > 0) {
                      item {
                        SpotlightKpiCard(
                          label = "Reopened",
                          value = reopenedCount.toString(),
                          subtitle = "Under re-review",
                          icon = Icons.Default.Replay,
                          accentColor = StatusAmberFg,
                          onClick = onViewAllCases,
                        )
                      }
                    }
                  }
                }
              }

              // Status & Category breakdowns when cases exist
              if (cases.isNotEmpty()) {
                val statusMetrics = cases.groupingBy { it.status }.eachCount().entries
                  .sortedByDescending { it.value }
                  .map { NamedMetric(it.key, it.value) }
                val categoryMetrics = cases.filter { it.categoryName.isNotBlank() }
                  .groupingBy { it.categoryName }.eachCount().entries
                  .sortedByDescending { it.value }
                  .map { NamedMetric(it.key, it.value) }
                if (statusMetrics.isNotEmpty()) {
                  item {
                    Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                      BarBreakdownCard("Your Cases by Status", statusMetrics, MaterialTheme.colorScheme.primary, ::formatStatusLabel)
                    }
                  }
                }
                if (categoryMetrics.isNotEmpty()) {
                  item {
                    Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                      BarBreakdownCard("Your Cases by Category", categoryMetrics, StatusPurpleFg)
                    }
                  }
                }
              }

              if (drafts.isNotEmpty()) {
                item {
                  Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                    SectionHeader("OFFLINE QUEUE", "Saved Drafts (${drafts.size})")
                  }
                }
                items(drafts, key = { "draft_${it.id}" }) { draft ->
                  val draftShape = RoundedCornerShape(18.dp)
                  Card(
                    shape = draftShape,
                    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                    border = appCardBorder(accent = StatusAmberFg),
                    modifier = Modifier
                      .padding(horizontal = 16.dp)
                      .fillMaxWidth()
                      .appCardShadow(elevation = 6.dp, shape = draftShape),
                  ) {
                    Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                      Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                        Box(
                          modifier = Modifier.size(38.dp).clip(RoundedCornerShape(12.dp)).background(StatusAmberFg.copy(alpha = 0.14f)),
                          contentAlignment = Alignment.Center,
                        ) {
                          Icon(Icons.Default.Drafts, contentDescription = null, tint = StatusAmberFg, modifier = Modifier.size(20.dp))
                        }
                        Column(modifier = Modifier.weight(1f)) {
                          Text(draft.title.ifBlank { "Untitled draft" }, style = MaterialTheme.typography.titleSmall)
                          Text(
                            "${draft.categoryName.ifBlank { "Grievance" }} · ${draft.jurisdictionName.ifBlank { "District" }}",
                            style = MaterialTheme.typography.bodySmall,
                            color = MaterialTheme.colorScheme.onSurfaceVariant,
                          )
                        }
                        IconButton(onClick = { onDeleteDraft(draft.id) }) {
                          Icon(Icons.Default.DeleteOutline, contentDescription = "Delete draft")
                        }
                      }
                      Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        OutlinedButton(onClick = { onResumeDraft(draft) }, shape = RoundedCornerShape(10.dp), modifier = Modifier.weight(1f)) {
                          Text("Edit Draft")
                        }
                        if (isOnline && draft.jurisdictionId.isNotBlank() && draft.categoryId.isNotBlank() && draft.priorityId.isNotBlank()) {
                          Button(
                            onClick = { onSubmitDraftNow(draft) },
                            enabled = !busy,
                            shape = RoundedCornerShape(10.dp),
                            modifier = Modifier.weight(1f),
                          ) {
                            Icon(Icons.AutoMirrored.Filled.Send, contentDescription = null, modifier = Modifier.size(16.dp))
                            Spacer(Modifier.width(4.dp))
                            Text("Send Now")
                          }
                        }
                      }
                    }
                  }
                }
              }

              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  SectionHeader("YOUR SERVICE DESK", "Recent Grievances", actionLabel = "View all", onAction = onViewAllCases)
                }
              }
              val recentList = cases.ifEmpty { dashboard.recent }.take(5)
              if (recentList.isEmpty()) {
                item {
                  Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                    EmptyStateCard(
                      title = "No grievances filed yet",
                      message = "Tap 'File Grievance' above to register a concern with the department.",
                      actionLabel = "Submit Now",
                      onAction = onSubmitClick,
                    )
                  }
                }
              } else {
                items(recentList, key = { it.id }) { item ->
                  Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                    CaseSummaryCard(item = item, showOfficerMeta = false, onClick = { onOpenCase(item.id) })
                  }
                }
              }
            } else {
              item {
                val officerShape = RoundedCornerShape(20.dp)
                Card(
                  modifier = Modifier
                    .padding(horizontal = 16.dp)
                    .fillMaxWidth()
                    .appCardShadow(elevation = 6.dp, shape = officerShape)
                    .clickable(onClick = onOfficerSignIn)
                    .testTag("quick_officer_login_btn"),
                  shape = officerShape,
                  colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                  border = appCardBorder(accent = MaterialTheme.colorScheme.secondary),
                ) {
                  Row(
                    modifier = Modifier.padding(16.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp),
                  ) {
                    Box(
                      modifier = Modifier.size(46.dp).clip(RoundedCornerShape(14.dp)).background(MaterialTheme.colorScheme.secondaryContainer),
                      contentAlignment = Alignment.Center,
                    ) {
                      Icon(Icons.Default.Badge, contentDescription = null, tint = MaterialTheme.colorScheme.secondary)
                    }
                    Column(modifier = Modifier.weight(1f)) {
                      Text("Department Officer Portal", style = MaterialTheme.typography.titleMedium, color = MaterialTheme.colorScheme.onSurface)
                      Text(
                        "Access work queues, hearings, notices, file custody & MIS analytics",
                        style = MaterialTheme.typography.bodySmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                      )
                    }
                    Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, contentDescription = null, tint = MaterialTheme.colorScheme.secondary)
                  }
                }
              }
              item {
                Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                  CommissionHelplineCard()
                }
              }
            }
          }

          1 -> {
            // PORTAL & NOTICES TAB (matches PublicHomePage.tsx)
            item {
              val welcomeShape = RoundedCornerShape(20.dp)
              Card(
                modifier = Modifier.padding(horizontal = 16.dp).fillMaxWidth().appCardShadow(elevation = 6.dp, shape = welcomeShape),
                shape = welcomeShape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(MaterialTheme.colorScheme.primary),
              ) {
                Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                  Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                    Box(
                      modifier = Modifier.size(44.dp).clip(RoundedCornerShape(14.dp)).background(MaterialTheme.colorScheme.primaryContainer),
                      contentAlignment = Alignment.Center,
                    ) {
                      Icon(Icons.Default.AccountBalance, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                    }
                    Column {
                      Text("WELCOME TO THE COMMISSION PORTAL", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary, fontWeight = FontWeight.Bold)
                      Text("SC/ST Grievance Redressal System", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                    }
                  }
                  Text(
                    "An integrated citizen-centric digital platform enabling online grievance registration, real-time SLA tracking, commission hearing notifications, and transparent redressal orders across all districts.",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                  )
                }
              }
            }

            item {
              Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                SectionHeader("PUBLIC UPDATES", "Latest Notices & Announcements")
              }
            }

            item {
              val noticesShape = RoundedCornerShape(20.dp)
              Card(
                modifier = Modifier.padding(horizontal = 16.dp).fillMaxWidth().appCardShadow(elevation = 6.dp, shape = noticesShape),
                shape = noticesShape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                  PortalNoticeRow("Online Grievance Filing 24×7", "Citizens can register complaints with photo/PDF evidence directly via mobile OTP or walk-in helpdesk.")
                  HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.35f))
                  PortalNoticeRow("Instant Reference & SLA Tracking", "Every registered grievance receives a unique UPGR reference number with automatic SLA escalation monitoring.")
                  HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.35f))
                  PortalNoticeRow("Hearing & Order Transparency", "Scheduled commission hearings and final disposal orders linked to your grievance appear directly in your case details.")
                }
              }
            }

            item {
              Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                SectionHeader("PORTAL HIGHLIGHTS", "Service Commitments")
              }
            }

            item {
              LazyRow(
                contentPadding = PaddingValues(horizontal = 16.dp, vertical = 4.dp),
                horizontalArrangement = Arrangement.spacedBy(12.dp),
              ) {
                item { SpotlightKpiCard("Districts", "75", "Statewide coverage", Icons.Default.LocationOn, StatusBlueFg) }
                item { SpotlightKpiCard("Access", "24×7", "Online & offline cache", Icons.Default.Schedule, StatusGreenFg) }
                item { SpotlightKpiCard("Tracking", "100%", "Audit timeline trail", Icons.Default.VerifiedUser, StatusPurpleFg) }
              }
            }

            item {
              Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                CommissionHelplineCard()
              }
            }
          }

          else -> {
            // HOW IT WORKS TAB
            item {
              Box(modifier = Modifier.padding(horizontal = 16.dp)) {
                SectionHeader("STEP-BY-STEP PROCESS", "How Redressal Works", actionLabel = "Full Help", onAction = onOpenHelp)
              }
            }
            item {
              val stepsShape = RoundedCornerShape(20.dp)
              Card(
                modifier = Modifier.padding(horizontal = 16.dp).fillMaxWidth().appCardShadow(elevation = 6.dp, shape = stepsShape),
                shape = stepsShape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(14.dp)) {
                  StepRow("01", "Register & Submit", "Sign in with mobile OTP, pick your district, category, priority, and attach supporting photos or PDFs.")
                  StepRow("02", "Automatic Routing & SLA", "Your grievance is routed to the responsible district/state office with strict SLA timelines.")
                  StepRow("03", "Updates, Remarks & Hearings", "Follow public remarks, evidence uploads, and scheduled commission hearings in real time.")
                  StepRow("04", "Resolution & Reopen Option", "Review the final resolution order, acknowledge closure, or request reopening if unsatisfied.")
                }
              }
            }
            item {
              val infoShape = RoundedCornerShape(20.dp)
              Card(
                modifier = Modifier.padding(horizontal = 16.dp).fillMaxWidth().appCardShadow(elevation = 6.dp, shape = infoShape),
                shape = infoShape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
              ) {
                Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                  Text("Before Submitting", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                  Text("• Keep your 10-digit mobile number handy for OTP verification and SMS alerts.", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  Text("• Prepare clear facts (minimum 20 characters) along with incident date and location.", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  Text("• Supporting photos or PDF documents can be up to 10 MB each (up to 5 files).", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.35f))
                  Text("What You Can See", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                  Text("• Current status, responsible office, SLA due date, public remarks, attachments, hearings, and final orders — even while offline.", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                    Button(onClick = { if (user != null) onSubmitClick() else onCitizenSignIn() }, modifier = Modifier.weight(1f)) { Text("File Grievance") }
                    OutlinedButton(onClick = onTrackClick, modifier = Modifier.weight(1f)) { Text("Track Status") }
                  }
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

@Composable
private fun PortalNoticeRow(title: String, body: String) {
  Row(horizontalArrangement = Arrangement.spacedBy(10.dp), verticalAlignment = Alignment.Top) {
    Icon(Icons.Default.Campaign, contentDescription = null, tint = MaterialTheme.colorScheme.primary, modifier = Modifier.size(20.dp))
    Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
      Text(title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold)
      Text(body, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    }
  }
}

@Composable
private fun CommissionHelplineCard() {
  val shape = RoundedCornerShape(20.dp)
  Card(
    modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
    shape = shape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
      Text("Commission Helpline & Office", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
      Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        Icon(Icons.Default.LocationOn, contentDescription = null, tint = MaterialTheme.colorScheme.primary, modifier = Modifier.size(18.dp))
        Text("10th Floor, Indira Bhawan, Ashok Marg, Lucknow - 226001", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
      }
      Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        Icon(Icons.Default.Call, contentDescription = null, tint = StatusGreenFg, modifier = Modifier.size(18.dp))
        Text("Helpline: 0522-2287231 (Mon–Fri, 10:00 AM – 5:00 PM)", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
      }
      Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        Icon(Icons.Default.Email, contentDescription = null, tint = StatusBlueFg, modifier = Modifier.size(18.dp))
        Text("Email: upscstcom@gmail.com", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
      }
    }
  }
}

@Composable
private fun MobileQuickServiceTile(
  label: String,
  icon: ImageVector,
  tint: Color,
  onClick: () -> Unit,
) {
  val tileShape = RoundedCornerShape(20.dp)
  Card(
    modifier = Modifier
      .width(88.dp)
      .appCardShadow(elevation = 6.dp, shape = tileShape)
      .clickable(onClick = onClick),
    shape = tileShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(accent = tint),
  ) {
    Column(
      modifier = Modifier
        .fillMaxWidth()
        .padding(vertical = 12.dp, horizontal = 6.dp),
      horizontalAlignment = Alignment.CenterHorizontally,
      verticalArrangement = Arrangement.spacedBy(8.dp),
    ) {
      Box(
        modifier = Modifier
          .size(44.dp)
          .clip(RoundedCornerShape(14.dp))
          .background(tint.copy(alpha = 0.14f)),
        contentAlignment = Alignment.Center,
      ) {
        Icon(icon, contentDescription = label, tint = tint, modifier = Modifier.size(23.dp))
      }
      Text(
        text = label,
        style = MaterialTheme.typography.labelMedium,
        fontWeight = FontWeight.SemiBold,
        color = MaterialTheme.colorScheme.onSurface,
        maxLines = 1,
        overflow = TextOverflow.Ellipsis,
      )
    }
  }
}

@Composable
private fun StepRow(number: String, title: String, desc: String) {
  Row(horizontalArrangement = Arrangement.spacedBy(12.dp), verticalAlignment = Alignment.Top) {
    Surface(color = MaterialTheme.colorScheme.primaryContainer, shape = RoundedCornerShape(10.dp)) {
      Text(
        text = number,
        style = MaterialTheme.typography.labelLarge,
        color = MaterialTheme.colorScheme.onPrimaryContainer,
        modifier = Modifier.padding(horizontal = 10.dp, vertical = 6.dp),
      )
    }
    Column(modifier = Modifier.weight(1f)) {
      Text(title, style = MaterialTheme.typography.titleSmall)
      Text(desc, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    }
  }
}

@Composable
fun TrackGrievanceScreen(
  busy: Boolean,
  onTrack: (referenceNo: String, mobile: String) -> Unit,
) {
  var refNo by remember { mutableStateOf("") }
  var mobile by remember { mutableStateOf("") }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("track_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(14.dp),
  ) {
    item {
      val cardShape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = cardShape),
        shape = cardShape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
          Text("Public Grievance Tracker", style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.Bold)
          Text(
            "Enter the reference number and the 10-digit mobile number used during submission. Previously tracked cases remain viewable offline.",
            style = MaterialTheme.typography.bodyMedium,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
          )
          OutlinedTextField(
            value = refNo,
            onValueChange = { refNo = it },
            label = { Text("Reference Number *") },
            placeholder = { Text("e.g. UPGR-2026-000123") },
            singleLine = true,
            shape = RoundedCornerShape(14.dp),
            modifier = Modifier.fillMaxWidth().testTag("track_ref_input"),
          )
          OutlinedTextField(
            value = mobile,
            onValueChange = { if (it.length <= 10) mobile = it.filter(Char::isDigit) },
            label = { Text("10-Digit Mobile Number *") },
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
            singleLine = true,
            shape = RoundedCornerShape(14.dp),
            modifier = Modifier.fillMaxWidth().testTag("track_mobile_input"),
          )
          Button(
            onClick = { onTrack(refNo.trim(), mobile.trim()) },
            enabled = !busy && refNo.trim().length >= 4 && mobile.length == 10,
            shape = RoundedCornerShape(14.dp),
            modifier = Modifier.fillMaxWidth().height(50.dp).testTag("track_submit_btn"),
          ) {
            Icon(Icons.Default.Search, contentDescription = null)
            Spacer(Modifier.width(8.dp))
            Text(if (busy) "Searching…" else "Find Grievance")
          }
        }
      }
    }
    item { CommissionHelplineCard() }
  }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun CitizenCasesScreen(
  cases: List<CaseSummary>,
  busy: Boolean,
  onSearch: (String) -> Unit,
  onRefresh: () -> Unit,
  onOpenCase: (String) -> Unit,
  onSubmitNew: () -> Unit,
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var selectedTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 3)) }
  LaunchedEffect(initialTab, tabNavTick) { selectedTab = initialTab.coerceIn(0, 3) }
  var query by remember { mutableStateOf("") }
  var selectedCategory by remember { mutableStateOf("") }
  var selectedPriority by remember { mutableStateOf("") }
  var selectedDistrict by remember { mutableStateOf("") }
  var selectedSort by remember { mutableStateOf("newest") }

  val allCount = cases.size
  val activeCount = remember(cases) { cases.count { it.status !in listOf("RESOLVED", "CLOSED", "REJECTED") } }
  val resolvedCount = remember(cases) { cases.count { it.status == "RESOLVED" } }
  val closedCount = remember(cases) { cases.count { it.status in listOf("CLOSED", "REJECTED") } }

  val tabs = remember(allCount, activeCount, resolvedCount, closedCount) {
    listOf(
      AppTopTabItem("all", "All", allCount),
      AppTopTabItem("active", "Active", activeCount),
      AppTopTabItem("resolved", "Resolved", resolvedCount),
      AppTopTabItem("closed", "Closed", closedCount),
    )
  }

  val categories = remember(cases) { cases.map { it.categoryName }.filter { it.isNotBlank() }.distinct().sorted() }
  val priorities = remember(cases) { cases.map { it.priorityName }.filter { it.isNotBlank() }.distinct().sorted() }
  val districts = remember(cases) { cases.map { it.jurisdictionName }.filter { it.isNotBlank() }.distinct().sorted() }

  val activeFilterCount = listOf(selectedCategory, selectedPriority, selectedDistrict).count { it.isNotBlank() }

  val filtered = remember(cases, selectedTab, query, selectedCategory, selectedPriority, selectedDistrict, selectedSort) {
    val base = cases.filter { c ->
      val matchTab = when (selectedTab) {
        1 -> c.status !in listOf("RESOLVED", "CLOSED", "REJECTED")
        2 -> c.status == "RESOLVED"
        3 -> c.status in listOf("CLOSED", "REJECTED")
        else -> true
      }
      val matchQuery = query.isBlank() ||
        c.referenceNo.contains(query, true) ||
        c.title.contains(query, true) ||
        c.categoryName.contains(query, true) ||
        c.jurisdictionName.contains(query, true)
      val matchCat = selectedCategory.isBlank() || c.categoryName == selectedCategory
      val matchPri = selectedPriority.isBlank() || c.priorityName == selectedPriority
      val matchDist = selectedDistrict.isBlank() || c.jurisdictionName == selectedDistrict
      matchTab && matchQuery && matchCat && matchPri && matchDist
    }
    when (selectedSort) {
      "oldest" -> base.sortedBy { it.createdAt.orEmpty() }
      "sla" -> base.sortedBy { it.slaDueAt ?: "9999" }
      "ref" -> base.sortedBy { it.referenceNo }
      else -> base.sortedByDescending { it.createdAt.orEmpty() }
    }
  }

  Column(modifier = Modifier.fillMaxSize()) {
    AppTopTabBar(
      tabs = tabs,
      selectedIndex = selectedTab,
      onSelect = { selectedTab = it },
      testTagPrefix = "citizen_cases_tab",
    )

    PullToRefreshBox(
      isRefreshing = busy,
      onRefresh = onRefresh,
      modifier = Modifier.weight(1f).fillMaxWidth(),
    ) {
      LazyColumn(
        modifier = Modifier.fillMaxSize().testTag("citizen_cases_list"),
        contentPadding = PaddingValues(start = 16.dp, end = 16.dp, top = 12.dp, bottom = 84.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
      ) {
        item {
          CollapsibleSearchFilterSortBar(
            summaryText = "${filtered.size} grievance${if (filtered.size == 1) "" else "s"}",
            searchQuery = query,
            onSearchQueryChange = { query = it },
            searchPlaceholder = "Search reference, title, district…",
            onSearchSubmit = { onSearch(query) },
            activeFilterCount = activeFilterCount,
            sortOptions = listOf(
              "newest" to "Newest",
              "oldest" to "Oldest",
              "sla" to "SLA Due",
              "ref" to "Reference A–Z",
            ),
            selectedSort = selectedSort,
            defaultSort = "newest",
            onSelectSort = { selectedSort = it },
            onResetAll = {
              query = ""
              selectedCategory = ""
              selectedPriority = ""
              selectedDistrict = ""
              selectedSort = "newest"
              onSearch("")
            },
            testTagPrefix = "citizen_cases",
            trailingExtra = {
              IconButton(onClick = onRefresh, modifier = Modifier.testTag("citizen_cases_refresh")) {
                Icon(Icons.Default.Refresh, contentDescription = "Refresh grievances")
              }
            },
            filterContent = {
              if (categories.isNotEmpty()) {
                Text("CATEGORY", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  FilterChip(selected = selectedCategory.isBlank(), onClick = { selectedCategory = "" }, label = { Text("All") })
                  categories.forEach { cat ->
                    FilterChip(selected = selectedCategory == cat, onClick = { selectedCategory = if (selectedCategory == cat) "" else cat }, label = { Text(cat) })
                  }
                }
              }
              if (priorities.isNotEmpty()) {
                Text("PRIORITY", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  FilterChip(selected = selectedPriority.isBlank(), onClick = { selectedPriority = "" }, label = { Text("All") })
                  priorities.forEach { p ->
                    FilterChip(selected = selectedPriority == p, onClick = { selectedPriority = if (selectedPriority == p) "" else p }, label = { Text(p) })
                  }
                }
              }
              if (districts.isNotEmpty()) {
                Text("DISTRICT", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  FilterChip(selected = selectedDistrict.isBlank(), onClick = { selectedDistrict = "" }, label = { Text("All") })
                  districts.forEach { d ->
                    FilterChip(selected = selectedDistrict == d, onClick = { selectedDistrict = if (selectedDistrict == d) "" else d }, label = { Text(d) })
                  }
                }
              }
              if (categories.isEmpty() && priorities.isEmpty() && districts.isEmpty()) {
                Text("Filter chips will appear once your grievances are loaded.", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
              }
            },
          )
        }
        if (filtered.isEmpty() && !busy) {
          item {
            EmptyStateCard(
              title = "No matching grievances",
              message = "Your submitted grievances will appear here and stay cached for offline viewing.",
              actionLabel = "Submit Grievance",
              onAction = onSubmitNew,
            )
          }
        } else {
          items(filtered, key = { it.id }) { item ->
            CaseSummaryCard(item = item, showOfficerMeta = false, onClick = { onOpenCase(item.id) })
          }
        }
      }
    }
  }
}

@Composable
fun SubmitGrievanceScreen(
  user: UserProfile?,
  lookups: AppLookups,
  initialDraft: OfflineDraftModel?,
  isOnline: Boolean,
  busy: Boolean,
  onSubmit: (
    name: String, mobile: String, email: String, address: String,
    jurId: String, catId: String, priId: String,
    title: String, desc: String, incidentDate: String, location: String,
    attachments: List<SelectedFile>, draftId: Long?,
  ) -> Unit,
  onSaveDraft: (OfflineDraftModel) -> Unit,
  onMessage: (String) -> Unit,
) {
  val context = LocalContext.current
  var fullName by remember(initialDraft, user) { mutableStateOf(initialDraft?.requesterName ?: user?.fullName.orEmpty()) }
  val mobile = remember(initialDraft, user) { initialDraft?.requesterMobile ?: user?.mobile.orEmpty() }
  var email by remember(initialDraft, user) { mutableStateOf(initialDraft?.requesterEmail ?: user?.email.orEmpty()) }
  var address by remember(initialDraft, user) { mutableStateOf(initialDraft?.requesterAddress ?: user?.address.orEmpty()) }

  val districts = remember(lookups) {
    lookups.jurisdictions.filter { it.unitType == "DISTRICT" || it.unitType.isNullOrBlank() }
  }
  var jurisdictionId by remember(initialDraft, user) { mutableStateOf(initialDraft?.jurisdictionId ?: user?.districtId.orEmpty()) }
  var jurisdictionName by remember(initialDraft, lookups) {
    mutableStateOf(
      initialDraft?.jurisdictionName?.ifBlank { null }
        ?: lookups.jurisdictions.firstOrNull { it.id == jurisdictionId }?.name.orEmpty()
    )
  }
  var categoryId by remember(initialDraft) { mutableStateOf(initialDraft?.categoryId.orEmpty()) }
  var categoryName by remember(initialDraft, lookups) {
    mutableStateOf(
      initialDraft?.categoryName?.ifBlank { null }
        ?: lookups.categories.firstOrNull { it.id == categoryId }?.name.orEmpty()
    )
  }
  var priorityId by remember(initialDraft) { mutableStateOf(initialDraft?.priorityId.orEmpty()) }
  var priorityName by remember(initialDraft, lookups) {
    mutableStateOf(
      initialDraft?.priorityName?.ifBlank { null }
        ?: lookups.priorities.firstOrNull { it.id == priorityId }?.name.orEmpty()
    )
  }

  var title by remember(initialDraft) { mutableStateOf(initialDraft?.title.orEmpty()) }
  var incidentDate by remember(initialDraft) { mutableStateOf(initialDraft?.incidentDate.orEmpty()) }
  var location by remember(initialDraft) { mutableStateOf(initialDraft?.location.orEmpty()) }
  var description by remember(initialDraft) { mutableStateOf(initialDraft?.description.orEmpty()) }
  var attachments by remember { mutableStateOf<List<SelectedFile>>(emptyList()) }

  // Mandatory 3 citizen declarations matching SubmitGrievancePage.tsx
  var declTruthful by remember { mutableStateOf(false) }
  var declNoCourtPending by remember { mutableStateOf(false) }
  var declConsent by remember { mutableStateOf(false) }
  val allDeclared = declTruthful && declNoCourtPending && declConsent

  val photoPicker = rememberLauncherForActivityResult(ActivityResultContracts.PickMultipleVisualMedia(5)) { uris ->
    val loaded = uris.mapNotNull { uri ->
      readUriToSelectedFile(context, uri).onFailure { onMessage(it.message ?: "File error") }.getOrNull()
    }
    attachments = (attachments + loaded).take(5)
  }

  val docPicker = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
    if (uri != null) {
      readUriToSelectedFile(context, uri)
        .onSuccess { attachments = (attachments + it).take(5) }
        .onFailure { onMessage(it.message ?: "File error") }
    }
  }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("submit_grievance_form"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(14.dp),
  ) {
    item {
      val s1Shape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = s1Shape),
        shape = s1Shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("1. Citizen Details", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
          OutlinedTextField(value = fullName, onValueChange = { fullName = it }, label = { Text("Full Name *") }, singleLine = true, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = mobile, onValueChange = {}, enabled = false, label = { Text("Verified Mobile *") }, singleLine = true, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Email (optional)") }, singleLine = true, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = address, onValueChange = { address = it }, label = { Text("Residential Address (optional)") }, maxLines = 2, modifier = Modifier.fillMaxWidth())
        }
      }
    }

    item {
      val s2Shape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = s2Shape),
        shape = s2Shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("2. Routing & Priority", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
          DropdownPickerField(
            label = "District *",
            selectedLabel = jurisdictionName,
            items = districts,
            itemLabel = { it.name },
            onSelect = { jurisdictionId = it.id; jurisdictionName = it.name },
          )
          DropdownPickerField(
            label = "Service Category *",
            selectedLabel = categoryName,
            items = lookups.categories,
            itemLabel = { "${"— ".repeat((it.level - 1).coerceAtLeast(0))}${it.name}" },
            onSelect = { categoryId = it.id; categoryName = it.name },
          )
          DropdownPickerField(
            label = "Priority *",
            selectedLabel = priorityName,
            items = lookups.priorities,
            itemLabel = { if (it.slaHours != null) "${it.name} · ${it.slaHours}h SLA" else it.name },
            onSelect = { priorityId = it.id; priorityName = it.name },
          )
        }
      }
    }

    item {
      val s3Shape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = s3Shape),
        shape = s3Shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("3. Grievance Details", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
          OutlinedTextField(
            value = title,
            onValueChange = { title = it },
            label = { Text("Short Title * (min 5 chars)") },
            placeholder = { Text("e.g. Damaged water pipeline near main road") },
            singleLine = true,
            modifier = Modifier.fillMaxWidth().testTag("submit_title_input"),
          )
          OutlinedTextField(
            value = incidentDate,
            onValueChange = { incidentDate = it },
            label = { Text("Incident Date (optional, YYYY-MM-DD)") },
            placeholder = { Text("2026-12-01") },
            singleLine = true,
            modifier = Modifier.fillMaxWidth(),
          )
          OutlinedTextField(
            value = location,
            onValueChange = { location = it },
            label = { Text("Location / Landmark (optional)") },
            singleLine = true,
            modifier = Modifier.fillMaxWidth(),
          )
          OutlinedTextField(
            value = description,
            onValueChange = { if (it.length <= 5000) description = it },
            label = { Text("Detailed Description * (min 20 chars)") },
            minLines = 4,
            maxLines = 8,
            supportingText = { Text("${description.length}/5000 · minimum 20 characters") },
            modifier = Modifier.fillMaxWidth().testTag("submit_desc_input"),
          )
        }
      }
    }

    item {
      val s4Shape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = s4Shape),
        shape = s4Shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Text("4. Supporting Photos or PDF (Optional)", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
          Text(
            "Up to 10 MB per file. Files are scanned before being attached to your case.",
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
          )
          Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
            OutlinedButton(
              onClick = { photoPicker.launch(PickVisualMediaRequest(ActivityResultContracts.PickVisualMedia.ImageOnly)) },
              modifier = Modifier.weight(1f).testTag("submit_pick_photo_btn"),
            ) {
              Icon(Icons.Default.PhotoLibrary, contentDescription = null, modifier = Modifier.size(18.dp))
              Spacer(Modifier.width(6.dp))
              Text("Photos")
            }
            OutlinedButton(
              onClick = { docPicker.launch(arrayOf("application/pdf", "image/*")) },
              modifier = Modifier.weight(1f).testTag("submit_pick_pdf_btn"),
            ) {
              Icon(Icons.Default.AttachFile, contentDescription = null, modifier = Modifier.size(18.dp))
              Spacer(Modifier.width(6.dp))
              Text("PDF / File")
            }
          }
          attachments.forEach { file ->
            Surface(color = MaterialTheme.colorScheme.surfaceVariant, shape = RoundedCornerShape(10.dp)) {
              Row(
                modifier = Modifier.fillMaxWidth().padding(horizontal = 12.dp, vertical = 8.dp),
                verticalAlignment = Alignment.CenterVertically,
              ) {
                Icon(Icons.Default.Description, contentDescription = null, modifier = Modifier.size(18.dp))
                Spacer(Modifier.width(8.dp))
                Text(file.name, style = MaterialTheme.typography.bodySmall, modifier = Modifier.weight(1f))
                IconButton(onClick = { attachments = attachments - file }, modifier = Modifier.size(28.dp)) {
                  Icon(Icons.Default.Close, contentDescription = "Remove attachment", modifier = Modifier.size(16.dp))
                }
              }
            }
          }
        }
      }
    }

    // Section 5: 3 Mandatory Declarations
    item {
      val s5Shape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = s5Shape),
        shape = s5Shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(if (allDeclared) StatusGreenFg else null),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Text("5. Mandatory Citizen Declarations *", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
          DeclarationRow(
            checked = declTruthful,
            onCheckedChange = { declTruthful = it },
            text = "I declare that all facts and documents submitted in this grievance are true and correct to the best of my knowledge.",
            tag = "decl_truthful",
          )
          DeclarationRow(
            checked = declNoCourtPending,
            onCheckedChange = { declNoCourtPending = it },
            text = "I confirm that this grievance is not currently pending or adjudicated before any court of law or tribunal.",
            tag = "decl_no_court",
          )
          DeclarationRow(
            checked = declConsent,
            onCheckedChange = { declConsent = it },
            text = "I consent to official verification, department routing, and status notifications on my registered mobile/email.",
            tag = "decl_consent",
          )
        }
      }
    }

    item {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Button(
          onClick = {
            if (!allDeclared) {
              onMessage("Please accept all three mandatory citizen declarations before submitting.")
              return@Button
            }
            if (jurisdictionId.isBlank() || categoryId.isBlank() || priorityId.isBlank() || title.trim().length < 5 || description.trim().length < 20) {
              onMessage("Select district, category, priority, title (5+ chars), and description (20+ chars).")
              return@Button
            }
            onSubmit(
              fullName, mobile, email, address, jurisdictionId, categoryId, priorityId,
              title, description, incidentDate, location, attachments, initialDraft?.id,
            )
          },
          enabled = !busy && isOnline && allDeclared,
          shape = RoundedCornerShape(14.dp),
          modifier = Modifier.fillMaxWidth().height(52.dp).testTag("submit_grievance_btn"),
        ) {
          Icon(Icons.Default.CloudUpload, contentDescription = null)
          Spacer(Modifier.width(8.dp))
          Text(if (busy) "Submitting…" else if (!isOnline) "Offline — Save Draft Below" else if (!allDeclared) "Accept Declarations to Submit" else "Submit Grievance")
        }

        OutlinedButton(
          onClick = {
            onSaveDraft(
              OfflineDraftModel(
                id = initialDraft?.id ?: 0L,
                requesterName = fullName,
                requesterMobile = mobile,
                requesterEmail = email,
                requesterAddress = address,
                jurisdictionId = jurisdictionId,
                jurisdictionName = jurisdictionName,
                categoryId = categoryId,
                categoryName = categoryName,
                priorityId = priorityId,
                priorityName = priorityName,
                title = title,
                description = description,
                incidentDate = incidentDate,
                location = location,
              )
            )
          },
          enabled = !busy,
          shape = RoundedCornerShape(14.dp),
          modifier = Modifier.fillMaxWidth().height(48.dp).testTag("save_draft_btn"),
        ) {
          Icon(Icons.Default.Save, contentDescription = null)
          Spacer(Modifier.width(8.dp))
          Text("Save Offline Draft")
        }
      }
    }
  }
}

@Composable
private fun DeclarationRow(
  checked: Boolean,
  onCheckedChange: (Boolean) -> Unit,
  text: String,
  tag: String,
) {
  Row(
    modifier = Modifier
      .fillMaxWidth()
      .clip(RoundedCornerShape(10.dp))
      .clickable { onCheckedChange(!checked) }
      .padding(vertical = 4.dp)
      .testTag(tag),
    verticalAlignment = Alignment.Top,
    horizontalArrangement = Arrangement.spacedBy(8.dp),
  ) {
    Checkbox(checked = checked, onCheckedChange = onCheckedChange)
    Text(
      text = text,
      style = MaterialTheme.typography.bodySmall,
      color = MaterialTheme.colorScheme.onSurface,
      modifier = Modifier.padding(top = 10.dp),
    )
  }
}

@Composable
fun CitizenHelpScreen(
  onTrackClick: () -> Unit,
  onSubmitClick: () -> Unit,
  initialTab: Int = 0,
  tabNavTick: Int = 0,
) {
  var selectedTab by remember { mutableIntStateOf(initialTab.coerceIn(0, 2)) }
  LaunchedEffect(initialTab, tabNavTick) { selectedTab = initialTab.coerceIn(0, 2) }
  val tabs = remember {
    listOf(
      AppTopTabItem("faq", "FAQ"),
      AppTopTabItem("process", "How It Works"),
      AppTopTabItem("helpline", "Helpline & Office"),
    )
  }

  val faqs = remember {
    listOf(
      "How do I register a grievance?" to "Sign in using your 10-digit mobile OTP, tap File Grievance, select your district, category, and priority, enter at least 20 characters describing the issue, accept the declarations, and submit.",
      "Can I track my grievance without signing in?" to "Yes. Open the Track screen and enter your unique UPGR reference number along with the 10-digit mobile number used during filing.",
      "What supporting documents can I attach?" to "You can attach up to 5 photos or PDF documents (up to 10 MB per file). Additional evidence can also be uploaded later from Case Details while the case is active.",
      "How does SLA and automatic escalation work?" to "Each priority level carries a fixed SLA resolution window. If a grievance approaches or exceeds its SLA deadline, the system flags it and escalates it to senior supervisory officers.",
      "Can I reopen a resolved or closed grievance?" to "Yes. If you are not satisfied with the resolution, sign in and tap Reopen on your grievance detail screen with a brief reason (minimum 10 characters) within the permitted reopen window.",
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("citizen_help_screen")) {
    AppTopTabBar(
      tabs = tabs,
      selectedIndex = selectedTab,
      onSelect = { selectedTab = it },
      testTagPrefix = "citizen_help_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      when (selectedTab) {
        0 -> {
          items(faqs.indices.toList()) { idx ->
            val (q, a) = faqs[idx]
            var expanded by remember { mutableStateOf(idx == 0) }
            val shape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier
                .fillMaxWidth()
                .appCardShadow(elevation = 5.dp, shape = shape)
                .clickable { expanded = !expanded },
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(if (expanded) MaterialTheme.colorScheme.primary else null),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Row(
                  modifier = Modifier.fillMaxWidth(),
                  horizontalArrangement = Arrangement.SpaceBetween,
                  verticalAlignment = Alignment.CenterVertically,
                ) {
                  Text(q, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.Bold, modifier = Modifier.weight(1f))
                  Icon(
                    imageVector = if (expanded) Icons.Default.ExpandLess else Icons.Default.ExpandMore,
                    contentDescription = "Toggle answer",
                    tint = MaterialTheme.colorScheme.primary,
                  )
                }
                AnimatedVisibility(visible = expanded) {
                  Text(a, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
          }
        }

        1 -> {
          item {
            val shape = RoundedCornerShape(20.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(14.dp)) {
                Text("Grievance Lifecycle", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                StepRow("01", "Register with Mobile OTP", "Quick OTP verification keeps your case history secure and synced.")
                StepRow("02", "District & Category Routing", "Assigned automatically to the concerned jurisdiction and officer.")
                StepRow("03", "Offline Access & Drafts", "Previously loaded cases remain readable offline; save drafts anytime and send once reconnected.")
                StepRow("04", "Hearings, Orders & Disposal", "Receive transparent remarks, hearing dates, and final disposal summaries.")
              }
            }
          }
        }

        else -> {
          item { CommissionHelplineCard() }
          item {
            val shape = RoundedCornerShape(20.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Text("Quick Citizen Actions", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
                  Button(onClick = onTrackClick, modifier = Modifier.weight(1f)) { Text("Track Case") }
                  OutlinedButton(onClick = onSubmitClick, modifier = Modifier.weight(1f)) { Text("File New") }
                }
              }
            }
          }
        }
      }
    }
  }
}
