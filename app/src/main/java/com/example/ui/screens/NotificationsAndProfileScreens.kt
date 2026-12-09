package com.example.ui.screens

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
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Login
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.filled.BrightnessAuto
import androidx.compose.material.icons.filled.CloudDone
import androidx.compose.material.icons.filled.CloudOff
import androidx.compose.material.icons.filled.DarkMode
import androidx.compose.material.icons.filled.Dns
import androidx.compose.material.icons.filled.DoneAll
import androidx.compose.material.icons.filled.Edit
import androidx.compose.material.icons.filled.LightMode
import androidx.compose.material.icons.filled.Lock
import androidx.compose.material.icons.filled.MarkEmailRead
import androidx.compose.material.icons.filled.Palette
import androidx.compose.material.icons.filled.Person
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Security
import androidx.compose.material.icons.filled.VerifiedUser
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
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
import androidx.compose.material3.TextButton
import androidx.compose.material3.pulltorefresh.PullToRefreshBox
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import com.example.data.local.SessionPreferences
import com.example.data.model.ActorType
import com.example.data.model.AppLookups
import com.example.data.model.NotificationModel
import com.example.data.model.SessionState
import com.example.data.model.formatShortDate
import com.example.data.model.formatStatusLabel
import com.example.ui.components.AppTopTabBar
import com.example.ui.components.AppTopTabItem
import com.example.ui.components.CollapsibleSearchFilterSortBar
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.ServerConfigDialog
import com.example.ui.components.StatusPill
import com.example.ui.components.adaptiveToneColors
import com.example.ui.components.appCardBorder
import com.example.ui.components.appCardShadow
import com.example.ui.theme.StatusGreenFg
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale
import kotlinx.coroutines.launch

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun NotificationsScreen(
  notifications: List<NotificationModel>,
  unreadCount: Int,
  busy: Boolean,
  onFilterChannel: (String?) -> Unit,
  onClickNotification: (id: String, grievanceId: String?) -> Unit,
  onMarkAllRead: () -> Unit,
) {
  var activeTab by remember { mutableIntStateOf(0) }
  var searchQuery by remember { mutableStateOf("") }
  var deliveryFilter by remember { mutableStateOf<String?>(null) }
  var sortBy by remember { mutableStateOf("newest") }

  val inAppCount = remember(notifications) { notifications.count { it.channel.equals("IN_APP", true) } }
  val emailCount = remember(notifications) { notifications.count { it.channel.equals("EMAIL", true) } }
  val smsCount = remember(notifications) { notifications.count { it.channel.equals("SMS", true) } }

  val topTabs = remember(notifications.size, unreadCount, inAppCount, emailCount, smsCount) {
    listOf(
      AppTopTabItem("all", "All", notifications.size),
      AppTopTabItem("unread", "Unread", unreadCount),
      AppTopTabItem("in_app", "In-App", inAppCount),
      AppTopTabItem("email", "Email", emailCount),
      AppTopTabItem("sms", "SMS", smsCount),
    )
  }

  val activeChannel = when (activeTab) {
    2 -> "IN_APP"
    3 -> "EMAIL"
    4 -> "SMS"
    else -> null
  }

  val filtered = remember(notifications, activeTab, searchQuery, deliveryFilter, sortBy) {
    val q = searchQuery.trim().lowercase()
    val list = notifications.filter { n ->
      val matchTab = when (activeTab) {
        1 -> n.isUnread
        2 -> n.channel.equals("IN_APP", true)
        3 -> n.channel.equals("EMAIL", true)
        4 -> n.channel.equals("SMS", true)
        else -> true
      }
      val matchDelivery = deliveryFilter == null || n.deliveryStatus.equals(deliveryFilter, true)
      val matchQ = q.isEmpty() ||
        n.title.lowercase().contains(q) ||
        n.message.lowercase().contains(q) ||
        n.eventCode.lowercase().contains(q)
      matchTab && matchDelivery && matchQ
    }
    when (sortBy) {
      "oldest" -> list.sortedBy { it.createdAt ?: "" }
      "unread" -> list.sortedWith(compareByDescending<NotificationModel> { it.isUnread }.thenByDescending { it.createdAt ?: "" })
      else -> list.sortedByDescending { it.createdAt ?: "" }
    }
  }

  Column(modifier = Modifier.fillMaxSize().testTag("notifications_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { idx ->
        activeTab = idx
        val ch = when (idx) {
          2 -> "IN_APP"
          3 -> "EMAIL"
          4 -> "SMS"
          else -> null
        }
        onFilterChannel(ch)
      },
      testTagPrefix = "notifications_tab",
    )

    PullToRefreshBox(
      isRefreshing = busy,
      onRefresh = { onFilterChannel(activeChannel) },
      modifier = Modifier.weight(1f).fillMaxWidth(),
    ) {
      LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(10.dp),
      ) {
        item {
          CollapsibleSearchFilterSortBar(
            summaryText = "${filtered.size} alerts · $unreadCount unread",
            searchQuery = searchQuery,
            onSearchQueryChange = { searchQuery = it },
            searchPlaceholder = "Search notifications…",
            activeFilterCount = if (deliveryFilter != null) 1 else 0,
            sortOptions = listOf(
              "newest" to "Newest First",
              "oldest" to "Oldest First",
              "unread" to "Unread First",
            ),
            selectedSort = sortBy,
            defaultSort = "newest",
            onSelectSort = { sortBy = it },
            onResetAll = {
              searchQuery = ""
              deliveryFilter = null
              sortBy = "newest"
            },
            testTagPrefix = "notifications",
            trailingExtra = if (unreadCount > 0) {
              {
                IconButton(onClick = onMarkAllRead, modifier = Modifier.testTag("mark_all_read_btn")) {
                  Icon(Icons.Default.DoneAll, contentDescription = "Mark all read", tint = MaterialTheme.colorScheme.primary)
                }
              }
            } else null,
            filterContent = {
              Text("Delivery Status", style = MaterialTheme.typography.labelMedium)
              Row(modifier = Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                FilterChip(selected = deliveryFilter == null, onClick = { deliveryFilter = null }, label = { Text("All") })
                listOf("SENT", "DELIVERED", "READ", "FAILED").forEach { st ->
                  FilterChip(
                    selected = deliveryFilter == st,
                    onClick = { deliveryFilter = if (deliveryFilter == st) null else st },
                    label = { Text(formatStatusLabel(st)) },
                  )
                }
              }
            },
          )
        }

        if (filtered.isEmpty()) {
          item {
            EmptyStateCard(
              title = "You're all caught up",
              message = "Status changes, officer responses, and hearing reminders will appear here.",
            )
          }
        } else {
          items(filtered, key = { it.id }) { n ->
            val (blueBg, blueFg) = adaptiveToneColors("blue")
            val cardShape = RoundedCornerShape(18.dp)
            Card(
              modifier = Modifier
                .fillMaxWidth()
                .appCardShadow(elevation = 5.dp, shape = cardShape)
                .clickable { onClickNotification(n.id, n.grievanceId) }
                .testTag("notification_${n.id}"),
              shape = cardShape,
              colors = CardDefaults.cardColors(
                containerColor = if (n.isUnread) blueBg else MaterialTheme.colorScheme.surface,
              ),
              border = if (n.isUnread) appCardBorder(accent = blueFg) else appCardBorder(),
            ) {
              Row(
                modifier = Modifier.padding(14.dp),
                horizontalArrangement = Arrangement.spacedBy(12.dp),
                verticalAlignment = Alignment.Top,
              ) {
                Box(
                  modifier = Modifier
                    .padding(top = 6.dp)
                    .size(9.dp)
                    .clip(CircleShape)
                    .background(if (n.isUnread) blueFg else MaterialTheme.colorScheme.outline.copy(alpha = 0.5f)),
                )
                Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(n.title, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.SemiBold, modifier = Modifier.weight(1f))
                    Text(formatStatusLabel(n.channel), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                  }
                  Text(n.message, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurface)
                  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Text(formatShortDate(n.createdAt), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    StatusPill(n.deliveryStatus)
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
}

@Composable
fun ProfileScreen(
  session: SessionState?,
  lookups: AppLookups,
  isOnline: Boolean,
  themeMode: String,
  baseUrl: String,
  lastSyncedAt: Long,
  cachedCaseCount: Int,
  cachedPayloadCount: Int,
  busy: Boolean,
  onSelectTheme: (String) -> Unit,
  onOpenAuth: (Boolean) -> Unit,
  onSyncNow: () -> Unit,
  onSaveServerUrl: (String) -> Unit,
  onUpdateCitizenProfile: (fullName: String, email: String, address: String, gender: String?, dob: String?, districtId: String?) -> Unit,
  onRequestEmailVerification: suspend (String) -> Result<String?>,
  onVerifyEmail: (String, String) -> Unit,
  onUpdateOfficerProfile: (fullName: String, email: String, phone: String) -> Unit,
  onChangeOfficerPassword: (current: String, next: String) -> Unit,
  onLogout: () -> Unit,
) {
  var activeTab by remember { mutableIntStateOf(0) }
  var showServerDialog by remember { mutableStateOf(false) }
  var showEditCitizen by remember { mutableStateOf(false) }
  var showVerifyEmail by remember { mutableStateOf(false) }
  var showEditOfficer by remember { mutableStateOf(false) }
  var showChangePassword by remember { mutableStateOf(false) }

  val topTabs = remember {
    listOf(
      AppTopTabItem("account", "Account"),
      AppTopTabItem("security", "Security"),
      AppTopTabItem("appearance", "Appearance"),
      AppTopTabItem("offline", "Offline & Server"),
    )
  }

  Column(modifier = Modifier.fillMaxSize().testTag("profile_screen")) {
    AppTopTabBar(
      tabs = topTabs,
      selectedIndex = activeTab,
      onSelect = { activeTab = it },
      testTagPrefix = "profile_tab",
    )

    LazyColumn(
      modifier = Modifier.weight(1f).fillMaxWidth(),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(14.dp),
    ) {
      when (activeTab) {
        0 -> {
          item {
            val shape = RoundedCornerShape(20.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                if (session == null) {
                  Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    Box(
                      modifier = Modifier.size(52.dp).clip(CircleShape).background(MaterialTheme.colorScheme.primaryContainer),
                      contentAlignment = Alignment.Center,
                    ) {
                      Icon(Icons.Default.Person, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                    }
                    Column(modifier = Modifier.weight(1f)) {
                      Text("Guest Mode", style = MaterialTheme.typography.titleLarge)
                      Text("Sign in as a Citizen (Mobile OTP) or Officer to sync your account.", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                  }
                  Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    Button(onClick = { onOpenAuth(false) }, modifier = Modifier.weight(1f).testTag("profile_citizen_signin")) {
                      Icon(Icons.AutoMirrored.Filled.Login, contentDescription = null, modifier = Modifier.size(16.dp))
                      Spacer(Modifier.width(4.dp))
                      Text("Citizen Sign In")
                    }
                    OutlinedButton(onClick = { onOpenAuth(true) }, modifier = Modifier.weight(1f).testTag("profile_officer_signin")) {
                      Text("Officer Sign In")
                    }
                  }
                } else {
                  Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    Box(
                      modifier = Modifier.size(54.dp).clip(CircleShape).background(MaterialTheme.colorScheme.primaryContainer),
                      contentAlignment = Alignment.Center,
                    ) {
                      Icon(Icons.Default.VerifiedUser, contentDescription = null, tint = MaterialTheme.colorScheme.primary, modifier = Modifier.size(28.dp))
                    }
                    Column(modifier = Modifier.weight(1f)) {
                      Text(session.user.fullName, style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.Bold)
                      Text(
                        text = if (session.actorType == ActorType.INTERNAL) {
                          listOfNotNull(session.user.designationName, session.user.jurisdictionName).joinToString(" · ").ifBlank { "Officer Account" }
                        } else {
                          session.user.mobile ?: "Citizen Account"
                        },
                        style = MaterialTheme.typography.bodySmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                      )
                    }
                  }

                  HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))

                  if (session.actorType == ActorType.PUBLIC) {
                    ProfileRow("Mobile", session.user.mobile ?: "—")
                    ProfileRow("Email", session.user.email ?: "Not added")
                    ProfileRow("Email Status", if (!session.user.emailVerifiedAt.isNullOrBlank()) "Verified" else "Unverified")
                    ProfileRow("Gender", session.user.gender ?: "—")
                    ProfileRow("Date of Birth", session.user.dateOfBirth ?: "—")
                    ProfileRow("District", session.user.districtName ?: "—")
                    ProfileRow("Address", session.user.address ?: "—")

                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                      OutlinedButton(onClick = { showEditCitizen = true }, modifier = Modifier.weight(1f).testTag("edit_citizen_profile_btn")) {
                        Icon(Icons.Default.Edit, contentDescription = null, modifier = Modifier.size(16.dp))
                        Spacer(Modifier.width(4.dp))
                        Text("Edit Profile")
                      }
                      if (!session.user.email.isNullOrBlank() && session.user.emailVerifiedAt.isNullOrBlank()) {
                        Button(onClick = { showVerifyEmail = true }, modifier = Modifier.weight(1f).testTag("verify_email_btn")) {
                          Icon(Icons.Default.MarkEmailRead, contentDescription = null, modifier = Modifier.size(16.dp))
                          Spacer(Modifier.width(4.dp))
                          Text("Verify Email")
                        }
                      }
                    }
                  } else {
                    ProfileRow("Username", session.user.username ?: "—")
                    ProfileRow("Email", session.user.email ?: "—")
                    ProfileRow("Phone", session.user.phone ?: "—")
                    ProfileRow("Jurisdiction", session.user.jurisdictionName ?: "—")
                    ProfileRow("Designation", session.user.designationName ?: "—")
                    ProfileRow("Roles", session.roles.joinToString(", ").ifBlank { "Officer" })

                    OutlinedButton(onClick = { showEditOfficer = true }, modifier = Modifier.fillMaxWidth().testTag("edit_officer_profile_btn")) {
                      Icon(Icons.Default.Edit, contentDescription = null, modifier = Modifier.size(16.dp))
                      Spacer(Modifier.width(6.dp))
                      Text("Edit Officer Profile")
                    }
                  }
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
              Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  Icon(Icons.Default.Security, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                  Text("Account Security", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                }
                if (session == null) {
                  Text(
                    "You are currently browsing in Guest Mode. Sign in to manage verification and password security.",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                  )
                  Button(onClick = { onOpenAuth(false) }, modifier = Modifier.fillMaxWidth()) {
                    Text("Sign In")
                  }
                } else if (session.actorType == ActorType.PUBLIC) {
                  ProfileRow("Login Method", "Mobile OTP")
                  ProfileRow("Verified Mobile", session.user.mobile ?: "—")
                  ProfileRow("Email Verification", if (!session.user.emailVerifiedAt.isNullOrBlank()) "Verified" else "Pending")
                  if (!session.user.email.isNullOrBlank() && session.user.emailVerifiedAt.isNullOrBlank()) {
                    Button(onClick = { showVerifyEmail = true }, modifier = Modifier.fillMaxWidth()) {
                      Icon(Icons.Default.MarkEmailRead, contentDescription = null, modifier = Modifier.size(18.dp))
                      Spacer(Modifier.width(6.dp))
                      Text("Verify Email via OTP")
                    }
                  }
                } else {
                  ProfileRow("Username", session.user.username ?: "—")
                  ProfileRow("Assigned Permissions", "${session.permissions.size} active grants")
                  Button(onClick = { showChangePassword = true }, modifier = Modifier.fillMaxWidth().testTag("change_password_btn")) {
                    Icon(Icons.Default.Lock, contentDescription = null, modifier = Modifier.size(18.dp))
                    Spacer(Modifier.width(6.dp))
                    Text("Change Password")
                  }
                }
              }
            }
          }

          if (session != null) {
            item {
              OutlinedButton(
                onClick = onLogout,
                colors = ButtonDefaults.outlinedButtonColors(contentColor = MaterialTheme.colorScheme.error),
                border = BorderStroke(1.dp, MaterialTheme.colorScheme.error.copy(alpha = 0.4f)),
                shape = RoundedCornerShape(14.dp),
                modifier = Modifier.fillMaxWidth().height(50.dp).testTag("profile_logout_btn"),
              ) {
                Icon(Icons.AutoMirrored.Filled.Logout, contentDescription = null, modifier = Modifier.size(18.dp))
                Spacer(Modifier.width(6.dp))
                Text("Sign Out")
              }
            }
          }
        }

        2 -> {
          item {
            val shape = RoundedCornerShape(20.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  Icon(Icons.Default.Palette, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                  Text("Appearance & Theme", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                }
                Text(
                  "Light mode is enabled by default with elevated cards on a soft slate backdrop. Switch anytime to Dark mode or follow your system theme.",
                  style = MaterialTheme.typography.bodySmall,
                  color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                  FilterChip(
                    selected = themeMode == SessionPreferences.THEME_LIGHT,
                    onClick = { onSelectTheme(SessionPreferences.THEME_LIGHT) },
                    label = { Text("Light") },
                    leadingIcon = { Icon(Icons.Default.LightMode, contentDescription = null, modifier = Modifier.size(16.dp)) },
                    modifier = Modifier.weight(1f).testTag("theme_light_chip"),
                  )
                  FilterChip(
                    selected = themeMode == SessionPreferences.THEME_DARK,
                    onClick = { onSelectTheme(SessionPreferences.THEME_DARK) },
                    label = { Text("Dark") },
                    leadingIcon = { Icon(Icons.Default.DarkMode, contentDescription = null, modifier = Modifier.size(16.dp)) },
                    modifier = Modifier.weight(1f).testTag("theme_dark_chip"),
                  )
                  FilterChip(
                    selected = themeMode == SessionPreferences.THEME_SYSTEM,
                    onClick = { onSelectTheme(SessionPreferences.THEME_SYSTEM) },
                    label = { Text("Auto") },
                    leadingIcon = { Icon(Icons.Default.BrightnessAuto, contentDescription = null, modifier = Modifier.size(16.dp)) },
                    modifier = Modifier.weight(1f).testTag("theme_auto_chip"),
                  )
                }
              }
            }
          }
        }

        3 -> {
          item {
            val shape = RoundedCornerShape(20.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  Icon(
                    imageVector = if (isOnline) Icons.Default.CloudDone else Icons.Default.CloudOff,
                    contentDescription = null,
                    tint = if (isOnline) StatusGreenFg else MaterialTheme.colorScheme.tertiary,
                  )
                  Text("Offline Storage & Sync", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                }
                ProfileRow("Network Status", if (isOnline) "Online" else "Offline (local cache active)")
                ProfileRow("Saved Cases on Device", "$cachedCaseCount")
                ProfileRow("Cached Data Snapshots", "$cachedPayloadCount")
                val lastSyncText = if (lastSyncedAt > 0L) {
                  SimpleDateFormat("dd MMM yyyy, hh:mm a", Locale.getDefault()).format(Date(lastSyncedAt))
                } else "Not synced yet"
                ProfileRow("Last Synced", lastSyncText)

                Button(
                  onClick = onSyncNow,
                  enabled = !busy,
                  shape = RoundedCornerShape(12.dp),
                  modifier = Modifier.fillMaxWidth().testTag("profile_sync_now_btn"),
                ) {
                  Icon(Icons.Default.Refresh, contentDescription = null, modifier = Modifier.size(18.dp))
                  Spacer(Modifier.width(6.dp))
                  Text(if (busy) "Syncing…" else "Sync Now")
                }
              }
            }
          }

          item {
            val shape = RoundedCornerShape(20.dp)
            Card(
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
              shape = shape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
            ) {
              Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                  Icon(Icons.Default.Dns, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                  Text("API Server Connection", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
                }
                Text(baseUrl, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                OutlinedButton(
                  onClick = { showServerDialog = true },
                  shape = RoundedCornerShape(12.dp),
                  modifier = Modifier.fillMaxWidth().testTag("profile_server_config_btn"),
                ) {
                  Text("Change Server URL")
                }
              }
            }
          }
        }
      }

      item { Spacer(Modifier.height(24.dp)) }
    }
  }

  if (showServerDialog) {
    ServerConfigDialog(
      currentUrl = baseUrl,
      onDismiss = { showServerDialog = false },
      onSave = onSaveServerUrl,
    )
  }

  if (showEditCitizen && session != null) {
    var fullName by remember { mutableStateOf(session.user.fullName) }
    var email by remember { mutableStateOf(session.user.email.orEmpty()) }
    var address by remember { mutableStateOf(session.user.address.orEmpty()) }
    var gender by remember { mutableStateOf(session.user.gender.orEmpty()) }
    var dob by remember { mutableStateOf(session.user.dateOfBirth.orEmpty()) }
    var district by remember { mutableStateOf(lookups.jurisdictions.find { it.id == session.user.districtId }) }
    AlertDialog(
      onDismissRequest = { showEditCitizen = false },
      title = { Text("Edit Citizen Profile") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = fullName, onValueChange = { fullName = it }, label = { Text("Full Name *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Email") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = address, onValueChange = { address = it }, label = { Text("Address") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("Gender", gender, listOf("MALE", "FEMALE", "OTHER"), { it }, { gender = it })
          OutlinedTextField(value = dob, onValueChange = { dob = it }, label = { Text("Date of Birth (YYYY-MM-DD)") }, modifier = Modifier.fillMaxWidth())
          DropdownPickerField("District", district?.name.orEmpty(), lookups.jurisdictions, { it.name }, { district = it })
        }
      },
      confirmButton = {
        TextButton(enabled = fullName.isNotBlank(), onClick = {
          showEditCitizen = false
          onUpdateCitizenProfile(fullName.trim(), email.trim(), address.trim(), gender.ifBlank { null }, dob.ifBlank { null }, district?.id)
        }) { Text("Save") }
      },
      dismissButton = { TextButton(onClick = { showEditCitizen = false }) { Text("Cancel") } },
    )
  }

  if (showVerifyEmail && session != null) {
    val scope = rememberCoroutineScope()
    var email by remember { mutableStateOf(session.user.email.orEmpty()) }
    var otp by remember { mutableStateOf("") }
    var otpSent by remember { mutableStateOf(false) }
    var debugOtp by remember { mutableStateOf<String?>(null) }
    AlertDialog(
      onDismissRequest = { showVerifyEmail = false },
      title = { Text("Verify Email Address") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Email") }, modifier = Modifier.fillMaxWidth())
          if (!otpSent) {
            Button(
              onClick = {
                scope.launch {
                  onRequestEmailVerification(email.trim()).onSuccess { dbg ->
                    otpSent = true
                    debugOtp = dbg
                    if (!dbg.isNullOrBlank()) otp = dbg
                  }
                }
              },
              modifier = Modifier.fillMaxWidth(),
            ) { Text("Send Verification OTP") }
          } else {
            if (!debugOtp.isNullOrBlank()) {
              val (greenBg, greenFg) = adaptiveToneColors("green")
              Surface(color = greenBg, shape = RoundedCornerShape(10.dp), modifier = Modifier.fillMaxWidth()) {
                Text("Demo OTP: $debugOtp", color = greenFg, modifier = Modifier.padding(10.dp), style = MaterialTheme.typography.labelMedium)
              }
            }
            OutlinedTextField(value = otp, onValueChange = { otp = it }, label = { Text("Enter OTP") }, modifier = Modifier.fillMaxWidth())
          }
        }
      },
      confirmButton = {
        TextButton(enabled = otpSent && otp.length >= 4, onClick = {
          showVerifyEmail = false
          onVerifyEmail(email.trim(), otp.trim())
        }) { Text("Verify") }
      },
      dismissButton = { TextButton(onClick = { showVerifyEmail = false }) { Text("Cancel") } },
    )
  }

  if (showEditOfficer && session != null) {
    var fullName by remember { mutableStateOf(session.user.fullName) }
    var email by remember { mutableStateOf(session.user.email.orEmpty()) }
    var phone by remember { mutableStateOf(session.user.phone.orEmpty()) }
    AlertDialog(
      onDismissRequest = { showEditOfficer = false },
      title = { Text("Edit Officer Profile") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(value = fullName, onValueChange = { fullName = it }, label = { Text("Full Name *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = email, onValueChange = { email = it }, label = { Text("Email") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = phone, onValueChange = { phone = it }, label = { Text("Phone") }, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(enabled = fullName.isNotBlank(), onClick = {
          showEditOfficer = false
          onUpdateOfficerProfile(fullName.trim(), email.trim(), phone.trim())
        }) { Text("Save") }
      },
      dismissButton = { TextButton(onClick = { showEditOfficer = false }) { Text("Cancel") } },
    )
  }

  if (showChangePassword) {
    var current by remember { mutableStateOf("") }
    var next by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showChangePassword = false },
      title = { Text("Change Officer Password") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          OutlinedTextField(
            value = current,
            onValueChange = { current = it },
            label = { Text("Current Password *") },
            visualTransformation = PasswordVisualTransformation(),
            modifier = Modifier.fillMaxWidth(),
          )
          OutlinedTextField(
            value = next,
            onValueChange = { next = it },
            label = { Text("New Password *") },
            visualTransformation = PasswordVisualTransformation(),
            modifier = Modifier.fillMaxWidth(),
          )
        }
      },
      confirmButton = {
        TextButton(enabled = current.isNotBlank() && next.length >= 6, onClick = {
          showChangePassword = false
          onChangeOfficerPassword(current, next)
        }) { Text("Update Password") }
      },
      dismissButton = { TextButton(onClick = { showChangePassword = false }) { Text("Cancel") } },
    )
  }
}

@Composable
private fun ProfileRow(label: String, value: String) {
  Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
    Text(label, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    Spacer(Modifier.width(12.dp))
    Text(value, style = MaterialTheme.typography.bodySmall, fontWeight = FontWeight.Medium)
  }
}
