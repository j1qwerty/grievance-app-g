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
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.EmptyStateCard
import com.example.ui.components.ServerConfigDialog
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
  var channel by remember { mutableStateOf<String?>(null) }
  val filtered = remember(notifications, channel) {
    if (channel == null) notifications else notifications.filter { it.channel.equals(channel, ignoreCase = true) }
  }

  PullToRefreshBox(
    isRefreshing = busy,
    onRefresh = { onFilterChannel(channel) },
    modifier = Modifier.fillMaxSize(),
  ) {
    LazyColumn(
      modifier = Modifier.fillMaxSize().testTag("notifications_screen"),
      contentPadding = PaddingValues(16.dp),
      verticalArrangement = Arrangement.spacedBy(10.dp),
    ) {
    item {
      Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically,
      ) {
        Column {
          Text("ALERTS & UPDATES", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
          Text("Notifications ($unreadCount unread)", style = MaterialTheme.typography.headlineSmall)
        }
        if (unreadCount > 0) {
          TextButton(onClick = onMarkAllRead, modifier = Modifier.testTag("mark_all_read_btn")) {
            Icon(Icons.Default.DoneAll, contentDescription = null, modifier = Modifier.size(16.dp))
            Spacer(Modifier.width(4.dp))
            Text("Mark all")
          }
        }
      }
    }

    item {
      Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        listOf(null to "All", "IN_APP" to "In-App", "EMAIL" to "Email", "SMS" to "SMS").forEach { (key, label) ->
          FilterChip(
            selected = channel == key,
            onClick = {
              channel = key
              onFilterChannel(key)
            },
            label = { Text(label) },
          )
        }
      }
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
              Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                Text(n.title, style = MaterialTheme.typography.titleSmall, modifier = Modifier.weight(1f))
                Text(n.channel, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
              }
              Text(n.message, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurface)
              Text(formatShortDate(n.createdAt), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
          }
        }
      }
    }

    item { Spacer(Modifier.height(24.dp)) }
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
  var showServerDialog by remember { mutableStateOf(false) }
  var showEditCitizen by remember { mutableStateOf(false) }
  var showVerifyEmail by remember { mutableStateOf(false) }
  var showEditOfficer by remember { mutableStateOf(false) }
  var showChangePassword by remember { mutableStateOf(false) }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("profile_screen"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(14.dp),
  ) {
    // Account Header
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

              Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                OutlinedButton(onClick = { showEditOfficer = true }, modifier = Modifier.weight(1f).testTag("edit_officer_profile_btn")) {
                  Icon(Icons.Default.Edit, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(4.dp))
                  Text("Edit Profile")
                }
                OutlinedButton(onClick = { showChangePassword = true }, modifier = Modifier.weight(1f).testTag("change_password_btn")) {
                  Icon(Icons.Default.Lock, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(4.dp))
                  Text("Password")
                }
              }
            }
          }
        }
      }
    }

    // Appearance & Theme Card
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
            Text("Appearance & Theme", style = MaterialTheme.typography.titleMedium)
          }
          Text(
            "Light mode is enabled by default. Switch anytime to Dark mode or match your device setting.",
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

    // Offline Storage & Sync Card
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
            Text("Offline Storage & Sync", style = MaterialTheme.typography.titleMedium)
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

    // Server Connection Card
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
            Text("API Server Connection", style = MaterialTheme.typography.titleMedium)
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

    item { Spacer(Modifier.height(24.dp)) }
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
