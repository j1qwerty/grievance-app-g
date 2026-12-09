package com.example.ui.screens

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.AttachFile
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.Download
import androidx.compose.material.icons.filled.Edit
import androidx.compose.material.icons.filled.Event
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.LocationOn
import androidx.compose.material.icons.filled.PhotoLibrary
import androidx.compose.material.icons.filled.Replay
import androidx.compose.material.icons.filled.Schedule
import androidx.compose.material.icons.filled.VerifiedUser
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.unit.dp
import com.example.data.model.CaseDetailModel
import com.example.data.model.SelectedFile
import com.example.data.model.formatShortDate
import com.example.ui.components.CaseLifecycleStepper
import com.example.ui.components.LoadingStateCard
import com.example.ui.components.StatusPill
import com.example.ui.components.TimelineSectionCard
import com.example.ui.components.adaptiveToneColors
import com.example.ui.components.appCardBorder
import com.example.ui.components.appCardShadow
import com.example.ui.components.readUriToSelectedFile
import com.example.ui.theme.StatusGreenFg

@Composable
fun CitizenCaseDetailScreen(
  detail: CaseDetailModel?,
  isSignedInCitizen: Boolean,
  isOnline: Boolean,
  busy: Boolean,
  onEditDetails: (id: String, title: String, description: String) -> Unit,
  onAcknowledge: (id: String) -> Unit,
  onReopen: (id: String, reason: String) -> Unit,
  onUploadDocument: (id: String, file: SelectedFile) -> Unit,
  onDownloadDocument: (caseId: String, docId: String, fileName: String) -> Unit,
  onMessage: (String) -> Unit,
) {
  val context = LocalContext.current
  var showEditDialog by remember { mutableStateOf(false) }
  var showReopenDialog by remember { mutableStateOf(false) }

  if (detail == null) {
    Column(modifier = Modifier.fillMaxSize().padding(16.dp)) {
      LoadingStateCard("Loading grievance details…")
    }
    return
  }

  val isClosedLike = detail.status in listOf("RESOLVED", "CLOSED", "REJECTED")

  val photoPicker = rememberLauncherForActivityResult(ActivityResultContracts.PickVisualMedia()) { uri ->
    if (uri != null) {
      readUriToSelectedFile(context, uri)
        .onSuccess { onUploadDocument(detail.id, it) }
        .onFailure { onMessage(it.message ?: "Could not read photo") }
    }
  }
  val docPicker = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
    if (uri != null) {
      readUriToSelectedFile(context, uri)
        .onSuccess { onUploadDocument(detail.id, it) }
        .onFailure { onMessage(it.message ?: "Could not read file") }
    }
  }

  if (showEditDialog) {
    var title by remember(detail) { mutableStateOf(detail.title) }
    var desc by remember(detail) { mutableStateOf(detail.description) }
    AlertDialog(
      onDismissRequest = { showEditDialog = false },
      title = { Text("Edit Grievance Details") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
          OutlinedTextField(value = title, onValueChange = { title = it }, label = { Text("Title *") }, modifier = Modifier.fillMaxWidth())
          OutlinedTextField(value = desc, onValueChange = { desc = it }, label = { Text("Description * (min 20 chars)") }, minLines = 4, modifier = Modifier.fillMaxWidth())
        }
      },
      confirmButton = {
        TextButton(
          onClick = {
            showEditDialog = false
            onEditDetails(detail.id, title, desc)
          },
          enabled = title.trim().length >= 5 && desc.trim().length >= 20,
        ) { Text("Save Changes") }
      },
      dismissButton = { TextButton(onClick = { showEditDialog = false }) { Text("Cancel") } },
    )
  }

  if (showReopenDialog) {
    var reason by remember { mutableStateOf("") }
    AlertDialog(
      onDismissRequest = { showReopenDialog = false },
      title = { Text("Reopen Grievance") },
      text = {
        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Text("Explain why this grievance requires further action (minimum 10 characters).", style = MaterialTheme.typography.bodySmall)
          OutlinedTextField(
            value = reason,
            onValueChange = { reason = it },
            label = { Text("Reason *") },
            minLines = 3,
            modifier = Modifier.fillMaxWidth(),
          )
        }
      },
      confirmButton = {
        TextButton(
          onClick = {
            showReopenDialog = false
            onReopen(detail.id, reason)
          },
          enabled = reason.trim().length >= 10,
        ) { Text("Reopen") }
      },
      dismissButton = { TextButton(onClick = { showReopenDialog = false }) { Text("Cancel") } },
    )
  }

  LazyColumn(
    modifier = Modifier.fillMaxSize().testTag("citizen_case_detail"),
    contentPadding = PaddingValues(16.dp),
    verticalArrangement = Arrangement.spacedBy(14.dp),
  ) {
    item {
      CaseLifecycleStepper(status = detail.status)
    }
    item {
      val shape = RoundedCornerShape(20.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = shape),
        shape = shape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
            Text(detail.referenceNo, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
            StatusPill(detail.status)
          }
          Text(detail.title, style = MaterialTheme.typography.headlineSmall)
          HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
          Row(horizontalArrangement = Arrangement.spacedBy(16.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(4.dp)) {
              Icon(Icons.Default.LocationOn, contentDescription = null, modifier = Modifier.size(15.dp), tint = MaterialTheme.colorScheme.onSurfaceVariant)
              Text(detail.jurisdictionName.ifBlank { "District" }, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(4.dp)) {
              Icon(Icons.Default.Schedule, contentDescription = null, modifier = Modifier.size(15.dp), tint = MaterialTheme.colorScheme.onSurfaceVariant)
              Text("Filed ${formatShortDate(detail.createdAt)}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
          }
          if (detail.categoryName.isNotBlank() || detail.priorityName.isNotBlank()) {
            Text(
              listOf(detail.categoryName, detail.priorityName, detail.slaDueAt?.let { "SLA ${formatShortDate(it)}" })
                .filterNotNull().filter { it.isNotBlank() }.joinToString(" · "),
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.onSurfaceVariant,
            )
          }
        }
      }
    }

    detail.assignedOfficeLabel?.let { office ->
      item {
        val (greenBg, greenFg) = adaptiveToneColors("green")
        Surface(
          color = greenBg,
          shape = RoundedCornerShape(16.dp),
          shadowElevation = 4.dp,
          border = BorderStroke(1.dp, greenFg.copy(alpha = 0.3f)),
          modifier = Modifier.fillMaxWidth(),
        ) {
          Row(modifier = Modifier.padding(14.dp), verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
            Icon(Icons.Default.VerifiedUser, contentDescription = null, tint = greenFg)
            Column {
              Text("Responsible Office", style = MaterialTheme.typography.labelSmall, color = greenFg)
              Text(office, style = MaterialTheme.typography.titleSmall, color = greenFg)
            }
          }
        }
      }
    }

    if (isSignedInCitizen) {
      item {
        val actionsShape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = actionsShape),
          shape = actionsShape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Text("Citizen Actions", style = MaterialTheme.typography.titleMedium)
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
              if (!isClosedLike) {
                OutlinedButton(
                  onClick = { showEditDialog = true },
                  enabled = !busy && isOnline,
                  modifier = Modifier.weight(1f).testTag("citizen_edit_case_btn"),
                ) {
                  Icon(Icons.Default.Edit, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(6.dp))
                  Text("Edit Details")
                }
              } else {
                Button(
                  onClick = { showReopenDialog = true },
                  enabled = !busy && isOnline,
                  modifier = Modifier.weight(1f).testTag("citizen_reopen_btn"),
                ) {
                  Icon(Icons.Default.Replay, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(6.dp))
                  Text("Reopen")
                }
              }
              OutlinedButton(
                onClick = { onAcknowledge(detail.id) },
                enabled = !busy && isOnline,
                modifier = Modifier.weight(1f).testTag("citizen_ack_btn"),
              ) {
                Icon(Icons.Default.CheckCircle, contentDescription = null, modifier = Modifier.size(16.dp))
                Spacer(Modifier.width(6.dp))
                Text("Acknowledge")
              }
            }
            if (!isClosedLike) {
              Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                OutlinedButton(
                  onClick = { photoPicker.launch(PickVisualMediaRequest(ActivityResultContracts.PickVisualMedia.ImageOnly)) },
                  enabled = !busy && isOnline,
                  modifier = Modifier.weight(1f),
                ) {
                  Icon(Icons.Default.PhotoLibrary, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(6.dp))
                  Text("Add Photo")
                }
                OutlinedButton(
                  onClick = { docPicker.launch(arrayOf("application/pdf", "image/*")) },
                  enabled = !busy && isOnline,
                  modifier = Modifier.weight(1f),
                ) {
                  Icon(Icons.Default.AttachFile, contentDescription = null, modifier = Modifier.size(16.dp))
                  Spacer(Modifier.width(6.dp))
                  Text("Add PDF")
                }
              }
            }
          }
        }
      }
    }

    item {
      val descShape = RoundedCornerShape(18.dp)
      Card(
        modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = descShape),
        shape = descShape,
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(),
      ) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
          Text("Case Description", style = MaterialTheme.typography.titleMedium)
          Text(detail.description.ifBlank { "No description provided." }, style = MaterialTheme.typography.bodyMedium)
          detail.location?.let { loc ->
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(6.dp)) {
              Icon(Icons.Default.LocationOn, contentDescription = null, modifier = Modifier.size(16.dp), tint = MaterialTheme.colorScheme.primary)
              Text(loc, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
          }
          detail.resolutionSummary?.let { res ->
            HorizontalDivider(modifier = Modifier.padding(vertical = 4.dp))
            Text("Resolution Summary", style = MaterialTheme.typography.titleSmall, color = StatusGreenFg)
            Text(res, style = MaterialTheme.typography.bodyMedium)
          }
        }
      }
    }

    if (detail.documents.isNotEmpty()) {
      item {
        val docsShape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = docsShape),
          shape = docsShape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Text("Supporting Documents (${detail.documents.size})", style = MaterialTheme.typography.titleMedium)
            detail.documents.forEach { doc ->
              Surface(color = MaterialTheme.colorScheme.surfaceVariant.copy(alpha = 0.6f), shape = RoundedCornerShape(12.dp)) {
                Row(
                  modifier = Modifier.fillMaxWidth().padding(horizontal = 12.dp, vertical = 10.dp),
                  verticalAlignment = Alignment.CenterVertically,
                ) {
                  Icon(Icons.Default.Description, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                  Spacer(Modifier.width(10.dp))
                  Column(modifier = Modifier.weight(1f)) {
                    Text(doc.originalName, style = MaterialTheme.typography.titleSmall)
                    Text("${doc.documentType} · ${doc.scanStatus}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                  }
                  if (isSignedInCitizen) {
                    IconButton(onClick = { onDownloadDocument(detail.id, doc.id, doc.originalName) }, enabled = isOnline && !busy) {
                      Icon(Icons.Default.Download, contentDescription = "Download document")
                    }
                  }
                }
              }
            }
          }
        }
      }
    }

    if (detail.remarks.isNotEmpty()) {
      item {
        val remShape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = remShape),
          shape = remShape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Text("Department Responses", style = MaterialTheme.typography.titleMedium)
            detail.remarks.forEach { r ->
              Surface(color = MaterialTheme.colorScheme.surfaceVariant.copy(alpha = 0.5f), shape = RoundedCornerShape(12.dp)) {
                Column(modifier = Modifier.fillMaxWidth().padding(12.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                  Text(r.message, style = MaterialTheme.typography.bodyMedium)
                  Text(formatShortDate(r.createdAt), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
          }
        }
      }
    }

    if (detail.upcomingHearings.isNotEmpty() || detail.finalOrders.isNotEmpty()) {
      item {
        val hearShape = RoundedCornerShape(18.dp)
        Card(
          modifier = Modifier.fillMaxWidth().appCardShadow(elevation = 6.dp, shape = hearShape),
          shape = hearShape,
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(),
        ) {
          Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Text("Commission Hearings & Orders", style = MaterialTheme.typography.titleMedium)
            detail.upcomingHearings.forEach { h ->
              Row(horizontalArrangement = Arrangement.spacedBy(10.dp), verticalAlignment = Alignment.Top) {
                Icon(Icons.Default.Event, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                Column {
                  Text("${h.caseNumber} · ${h.title}", style = MaterialTheme.typography.titleSmall)
                  Text("${formatShortDate(h.scheduledAt)} · ${h.mode}${h.venue?.let { " · $it" } ?: ""}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
            detail.finalOrders.forEach { o ->
              Row(horizontalArrangement = Arrangement.spacedBy(10.dp), verticalAlignment = Alignment.Top) {
                Icon(Icons.Default.Gavel, contentDescription = null, tint = MaterialTheme.colorScheme.secondary)
                Column {
                  Text("${o.title} (${o.orderType})", style = MaterialTheme.typography.titleSmall)
                  Text(o.summary, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
              }
            }
          }
        }
      }
    }

    item {
      TimelineSectionCard(title = "Public Updates Timeline", entries = detail.history)
    }
  }
}
