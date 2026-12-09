package com.example.ui.screens

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Lock
import androidx.compose.material.icons.filled.PhoneAndroid
import androidx.compose.material.icons.filled.SettingsEthernet
import androidx.compose.material.icons.filled.Visibility
import androidx.compose.material.icons.filled.VisibilityOff
import androidx.compose.material3.Button
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.SegmentedButton
import androidx.compose.material3.SegmentedButtonDefaults
import androidx.compose.material3.SingleChoiceSegmentedButtonRow
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.rememberModalBottomSheetState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.unit.dp
import com.example.data.model.AppLookups
import com.example.ui.components.DropdownPickerField
import com.example.ui.components.ServerConfigDialog
import com.example.ui.theme.StatusAmberBg
import com.example.ui.theme.StatusAmberFg
import kotlinx.coroutines.launch

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun AuthBottomSheet(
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
  val sheetState = rememberModalBottomSheetState(skipPartiallyExpanded = true)
  val scope = rememberCoroutineScope()
  var isStaffMode by remember { mutableStateOf(defaultStaff) }
  var showForgot by remember { mutableStateOf(false) }
  var showServerDialog by remember { mutableStateOf(false) }

  // Citizen OTP state
  var mobile by remember { mutableStateOf("") }
  var otpSent by remember { mutableStateOf(false) }
  var otpCode by remember { mutableStateOf("") }
  var debugOtp by remember { mutableStateOf<String?>(null) }
  var fullName by remember { mutableStateOf("") }
  var email by remember { mutableStateOf("") }
  var selectedDistrictId by remember { mutableStateOf("") }
  var selectedDistrictName by remember { mutableStateOf("") }
  var localBusy by remember { mutableStateOf(false) }
  var localError by remember { mutableStateOf<String?>(null) }

  // Staff login state
  var username by remember { mutableStateOf("") }
  var password by remember { mutableStateOf("") }
  var passwordVisible by remember { mutableStateOf(false) }

  // Forgot password state
  var resetIdentifier by remember { mutableStateOf("") }
  var resetOtpSent by remember { mutableStateOf(false) }
  var resetDebugOtp by remember { mutableStateOf<String?>(null) }
  var resetOtp by remember { mutableStateOf("") }
  var newPassword by remember { mutableStateOf("") }
  var resetSuccess by remember { mutableStateOf<String?>(null) }

  val districts = remember(lookups) {
    lookups.jurisdictions.filter { it.unitType == "DISTRICT" || it.unitType.isNullOrBlank() }
  }

  if (showServerDialog) {
    ServerConfigDialog(
      currentUrl = baseUrl,
      onDismiss = { showServerDialog = false },
      onSave = onSaveServerUrl,
    )
  }

  ModalBottomSheet(
    onDismissRequest = onDismiss,
    sheetState = sheetState,
    containerColor = MaterialTheme.colorScheme.surface,
  ) {
    Column(
      modifier = Modifier
        .fillMaxWidth()
        .verticalScroll(rememberScrollState())
        .padding(horizontal = 22.dp)
        .padding(bottom = 32.dp),
      verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically,
      ) {
        Column {
          Text("SECURE ACCESS", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
          Text(
            text = when {
              showForgot -> "Reset Officer Password"
              isStaffMode -> "Officer Sign In"
              otpSent -> "Verify Mobile OTP"
              else -> "Citizen Sign In"
            },
            style = MaterialTheme.typography.headlineSmall,
          )
        }
        Row {
          IconButton(onClick = { showServerDialog = true }, modifier = Modifier.testTag("auth_server_config_btn")) {
            Icon(Icons.Default.SettingsEthernet, contentDescription = "Configure server URL")
          }
          IconButton(onClick = onDismiss, modifier = Modifier.testTag("auth_close_btn")) {
            Icon(Icons.Default.Close, contentDescription = "Close")
          }
        }
      }

      if (!showForgot && !otpSent) {
        SingleChoiceSegmentedButtonRow(modifier = Modifier.fillMaxWidth()) {
          SegmentedButton(
            selected = !isStaffMode,
            onClick = { isStaffMode = false; localError = null },
            shape = SegmentedButtonDefaults.itemShape(0, 2),
            modifier = Modifier.testTag("auth_tab_citizen"),
          ) { Text("Citizen (OTP)") }
          SegmentedButton(
            selected = isStaffMode,
            onClick = { isStaffMode = true; localError = null },
            shape = SegmentedButtonDefaults.itemShape(1, 2),
            modifier = Modifier.testTag("auth_tab_officer"),
          ) { Text("Department Officer") }
        }
      }

      localError?.let { err ->
        Surface(color = MaterialTheme.colorScheme.errorContainer, shape = RoundedCornerShape(12.dp)) {
          Text(
            text = err,
            color = MaterialTheme.colorScheme.onErrorContainer,
            style = MaterialTheme.typography.bodySmall,
            modifier = Modifier.fillMaxWidth().padding(12.dp),
          )
        }
      }

      if (showForgot) {
        resetSuccess?.let { msg ->
          Surface(color = MaterialTheme.colorScheme.primaryContainer, shape = RoundedCornerShape(12.dp)) {
            Text(msg, style = MaterialTheme.typography.bodySmall, modifier = Modifier.fillMaxWidth().padding(12.dp))
          }
        }
        OutlinedTextField(
          value = resetIdentifier,
          onValueChange = { resetIdentifier = it },
          label = { Text("Username or Email") },
          singleLine = true,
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
            modifier = Modifier.fillMaxWidth().height(48.dp),
          ) { Text(if (localBusy) "Sending…" else "Send Reset Code") }
        } else {
          resetDebugOtp?.let { dbg ->
            Surface(color = StatusAmberBg, shape = RoundedCornerShape(10.dp)) {
              Text("Demo Reset Code: $dbg", color = StatusAmberFg, style = MaterialTheme.typography.labelLarge, modifier = Modifier.fillMaxWidth().padding(10.dp))
            }
          }
          OutlinedTextField(
            value = resetOtp,
            onValueChange = { if (it.length <= 6) resetOtp = it.filter(Char::isDigit) },
            label = { Text("6-digit Reset Code") },
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
            singleLine = true,
            modifier = Modifier.fillMaxWidth(),
          )
          OutlinedTextField(
            value = newPassword,
            onValueChange = { newPassword = it },
            label = { Text("New Password (min 10 characters)") },
            visualTransformation = PasswordVisualTransformation(),
            singleLine = true,
            modifier = Modifier.fillMaxWidth(),
          )
          Button(
            onClick = {
              localError = null
              localBusy = true
              scope.launch {
                onResetPassword(resetIdentifier, resetOtp, newPassword)
                  .onSuccess { msg -> resetSuccess = msg; localBusy = false; resetOtpSent = false; showForgot = false }
                  .onFailure { e -> localError = e.message; localBusy = false }
              }
            },
            enabled = !localBusy && resetOtp.length == 6 && newPassword.length >= 10,
            modifier = Modifier.fillMaxWidth().height(48.dp),
          ) { Text(if (localBusy) "Resetting…" else "Reset Password") }
        }
        TextButton(onClick = { showForgot = false; localError = null }, modifier = Modifier.align(Alignment.CenterHorizontally)) {
          Text("Back to Officer Sign In")
        }
      } else if (!isStaffMode) {
        if (!otpSent) {
          Text(
            text = "Enter your 10-digit mobile number to receive a verification OTP and manage your grievances.",
            style = MaterialTheme.typography.bodyMedium,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
          )
          OutlinedTextField(
            value = mobile,
            onValueChange = { if (it.length <= 10) mobile = it.filter(Char::isDigit) },
            label = { Text("10-Digit Mobile Number") },
            leadingIcon = { Icon(Icons.Default.PhoneAndroid, contentDescription = null) },
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
            singleLine = true,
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
            modifier = Modifier.fillMaxWidth().height(50.dp).testTag("citizen_request_otp_btn"),
          ) {
            if (localBusy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
            else Text("Continue with OTP")
          }
        } else {
          Text(
            text = "Enter the 6-digit code sent to $mobile. First-time citizens should include their full name.",
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
          )
          debugOtp?.let { dbg ->
            Surface(color = StatusAmberBg, shape = RoundedCornerShape(10.dp)) {
              Text(
                text = "Demo OTP: $dbg",
                color = StatusAmberFg,
                style = MaterialTheme.typography.labelLarge,
                modifier = Modifier.fillMaxWidth().padding(10.dp).testTag("demo_otp_banner"),
              )
            }
          }
          OutlinedTextField(
            value = otpCode,
            onValueChange = { if (it.length <= 6) otpCode = it.filter(Char::isDigit) },
            label = { Text("6-Digit OTP *") },
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
            singleLine = true,
            modifier = Modifier.fillMaxWidth().testTag("citizen_otp_input"),
          )
          OutlinedTextField(
            value = fullName,
            onValueChange = { fullName = it },
            label = { Text("Full Name (required for new registration)") },
            singleLine = true,
            modifier = Modifier.fillMaxWidth().testTag("citizen_fullname_input"),
          )
          OutlinedTextField(
            value = email,
            onValueChange = { email = it },
            label = { Text("Email (optional)") },
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email),
            singleLine = true,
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
            modifier = Modifier.fillMaxWidth().height(50.dp).testTag("citizen_verify_otp_btn"),
          ) {
            if (busy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
            else Text("Verify & Continue")
          }
          TextButton(
            onClick = { otpSent = false; otpCode = ""; debugOtp = null; localError = null },
            modifier = Modifier.align(Alignment.CenterHorizontally),
          ) { Text("Use another mobile number") }
        }
      } else {
        Text(
          text = "Sign in with your department officer credentials. Admin console pages are intentionally excluded from this mobile app.",
          style = MaterialTheme.typography.bodySmall,
          color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
        OutlinedTextField(
          value = username,
          onValueChange = { username = it },
          label = { Text("Officer Username") },
          singleLine = true,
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
          modifier = Modifier.fillMaxWidth().testTag("officer_password_input"),
        )
        Button(
          onClick = { onOfficerLogin(username, password) },
          enabled = !busy && username.trim().length >= 2 && password.length >= 8,
          modifier = Modifier.fillMaxWidth().height(50.dp).testTag("officer_login_btn"),
        ) {
          if (busy) CircularProgressIndicator(modifier = Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
          else Text("Sign In as Officer")
        }
        TextButton(
          onClick = { showForgot = true; localError = null },
          modifier = Modifier.align(Alignment.CenterHorizontally),
        ) { Text("Forgot password?") }
      }
      Spacer(Modifier.height(4.dp))
    }
  }
}
