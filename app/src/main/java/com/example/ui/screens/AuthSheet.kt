package com.example.ui.screens

import androidx.activity.compose.BackHandler
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.expandVertically
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.shrinkVertically
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.AccountBalance
import androidx.compose.material.icons.filled.AutoAwesome
import androidx.compose.material.icons.filled.Badge
import androidx.compose.material.icons.filled.Check
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Email
import androidx.compose.material.icons.filled.ExpandLess
import androidx.compose.material.icons.filled.ExpandMore
import androidx.compose.material.icons.filled.Key
import androidx.compose.material.icons.filled.Lock
import androidx.compose.material.icons.filled.Person
import androidx.compose.material.icons.filled.PhoneAndroid
import androidx.compose.material.icons.filled.SettingsEthernet
import androidx.compose.material.icons.filled.Shield
import androidx.compose.material.icons.filled.Sms
import androidx.compose.material.icons.filled.VerifiedUser
import androidx.compose.material.icons.filled.Visibility
import androidx.compose.material.icons.filled.VisibilityOff
import androidx.compose.material3.AssistChip
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.unit.dp
import com.example.data.model.AppLookups
import com.example.ui.components.AppTopTabBar
import com.example.ui.components.AppTopTabItem
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.ServerConfigDialog
import com.example.ui.components.adaptiveToneColors
import com.example.ui.components.appCardBorder
import com.example.ui.components.appCardShadow
import com.example.ui.theme.HeroTealEnd
import com.example.ui.theme.HeroTealMid
import com.example.ui.theme.HeroTealStart
import com.example.ui.theme.OfficerNavyEnd
import com.example.ui.theme.OfficerNavyStart
import kotlinx.coroutines.launch

private data class DemoOfficerAccount(
  val label: String,
  val username: String,
  val password: String,
)

private data class DemoOfficerGroup(
  val title: String,
  val jurisdiction: String,
  val accounts: List<DemoOfficerAccount>,
)

private const val DEMO_CITIZEN_PHONE = "9876543210"

private val DEMO_OFFICER_GROUPS = listOf(
  DemoOfficerGroup(
    title = "State Authorities",
    jurisdiction = "Uttar Pradesh (State)",
    accounts = listOf(
      DemoOfficerAccount("State Administrator", "admin", "Admin@12345"),
      DemoOfficerAccount("State Nodal Officer", "state.nodal", "Officer@12345"),
    ),
  ),
  DemoOfficerGroup(
    title = "Lucknow Officers",
    jurisdiction = "Lucknow (District)",
    accounts = listOf(
      DemoOfficerAccount("District Grievance Manager", "lucknow.manager", "Officer@12345"),
      DemoOfficerAccount("Reviewing Officer", "lucknow.reviewer", "Officer@12345"),
      DemoOfficerAccount("Grievance Officer", "lucknow.officer", "Officer@12345"),
      DemoOfficerAccount("Helpdesk Operator", "helpdesk", "Officer@12345"),
      DemoOfficerAccount("View-only Officer", "lucknow.viewer", "Officer@12345"),
      DemoOfficerAccount("Legal Adviser", "lucknow.legal", "Officer@12345"),
    ),
  ),
  DemoOfficerGroup(
    title = "Kanpur Nagar Officers",
    jurisdiction = "Kanpur Nagar (District)",
    accounts = listOf(
      DemoOfficerAccount("District Grievance Manager", "kanpur.manager", "Officer@12345"),
      DemoOfficerAccount("Reviewing Officer", "kanpur.reviewer", "Officer@12345"),
      DemoOfficerAccount("Grievance Officer", "kanpur.officer", "Officer@12345"),
      DemoOfficerAccount("Helpdesk Operator", "kanpur.helpdesk", "Officer@12345"),
      DemoOfficerAccount("View-only Officer", "kanpur.viewer", "Officer@12345"),
    ),
  ),
)

@OptIn(ExperimentalLayoutApi::class)
@Composable
fun AuthFullScreen(
  defaultStaff: Boolean,
  busy: Boolean,
  baseUrl: String,
  lookups: AppLookups,
  onDismiss: () -> Unit,
  onRequestOtp: suspend (String) -> Result<String?>,
  onVerifyOtp: (mobile: String, otp: String, fullName: String?, email: String?, districtId: String?) -> Unit,
  onOfficerLogin: (username: String, password: String) -> Unit,
  onForgotPassword: suspend (String) -> Result<String?>,
  onResetPassword: suspend (String, String, String) -> Result<String>,
  onSaveServerUrl: (String) -> Unit,
) {
  val scope = rememberCoroutineScope()
  var isStaffMode by remember(defaultStaff) { mutableStateOf(defaultStaff) }
  var showForgot by remember { mutableStateOf(false) }
  var showServerDialog by remember { mutableStateOf(false) }

  // Citizen OTP state
  var mobile by remember { mutableStateOf("") }
  var otpSent by remember { mutableStateOf(false) }
  var otpCode by remember { mutableStateOf("") }
  var debugOtp by remember { mutableStateOf<String?>(null) }
  var showCitizenDetails by remember { mutableStateOf(false) }
  var fullName by remember { mutableStateOf("") }
  var email by remember { mutableStateOf("") }
  var selectedDistrictId by remember { mutableStateOf("") }
  var selectedDistrictName by remember { mutableStateOf("") }
  var localBusy by remember { mutableStateOf(false) }
  var localError by remember { mutableStateOf<String?>(null) }

  // Officer login state
  var username by remember { mutableStateOf("") }
  var password by remember { mutableStateOf("") }
  var passwordVisible by remember { mutableStateOf(false) }
  var showDemoAccounts by remember { mutableStateOf(true) }

  // Forgot password state
  var resetIdentifier by remember { mutableStateOf("") }
  var resetOtpSent by remember { mutableStateOf(false) }
  var resetDebugOtp by remember { mutableStateOf<String?>(null) }
  var resetOtp by remember { mutableStateOf("") }
  var newPassword by remember { mutableStateOf("") }
  var newPasswordVisible by remember { mutableStateOf(false) }
  var resetSuccess by remember { mutableStateOf<String?>(null) }

  val districts = remember(lookups) {
    lookups.jurisdictions.filter { it.unitType == "DISTRICT" || it.unitType.isNullOrBlank() }
  }
  val (amberBg, amberFg) = adaptiveToneColors("amber")
  val (greenBg, greenFg) = adaptiveToneColors("green")

  BackHandler {
    when {
      showForgot -> {
        showForgot = false
        localError = null
      }
      otpSent -> {
        otpSent = false
        otpCode = ""
        debugOtp = null
        localError = null
      }
      else -> onDismiss()
    }
  }

  if (showServerDialog) {
    ServerConfigDialog(
      currentUrl = baseUrl,
      onDismiss = { showServerDialog = false },
      onSave = onSaveServerUrl,
    )
  }

  Surface(
    modifier = Modifier
      .fillMaxSize()
      .testTag("auth_full_screen"),
    color = MaterialTheme.colorScheme.background,
  ) {
    Column(
      modifier = Modifier
        .fillMaxSize()
        .imePadding(),
    ) {
      // Full-bleed Branded Gradient Hero Header (respects status bar inset)
      Box(
        modifier = Modifier
          .fillMaxWidth()
          .background(
            Brush.linearGradient(
              colors = if (isStaffMode) {
                listOf(OfficerNavyStart, OfficerNavyEnd)
              } else {
                listOf(HeroTealStart, HeroTealMid, HeroTealEnd)
              },
            )
          )
          .statusBarsPadding()
          .padding(horizontal = 20.dp, vertical = 18.dp),
      ) {
        Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
          Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically,
          ) {
            Row(
              verticalAlignment = Alignment.CenterVertically,
              horizontalArrangement = Arrangement.spacedBy(12.dp),
              modifier = Modifier.weight(1f),
            ) {
              Surface(
                shape = RoundedCornerShape(16.dp),
                color = Color.White.copy(alpha = 0.18f),
                border = BorderStroke(1.dp, Color.White.copy(alpha = 0.28f)),
                modifier = Modifier.size(48.dp),
              ) {
                Box(contentAlignment = Alignment.Center) {
                  Icon(
                    imageVector = if (isStaffMode) Icons.Default.Shield else Icons.Default.AccountBalance,
                    contentDescription = null,
                    tint = Color.White,
                    modifier = Modifier.size(26.dp),
                  )
                }
              }
              Column {
                Text(
                  text = "GRIEVANCE REDRESSAL PORTAL",
                  style = MaterialTheme.typography.labelSmall,
                  color = Color.White.copy(alpha = 0.84f),
                  fontWeight = FontWeight.Bold,
                )
                Text(
                  text = when {
                    showForgot -> "Reset Officer Password"
                    isStaffMode -> "Officer Portal Sign In"
                    otpSent -> "Verify Mobile OTP"
                    else -> "Citizen Sign In"
                  },
                  style = MaterialTheme.typography.headlineSmall,
                  color = Color.White,
                  fontWeight = FontWeight.Bold,
                )
              }
            }
            Row {
              IconButton(
                onClick = { showServerDialog = true },
                modifier = Modifier.testTag("auth_server_config_btn"),
              ) {
                Icon(Icons.Default.SettingsEthernet, contentDescription = "Configure server URL", tint = Color.White)
              }
              IconButton(
                onClick = onDismiss,
                modifier = Modifier.testTag("auth_close_btn"),
              ) {
                Icon(Icons.Default.Close, contentDescription = "Close login", tint = Color.White)
              }
            }
          }

          Text(
            text = when {
              showForgot -> "Verify your username or email with a 6-digit recovery code to set a new password."
              isStaffMode -> "Access assigned grievances, hearings, notices, compliance, and MIS analytics securely."
              otpSent -> "One-time code sent to +91 $mobile. Enter it below to unlock your grievances."
              else -> "File complaints, upload evidence, and track status updates with quick mobile OTP."
            },
            style = MaterialTheme.typography.bodySmall,
            color = Color.White.copy(alpha = 0.92f),
          )
        }
      }

      // Top Tabs: Citizen OTP vs Officer Portal
      if (!showForgot && !otpSent) {
        AppTopTabBar(
          tabs = listOf(
            AppTopTabItem("citizen", "Citizen (OTP)"),
            AppTopTabItem("officer", "Department Officer"),
          ),
          selectedIndex = if (isStaffMode) 1 else 0,
          onSelect = { idx ->
            isStaffMode = idx == 1
            localError = null
          },
          testTagPrefix = "auth_tab",
        )
      }

      // Scrollable Full-Page Body
      Box(
        modifier = Modifier
          .weight(1f)
          .fillMaxWidth(),
        contentAlignment = Alignment.TopCenter,
      ) {
        Column(
          modifier = Modifier
            .fillMaxWidth()
            .widthIn(max = 580.dp)
            .verticalScroll(rememberScrollState())
            .navigationBarsPadding()
            .padding(horizontal = 18.dp, vertical = 18.dp),
          verticalArrangement = Arrangement.spacedBy(14.dp),
        ) {
          // Error banner
          localError?.let { err ->
            Surface(
              color = MaterialTheme.colorScheme.errorContainer,
              shape = RoundedCornerShape(14.dp),
              border = BorderStroke(1.dp, MaterialTheme.colorScheme.error.copy(alpha = 0.35f)),
            ) {
              Text(
                text = err,
                color = MaterialTheme.colorScheme.onErrorContainer,
                style = MaterialTheme.typography.bodySmall,
                modifier = Modifier.fillMaxWidth().padding(12.dp),
              )
            }
          }

          // Reset Success banner
          resetSuccess?.let { msg ->
            Surface(
              color = greenBg,
              shape = RoundedCornerShape(14.dp),
              border = BorderStroke(1.dp, greenFg.copy(alpha = 0.35f)),
            ) {
              Row(
                modifier = Modifier.fillMaxWidth().padding(12.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(8.dp),
              ) {
                Icon(Icons.Default.VerifiedUser, contentDescription = null, tint = greenFg, modifier = Modifier.size(18.dp))
                Text(msg, color = greenFg, style = MaterialTheme.typography.bodySmall, fontWeight = FontWeight.Medium)
              }
            }
          }

          if (showForgot) {
            AuthStepIndicator(
              stepOneLabel = "1. Identify Account",
              stepTwoLabel = "2. Set Password",
              activeStep = if (resetOtpSent) 2 else 1,
            )
            Card(
              shape = RoundedCornerShape(20.dp),
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = RoundedCornerShape(20.dp)),
            ) {
              Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                OutlinedTextField(
                  value = resetIdentifier,
                  onValueChange = { resetIdentifier = it },
                  label = { Text("Officer Username or Email") },
                  leadingIcon = { Icon(Icons.Default.Badge, contentDescription = null) },
                  singleLine = true,
                  shape = RoundedCornerShape(14.dp),
                  modifier = Modifier.fillMaxWidth(),
                )
                if (!resetOtpSent) {
                  Button(
                    onClick = {
                      localError = null
                      localBusy = true
                      scope.launch {
                        onForgotPassword(resetIdentifier)
                          .onSuccess { dbg -> resetDebugOtp = dbg; resetOtpSent = true; localBusy = false }
                          .onFailure { e -> localError = e.message; localBusy = false }
                      }
                    },
                    enabled = !localBusy && resetIdentifier.trim().length >= 2,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth().height(52.dp),
                  ) {
                    if (localBusy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                    else Text("Send 6-Digit Recovery Code", fontWeight = FontWeight.SemiBold)
                  }
                } else {
                  resetDebugOtp?.let { dbg ->
                    Surface(
                      color = amberBg,
                      shape = RoundedCornerShape(12.dp),
                      border = BorderStroke(1.dp, amberFg.copy(alpha = 0.35f)),
                    ) {
                      Row(
                        modifier = Modifier.fillMaxWidth().padding(horizontal = 12.dp, vertical = 8.dp),
                        horizontalArrangement = Arrangement.SpaceBetween,
                        verticalAlignment = Alignment.CenterVertically,
                      ) {
                        Text("Demo Reset Code: $dbg", color = amberFg, style = MaterialTheme.typography.labelLarge, fontWeight = FontWeight.Bold)
                        TextButton(onClick = { resetOtp = dbg }) { Text("Fill", color = amberFg) }
                      }
                    }
                  }
                  OutlinedTextField(
                    value = resetOtp,
                    onValueChange = { if (it.length <= 6) resetOtp = it.filter(Char::isDigit) },
                    label = { Text("6-Digit Reset Code") },
                    leadingIcon = { Icon(Icons.Default.Sms, contentDescription = null) },
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                    singleLine = true,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth(),
                  )
                  OutlinedTextField(
                    value = newPassword,
                    onValueChange = { newPassword = it },
                    label = { Text("New Password (min 10 chars)") },
                    leadingIcon = { Icon(Icons.Default.Lock, contentDescription = null) },
                    trailingIcon = {
                      IconButton(onClick = { newPasswordVisible = !newPasswordVisible }) {
                        Icon(if (newPasswordVisible) Icons.Default.VisibilityOff else Icons.Default.Visibility, contentDescription = "Toggle password visibility")
                      }
                    },
                    visualTransformation = if (newPasswordVisible) VisualTransformation.None else PasswordVisualTransformation(),
                    singleLine = true,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth(),
                  )
                  Button(
                    onClick = {
                      localError = null
                      localBusy = true
                      scope.launch {
                        onResetPassword(resetIdentifier, resetOtp, newPassword)
                          .onSuccess { msg ->
                            resetSuccess = msg
                            localBusy = false
                            resetOtpSent = false
                            showForgot = false
                          }
                          .onFailure { e -> localError = e.message; localBusy = false }
                      }
                    },
                    enabled = !localBusy && resetOtp.length == 6 && newPassword.length >= 10,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth().height(52.dp),
                  ) {
                    if (localBusy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                    else Text("Update Password", fontWeight = FontWeight.SemiBold)
                  }
                }
              }
            }
            TextButton(
              onClick = { showForgot = false; localError = null },
              modifier = Modifier.align(Alignment.CenterHorizontally),
            ) {
              Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = null, modifier = Modifier.size(16.dp))
              Spacer(Modifier.width(6.dp))
              Text("Back to Officer Sign In")
            }
          } else if (!isStaffMode) {
            // CITIZEN OTP FLOW
            AuthStepIndicator(
              stepOneLabel = "1. Mobile Number",
              stepTwoLabel = "2. Verify OTP",
              activeStep = if (otpSent) 2 else 1,
            )
            Card(
              shape = RoundedCornerShape(20.dp),
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = RoundedCornerShape(20.dp)),
            ) {
              Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                if (!otpSent) {
                  OutlinedTextField(
                    value = mobile,
                    onValueChange = { if (it.length <= 10) mobile = it.filter(Char::isDigit) },
                    label = { Text("10-Digit Mobile Number") },
                    prefix = { Text("+91 ", fontWeight = FontWeight.SemiBold, color = MaterialTheme.colorScheme.primary) },
                    leadingIcon = { Icon(Icons.Default.PhoneAndroid, contentDescription = null) },
                    supportingText = { Text("${mobile.length}/10 digits · OTP-based login, no password needed") },
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                    singleLine = true,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth().testTag("citizen_mobile_input"),
                  )
                  Button(
                    onClick = {
                      localError = null
                      localBusy = true
                      scope.launch {
                        onRequestOtp(mobile)
                          .onSuccess { dbg -> debugOtp = dbg; otpSent = true; localBusy = false }
                          .onFailure { e -> localError = e.message; localBusy = false }
                      }
                    },
                    enabled = !localBusy && !busy && mobile.length == 10,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth().height(52.dp).testTag("citizen_request_otp_btn"),
                  ) {
                    if (localBusy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                    else Text("Send Verification OTP", fontWeight = FontWeight.SemiBold)
                  }
                } else {
                  debugOtp?.let { dbg ->
                    Surface(
                      color = amberBg,
                      shape = RoundedCornerShape(12.dp),
                      border = BorderStroke(1.dp, amberFg.copy(alpha = 0.35f)),
                    ) {
                      Row(
                        modifier = Modifier.fillMaxWidth().padding(horizontal = 12.dp, vertical = 8.dp).testTag("demo_otp_banner"),
                        horizontalArrangement = Arrangement.SpaceBetween,
                        verticalAlignment = Alignment.CenterVertically,
                      ) {
                        Column {
                          Text("DEMO OTP AVAILABLE", style = MaterialTheme.typography.labelSmall, color = amberFg)
                          Text(dbg, color = amberFg, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.ExtraBold)
                        }
                        TextButton(onClick = { otpCode = dbg }) {
                          Text("Auto-fill", color = amberFg, fontWeight = FontWeight.Bold)
                        }
                      }
                    }
                  }

                  OutlinedTextField(
                    value = otpCode,
                    onValueChange = { if (it.length <= 6) otpCode = it.filter(Char::isDigit) },
                    label = { Text("6-Digit OTP *") },
                    leadingIcon = { Icon(Icons.Default.Sms, contentDescription = null) },
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                    singleLine = true,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth().testTag("citizen_otp_input"),
                  )

                  // Expandable First-Time Citizen Registration Details
                  Surface(
                    shape = RoundedCornerShape(14.dp),
                    color = MaterialTheme.colorScheme.surfaceVariant.copy(alpha = 0.55f),
                    border = appCardBorder(),
                    modifier = Modifier.fillMaxWidth(),
                  ) {
                    Column {
                      Row(
                        modifier = Modifier
                          .fillMaxWidth()
                          .clickable { showCitizenDetails = !showCitizenDetails }
                          .padding(horizontal = 12.dp, vertical = 10.dp),
                        horizontalArrangement = Arrangement.SpaceBetween,
                        verticalAlignment = Alignment.CenterVertically,
                      ) {
                        Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                          Icon(Icons.Default.Person, contentDescription = null, tint = MaterialTheme.colorScheme.primary, modifier = Modifier.size(18.dp))
                          Column {
                            Text("First-time registration details", style = MaterialTheme.typography.labelLarge, fontWeight = FontWeight.SemiBold)
                            Text("Add full name, email & district if new", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                          }
                        }
                        Icon(
                          imageVector = if (showCitizenDetails) Icons.Default.ExpandLess else Icons.Default.ExpandMore,
                          contentDescription = "Toggle registration details",
                        )
                      }
                      AnimatedVisibility(
                        visible = showCitizenDetails,
                        enter = fadeIn() + expandVertically(),
                        exit = fadeOut() + shrinkVertically(),
                      ) {
                        Column(
                          modifier = Modifier.padding(start = 12.dp, end = 12.dp, bottom = 12.dp),
                          verticalArrangement = Arrangement.spacedBy(10.dp),
                        ) {
                          OutlinedTextField(
                            value = fullName,
                            onValueChange = { fullName = it },
                            label = { Text("Full Name") },
                            leadingIcon = { Icon(Icons.Default.Person, contentDescription = null) },
                            singleLine = true,
                            shape = RoundedCornerShape(12.dp),
                            modifier = Modifier.fillMaxWidth().testTag("citizen_fullname_input"),
                          )
                          OutlinedTextField(
                            value = email,
                            onValueChange = { email = it },
                            label = { Text("Email (optional)") },
                            leadingIcon = { Icon(Icons.Default.Email, contentDescription = null) },
                            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email),
                            singleLine = true,
                            shape = RoundedCornerShape(12.dp),
                            modifier = Modifier.fillMaxWidth(),
                          )
                          if (districts.isNotEmpty()) {
                            DropdownPickerField(
                              label = "District (optional)",
                              selectedLabel = selectedDistrictName,
                              items = districts,
                              itemLabel = { it.name },
                              onSelect = { selectedDistrictId = it.id; selectedDistrictName = it.name },
                            )
                          }
                        }
                      }
                    }
                  }

                  Button(
                    onClick = {
                      onVerifyOtp(
                        mobile,
                        otpCode,
                        fullName.ifBlank { null },
                        email.ifBlank { null },
                        selectedDistrictId.ifBlank { null },
                      )
                    },
                    enabled = !busy && otpCode.length == 6,
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier.fillMaxWidth().height(52.dp).testTag("citizen_verify_otp_btn"),
                  ) {
                    if (busy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                    else Text("Verify & Sign In", fontWeight = FontWeight.SemiBold)
                  }

                  TextButton(
                    onClick = { otpSent = false; otpCode = ""; debugOtp = null; localError = null },
                    modifier = Modifier.align(Alignment.CenterHorizontally),
                  ) { Text("Change mobile number") }
                }
              }
            }

            if (!otpSent) {
              // Demo Citizen Quick-Fill Card
              val demoShape = RoundedCornerShape(18.dp)
              Card(
                shape = demoShape,
                colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
                border = appCardBorder(),
                modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 4.dp, shape = demoShape),
              ) {
                Row(
                  modifier = Modifier
                    .fillMaxWidth()
                    .clickable {
                      mobile = DEMO_CITIZEN_PHONE
                      localError = null
                    }
                    .padding(14.dp)
                    .testTag("demo_citizen_fill_btn"),
                  horizontalArrangement = Arrangement.SpaceBetween,
                  verticalAlignment = Alignment.CenterVertically,
                ) {
                  Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.weight(1f)) {
                    Icon(Icons.Default.AutoAwesome, contentDescription = null, tint = MaterialTheme.colorScheme.primary, modifier = Modifier.size(20.dp))
                    Column {
                      Text("Demo Citizen Quick-Fill", style = MaterialTheme.typography.labelLarge, fontWeight = FontWeight.SemiBold)
                      Text("Phone: $DEMO_CITIZEN_PHONE · OTP-based login", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                  }
                  Surface(
                    shape = RoundedCornerShape(10.dp),
                    color = MaterialTheme.colorScheme.primaryContainer,
                  ) {
                    Text(
                      text = "Use",
                      style = MaterialTheme.typography.labelMedium,
                      color = MaterialTheme.colorScheme.primary,
                      fontWeight = FontWeight.Bold,
                      modifier = Modifier.padding(horizontal = 12.dp, vertical = 6.dp),
                    )
                  }
                }
              }
            }
          } else {
            // OFFICER PORTAL FLOW
            Card(
              shape = RoundedCornerShape(20.dp),
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = RoundedCornerShape(20.dp)),
            ) {
              Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                OutlinedTextField(
                  value = username,
                  onValueChange = { username = it },
                  label = { Text("Officer Username") },
                  leadingIcon = { Icon(Icons.Default.Badge, contentDescription = null) },
                  singleLine = true,
                  shape = RoundedCornerShape(14.dp),
                  modifier = Modifier.fillMaxWidth().testTag("officer_username_input"),
                )
                OutlinedTextField(
                  value = password,
                  onValueChange = { password = it },
                  label = { Text("Password") },
                  leadingIcon = { Icon(Icons.Default.Lock, contentDescription = null) },
                  trailingIcon = {
                    IconButton(onClick = { passwordVisible = !passwordVisible }) {
                      Icon(
                        imageVector = if (passwordVisible) Icons.Default.VisibilityOff else Icons.Default.Visibility,
                        contentDescription = "Toggle password visibility",
                      )
                    }
                  },
                  visualTransformation = if (passwordVisible) VisualTransformation.None else PasswordVisualTransformation(),
                  singleLine = true,
                  shape = RoundedCornerShape(14.dp),
                  modifier = Modifier.fillMaxWidth().testTag("officer_password_input"),
                )
                Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.End) {
                  TextButton(onClick = { showForgot = true; localError = null }) {
                    Icon(Icons.Default.Key, contentDescription = null, modifier = Modifier.size(15.dp))
                    Spacer(Modifier.width(4.dp))
                    Text("Forgot password?")
                  }
                }
                Button(
                  onClick = { onOfficerLogin(username, password) },
                  enabled = !busy && username.trim().length >= 2 && password.length >= 8,
                  shape = RoundedCornerShape(14.dp),
                  colors = ButtonDefaults.buttonColors(containerColor = MaterialTheme.colorScheme.primary),
                  modifier = Modifier.fillMaxWidth().height(52.dp).testTag("officer_login_btn"),
                ) {
                  if (busy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                  else Text("Sign In to Officer Portal", fontWeight = FontWeight.SemiBold)
                }
              }
            }

            // Collapsible Quick Demo Officer Presets
            val demoShape = RoundedCornerShape(18.dp)
            Card(
              shape = demoShape,
              colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
              border = appCardBorder(),
              modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 5.dp, shape = demoShape),
            ) {
              Column {
                Row(
                  modifier = Modifier
                    .fillMaxWidth()
                    .clickable { showDemoAccounts = !showDemoAccounts }
                    .padding(horizontal = 16.dp, vertical = 14.dp),
                  horizontalArrangement = Arrangement.SpaceBetween,
                  verticalAlignment = Alignment.CenterVertically,
                ) {
                  Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                    Icon(Icons.Default.AutoAwesome, contentDescription = null, tint = MaterialTheme.colorScheme.primary, modifier = Modifier.size(20.dp))
                    Column {
                      Text("Demo Authority & Officer Credentials", style = MaterialTheme.typography.labelLarge, fontWeight = FontWeight.SemiBold)
                      Text("Tap any role to auto-fill username & password", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                  }
                  Icon(
                    imageVector = if (showDemoAccounts) Icons.Default.ExpandLess else Icons.Default.ExpandMore,
                    contentDescription = "Toggle demo officer accounts",
                  )
                }
                AnimatedVisibility(
                  visible = showDemoAccounts,
                  enter = fadeIn() + expandVertically(),
                  exit = fadeOut() + shrinkVertically(),
                ) {
                  Column(
                    modifier = Modifier.padding(start = 16.dp, end = 16.dp, bottom = 16.dp),
                    verticalArrangement = Arrangement.spacedBy(12.dp),
                  ) {
                    HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.35f))
                    DEMO_OFFICER_GROUPS.forEach { group ->
                      Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Row(
                          modifier = Modifier.fillMaxWidth(),
                          horizontalArrangement = Arrangement.SpaceBetween,
                          verticalAlignment = Alignment.CenterVertically,
                        ) {
                          Text(
                            text = group.title.uppercase(),
                            style = MaterialTheme.typography.labelSmall,
                            color = MaterialTheme.colorScheme.primary,
                            fontWeight = FontWeight.Bold,
                          )
                          Text(
                            text = group.jurisdiction,
                            style = MaterialTheme.typography.labelSmall,
                            color = MaterialTheme.colorScheme.onSurfaceVariant,
                          )
                        }
                        FlowRow(
                          horizontalArrangement = Arrangement.spacedBy(8.dp),
                          verticalArrangement = Arrangement.spacedBy(6.dp),
                        ) {
                          group.accounts.forEach { acc ->
                            AssistChip(
                              onClick = {
                                username = acc.username
                                password = acc.password
                                localError = null
                              },
                              label = { Text("${acc.label} (${acc.username})", style = MaterialTheme.typography.labelSmall) },
                              modifier = Modifier.testTag("demo_acc_${acc.username}"),
                            )
                          }
                        }
                      }
                    }
                  }
                }
              }
            }
          }

          // Active server indicator footer
          Row(
            modifier = Modifier
              .fillMaxWidth()
              .padding(top = 4.dp),
            horizontalArrangement = Arrangement.Center,
            verticalAlignment = Alignment.CenterVertically,
          ) {
            Text(
              text = "Server: $baseUrl",
              style = MaterialTheme.typography.labelSmall,
              color = MaterialTheme.colorScheme.onSurfaceVariant,
              modifier = Modifier.clickable { showServerDialog = true },
            )
          }

          Spacer(Modifier.height(12.dp))
        }
      }
    }
  }
}

@Composable
private fun AuthStepIndicator(
  stepOneLabel: String,
  stepTwoLabel: String,
  activeStep: Int,
) {
  Row(
    modifier = Modifier.fillMaxWidth(),
    verticalAlignment = Alignment.CenterVertically,
    horizontalArrangement = Arrangement.spacedBy(8.dp),
  ) {
    StepPill(number = 1, label = stepOneLabel, active = activeStep == 1, completed = activeStep > 1, modifier = Modifier.weight(1f))
    Box(
      modifier = Modifier
        .width(20.dp)
        .height(2.dp)
        .background(
          if (activeStep > 1) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.outline.copy(alpha = 0.45f)
        ),
    )
    StepPill(number = 2, label = stepTwoLabel, active = activeStep == 2, completed = false, modifier = Modifier.weight(1f))
  }
}

@Composable
private fun StepPill(
  number: Int,
  label: String,
  active: Boolean,
  completed: Boolean,
  modifier: Modifier = Modifier,
) {
  Surface(
    shape = RoundedCornerShape(12.dp),
    color = if (active || completed) MaterialTheme.colorScheme.primaryContainer.copy(alpha = 0.65f) else MaterialTheme.colorScheme.surface,
    border = appCardBorder(if (active || completed) MaterialTheme.colorScheme.primary else null),
    modifier = modifier,
  ) {
    Row(
      modifier = Modifier.padding(horizontal = 10.dp, vertical = 7.dp),
      verticalAlignment = Alignment.CenterVertically,
      horizontalArrangement = Arrangement.spacedBy(6.dp),
    ) {
      Box(
        modifier = Modifier
          .size(20.dp)
          .clip(CircleShape)
          .background(if (active || completed) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.surfaceVariant),
        contentAlignment = Alignment.Center,
      ) {
        if (completed) {
          Icon(Icons.Default.Check, contentDescription = null, tint = MaterialTheme.colorScheme.onPrimary, modifier = Modifier.size(12.dp))
        } else {
          Text(
            text = number.toString(),
            style = MaterialTheme.typography.labelSmall,
            color = if (active) MaterialTheme.colorScheme.onPrimary else MaterialTheme.colorScheme.onSurfaceVariant,
            fontWeight = FontWeight.Bold,
          )
        }
      }
      Text(
        text = label,
        style = MaterialTheme.typography.labelSmall,
        color = if (active || completed) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurfaceVariant,
        fontWeight = if (active) FontWeight.Bold else FontWeight.Medium,
        maxLines = 1,
      )
    }
  }
}
