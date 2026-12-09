package com.example.ui.screens

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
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
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.HelpOutline
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.automirrored.filled.Send
import androidx.compose.material.icons.filled.AttachFile
import androidx.compose.material.icons.filled.Badge
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.CloudUpload
import androidx.compose.material.icons.filled.DeleteOutline
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.Drafts
import androidx.compose.material.icons.filled.FolderOpen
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
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.FilterChip
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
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
import com.example.data.model.OfflineDraftModel
import com.example.data.model.PublicDashboardModel
import com.example.data.model.SelectedFile
import com.example.data.model.UserProfile
import com.example.ui.components.CaseSummaryCard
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
) {
  PullToRefreshBox(
    isRefreshing = busy,
    onRefresh = onRefresh,
    modifier = Modifier.fillMaxSize(),
  ) {
    LazyColumn(
      modifier = Modifier.fillMaxSize().testTag("citizen_home_list"),
      contentPadding = PaddingValues(vertical = 14.dp),
      verticalArrangement = Arrangement.spacedBy(16.dp),
    ) {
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
        // Horizontally Scrollable Citizen KPI Spotlight Deck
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
        val recentList = cases.ifEmpty { dashboard.recent }.take(4)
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
            SectionHeader("HOW IT WORKS", "Three Simple Steps", actionLabel = "Help guide", onAction = onOpenHelp)
          }
        }
        item {
          val stepsShape = RoundedCornerShape(20.dp)
          Card(
            modifier = Modifier
              .padding(horizontal = 16.dp)
              .fillMaxWidth()
              .appCardShadow(elevation = 6.dp, shape = stepsShape),
            shape = stepsShape,
            colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
            border = appCardBorder(),
          ) {
            Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(14.dp)) {
              StepRow("01", "Share your concern", "Select district, category, and attach optional photos or PDF evidence.")
              StepRow("02", "Automatic routing", "Your case is routed to the responsible officer with clear SLA timelines.")
              StepRow("03", "Follow & verify", "Track public timeline updates, hearings, orders, or reopen if needed.")
            }
          }
        }
      }

      item { Spacer(Modifier.height(72.dp)) }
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
          Text("Public Grievance Tracker", style = MaterialTheme.typography.titleLarge)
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
            modifier = Modifier.fillMaxWidth().testTag("track_ref_input"),
          )
          OutlinedTextField(
            value = mobile,
            onValueChange = { if (it.length <= 10) mobile = it.filter(Char::isDigit) },
            label = { Text("10-Digit Mobile Number *") },
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
            singleLine = true,
            modifier = Modifier.fillMaxWidth().testTag("track_mobile_input"),
          )
          Button(
            onClick = { onTrack(refNo.trim(), mobile.trim()) },
            enabled = !busy && refNo.trim().length >= 4 && mobile.length == 10,
            modifier = Modifier.fillMaxWidth().height(50.dp).testTag("track_submit_btn"),
          ) {
            Icon(Icons.Default.Search, contentDescription = null)
            Spacer(Modifier.width(8.dp))
            Text(if (busy) "Searching…" else "Find Grievance")
          }
        }
      }
    }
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
) {
  var query by remember { mutableStateOf("") }
  var filter by remember { mutableStateOf("all") }

  val filtered = remember(cases, query, filter) {
    cases.filter { c ->
      val matchFilter = when (filter) {
        "active" -> c.status !in listOf("RESOLVED", "CLOSED", "REJECTED")
        "closed" -> c.status in listOf("RESOLVED", "CLOSED", "REJECTED")
        else -> true
      }
      val matchQuery = query.isBlank() || c.referenceNo.contains(query, true) || c.title.contains(query, true)
      matchFilter && matchQuery
    }
  }

  PullToRefreshBox(
    isRefreshing = busy,
    onRefresh = onRefresh,
    modifier = Modifier.fillMaxSize(),
  ) {
    LazyColumn(
      modifier = Modifier.fillMaxSize().testTag("citizen_cases_list"),
      contentPadding = PaddingValues(start = 16.dp, end = 16.dp, top = 16.dp, bottom = 84.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      item {
        val searchCardShape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = searchCardShape),
          shape = searchCardShape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              OutlinedTextField(
                value = query,
                onValueChange = { query = it; onSearch(it) },
                placeholder = { Text("Search reference or title") },
                leadingIcon = { Icon(Icons.Default.Search, contentDescription = null) },
                singleLine = true,
                shape = RoundedCornerShape(14.dp),
                modifier = Modifier.weight(1f).testTag("citizen_cases_search"),
              )
              IconButton(onClick = onRefresh, modifier = Modifier.testTag("citizen_cases_refresh")) {
                Icon(Icons.Default.Refresh, contentDescription = "Refresh grievances")
              }
            }
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
              FilterChip(selected = filter == "all", onClick = { filter = "all" }, label = { Text("All (${cases.size})") })
              FilterChip(selected = filter == "active", onClick = { filter = "active" }, label = { Text("Active") })
              FilterChip(selected = filter == "closed", onClick = { filter = "closed" }, label = { Text("Resolved / Closed") })
            }
          }
        }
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
          Text("1. Citizen Details", style = MaterialTheme.typography.titleMedium)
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
          Text("2. Routing & Priority", style = MaterialTheme.typography.titleMedium)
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
          Text("3. Grievance Details", style = MaterialTheme.typography.titleMedium)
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
          Text("4. Supporting Photos or PDF (Optional)", style = MaterialTheme.typography.titleMedium)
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

    item {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Button(
          onClick = {
            if (jurisdictionId.isBlank() || categoryId.isBlank() || priorityId.isBlank() || title.trim().length < 5 || description.trim().length < 20) {
              onMessage("Select district, category, priority, title (5+ chars), and description (20+ chars).")
              return@Button
            }
            onSubmit(
              fullName, mobile, email, address, jurisdictionId, categoryId, priorityId,
              title, description, incidentDate, location, attachments, initialDraft?.id,
            )
          },
          enabled = !busy && isOnline,
          modifier = Modifier.fillMaxWidth().height(52.dp).testTag("submit_grievance_btn"),
        ) {
          Icon(Icons.Default.CloudUpload, contentDescription = null)
          Spacer(Modifier.width(8.dp))
          Text(if (busy) "Submitting…" else if (isOnline) "Submit Grievance" else "Offline — Save Draft Below")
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
fun CitizenHelpScreen(
  onTrackClick: () -> Unit,
  onSubmitClick: () -> Unit,
) {
  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("citizen_help_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(14.dp),
  ) {
    item {
      val helpShape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = helpShape),
        shape = helpShape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
          Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
            Icon(Icons.AutoMirrored.Filled.HelpOutline, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
            Text("Citizen Help & Guide", style = MaterialTheme.typography.titleLarge)
          }
          HelpItem("Filing a Grievance", "Sign in with your 10-digit mobile OTP, select your district, category, and priority, and describe your concern in at least 20 characters.")
          HelpItem("Offline Support", "All previously loaded cases, timelines, notifications, and lookups are saved locally. You can draft a grievance offline and submit it once reconnected.")
          HelpItem("Tracking Without Login", "Use your UPGR reference number and submission mobile number anytime on the Track Grievance screen.")
          HelpItem("Reopening Closed Cases", "If you are unsatisfied with a resolution, you may reopen a resolved or closed grievance within the configured reopen window.")
          Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
            Button(onClick = onTrackClick, modifier = Modifier.weight(1f)) { Text("Track Case") }
            OutlinedButton(onClick = onSubmitClick, modifier = Modifier.weight(1f)) { Text("File New") }
          }
        }
      }
    }
  }
}

@Composable
private fun HelpItem(title: String, body: String) {
  Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
    Text(title, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
    Text(body, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
  }
}
