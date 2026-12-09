package com.example.ui.components

import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.expandVertically
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.shrinkVertically
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.IntrinsicSize
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.automirrored.filled.Sort
import androidx.compose.material.icons.filled.Check
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.CloudOff
import androidx.compose.material.icons.filled.ExpandMore
import androidx.compose.material.icons.filled.FilterAltOff
import androidx.compose.material.icons.filled.FilterList
import androidx.compose.material.icons.filled.History
import androidx.compose.material.icons.filled.NotificationsActive
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Schedule
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.SwapHoriz
import androidx.compose.material.icons.filled.WarningAmber
import androidx.compose.material.icons.outlined.Inbox
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Badge
import androidx.compose.material3.BadgedBox
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.IconButtonDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.ScrollableTabRow
import androidx.compose.material3.Surface
import androidx.compose.material3.Tab
import androidx.compose.material3.TabRowDefaults
import androidx.compose.material3.TabRowDefaults.tabIndicatorOffset
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Shape
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.example.data.model.CaseSummary
import com.example.data.model.NamedMetric
import com.example.data.model.TimelineEntry
import com.example.data.model.formatShortDate
import com.example.data.model.formatStatusLabel
import com.example.ui.theme.CardShadowDark
import com.example.ui.theme.CardShadowLight
import com.example.ui.theme.LocalIsDarkTheme
import com.example.ui.theme.StatusAmberBg
import com.example.ui.theme.StatusAmberBgDark
import com.example.ui.theme.StatusAmberFg
import com.example.ui.theme.StatusAmberFgDark
import com.example.ui.theme.StatusBlueBg
import com.example.ui.theme.StatusBlueBgDark
import com.example.ui.theme.StatusBlueFg
import com.example.ui.theme.StatusBlueFgDark
import com.example.ui.theme.StatusGreenBg
import com.example.ui.theme.StatusGreenBgDark
import com.example.ui.theme.StatusGreenFg
import com.example.ui.theme.StatusGreenFgDark
import com.example.ui.theme.StatusPurpleBg
import com.example.ui.theme.StatusPurpleBgDark
import com.example.ui.theme.StatusPurpleFg
import com.example.ui.theme.StatusPurpleFgDark
import com.example.ui.theme.StatusRedBg
import com.example.ui.theme.StatusRedBgDark
import com.example.ui.theme.StatusRedFg
import com.example.ui.theme.StatusRedFgDark
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

@Composable
fun Modifier.appCardShadow(
  elevation: Dp = 6.dp,
  shape: Shape = RoundedCornerShape(20.dp),
): Modifier {
  val isDark = LocalIsDarkTheme.current
  val tint = if (isDark) CardShadowDark else CardShadowLight
  return this.shadow(
    elevation = elevation,
    shape = shape,
    clip = false,
    ambientColor = tint,
    spotColor = tint,
  )
}

@Composable
fun appCardBorder(accent: Color? = null): BorderStroke {
  val isDark = LocalIsDarkTheme.current
  val color = when {
    accent != null -> accent.copy(alpha = if (isDark) 0.35f else 0.28f)
    isDark -> MaterialTheme.colorScheme.outline.copy(alpha = 0.72f)
    else -> MaterialTheme.colorScheme.outline.copy(alpha = 0.78f)
  }
  return BorderStroke(1.dp, color)
}

@Composable
fun adaptiveToneColors(tone: String): Pair<Color, Color> {
  val isDark = LocalIsDarkTheme.current
  return when (tone.lowercase()) {
    "green" -> if (isDark) StatusGreenBgDark to StatusGreenFgDark else StatusGreenBg to StatusGreenFg
    "amber" -> if (isDark) StatusAmberBgDark to StatusAmberFgDark else StatusAmberBg to StatusAmberFg
    "red" -> if (isDark) StatusRedBgDark to StatusRedFgDark else StatusRedBg to StatusRedFg
    "purple" -> if (isDark) StatusPurpleBgDark to StatusPurpleFgDark else StatusPurpleBg to StatusPurpleFg
    else -> if (isDark) StatusBlueBgDark to StatusBlueFgDark else StatusBlueBg to StatusBlueFg
  }
}

@Composable
fun statusColorsFor(status: String): Pair<Color, Color> {
  val isDark = LocalIsDarkTheme.current
  return when (status.uppercase()) {
    "RESOLVED", "CLOSED", "COMPLIED", "COMPLETED", "ACCEPTED", "RECEIVED" ->
      if (isDark) StatusGreenBgDark to StatusGreenFgDark else StatusGreenBg to StatusGreenFg
    "MORE_INFO_REQUIRED", "ADJOURNED", "PARTIALLY_COMPLIED", "UNDER_REVIEW", "IN_TRANSIT", "DRAFT" ->
      if (isDark) StatusAmberBgDark to StatusAmberFgDark else StatusAmberBg to StatusAmberFg
    "REJECTED", "ESCALATED", "OVERDUE", "CANCELLED", "CONFIRMED", "FAILED" ->
      if (isDark) StatusRedBgDark to StatusRedFgDark else StatusRedBg to StatusRedFg
    "TRANSFERRED", "REOPENED", "ISSUED" ->
      if (isDark) StatusPurpleBgDark to StatusPurpleFgDark else StatusPurpleBg to StatusPurpleFg
    else ->
      if (isDark) StatusBlueBgDark to StatusBlueFgDark else StatusBlueBg to StatusBlueFg
  }
}

@Composable
fun OfflineStatusBanner(
  isOnline: Boolean,
  showingCachedData: Boolean,
  lastSyncedAt: Long,
  onSyncClick: () -> Unit,
  modifier: Modifier = Modifier,
) {
  val isDark = LocalIsDarkTheme.current
  val visible = !isOnline || showingCachedData
  AnimatedVisibility(visible = visible, modifier = modifier) {
    val bg = if (!isOnline) {
      if (isDark) StatusAmberBgDark else StatusAmberBg
    } else {
      if (isDark) StatusBlueBgDark else StatusBlueBg
    }
    val fg = if (!isOnline) {
      if (isDark) StatusAmberFgDark else StatusAmberFg
    } else {
      if (isDark) StatusBlueFgDark else StatusBlueFg
    }
    Surface(
      color = bg,
      shape = RoundedCornerShape(16.dp),
      shadowElevation = 4.dp,
      border = BorderStroke(1.dp, fg.copy(alpha = 0.34f)),
      modifier = Modifier.fillMaxWidth().testTag("offline_status_banner"),
    ) {
      Row(
        modifier = Modifier.padding(horizontal = 14.dp, vertical = 10.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(10.dp),
      ) {
        Icon(
          imageVector = if (!isOnline) Icons.Default.CloudOff else Icons.Default.History,
          contentDescription = null,
          tint = fg,
          modifier = Modifier.size(20.dp),
        )
        Column(modifier = Modifier.weight(1f)) {
          Text(
            text = if (!isOnline) "Offline mode — saved data available" else "Viewing cached copy",
            style = MaterialTheme.typography.labelLarge,
            color = fg,
          )
          val syncLabel = if (lastSyncedAt > 0L) {
            val fmt = SimpleDateFormat("dd MMM, hh:mm a", Locale.getDefault())
            "Last synced ${fmt.format(Date(lastSyncedAt))}"
          } else {
            "Connect to internet to refresh latest updates"
          }
          Text(
            text = syncLabel,
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
          )
        }
        if (isOnline) {
          TextButton(onClick = onSyncClick, modifier = Modifier.testTag("banner_sync_button")) {
            Icon(Icons.Default.Refresh, contentDescription = "Sync now", modifier = Modifier.size(16.dp), tint = fg)
            Spacer(Modifier.width(4.dp))
            Text("Sync", color = fg)
          }
        }
      }
    }
  }
}

@Composable
fun StatusPill(status: String, modifier: Modifier = Modifier) {
  val (bg, fg) = statusColorsFor(status)
  Surface(
    color = bg,
    shape = RoundedCornerShape(999.dp),
    modifier = modifier,
  ) {
    Row(
      modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp),
      verticalAlignment = Alignment.CenterVertically,
      horizontalArrangement = Arrangement.spacedBy(5.dp),
    ) {
      Box(modifier = Modifier.size(6.dp).clip(CircleShape).background(fg))
      Text(
        text = formatStatusLabel(status),
        color = fg,
        style = MaterialTheme.typography.labelSmall,
        fontWeight = FontWeight.SemiBold,
        maxLines = 1,
      )
    }
  }
}

@Composable
fun SpotlightKpiCard(
  label: String,
  value: String,
  subtitle: String,
  icon: ImageVector,
  accentColor: Color,
  modifier: Modifier = Modifier,
  onClick: (() -> Unit)? = null,
) {
  val cardShape = RoundedCornerShape(22.dp)
  Card(
    modifier = modifier
      .width(160.dp)
      .appCardShadow(elevation = 8.dp, shape = cardShape)
      .then(if (onClick != null) Modifier.clickable(onClick = onClick) else Modifier),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(accent = accentColor),
  ) {
    Column(
      modifier = Modifier
        .fillMaxWidth()
        .drawBehind {
          drawCircle(
            brush = Brush.radialGradient(
              colors = listOf(accentColor.copy(alpha = 0.14f), Color.Transparent),
              center = Offset(size.width * 0.92f, size.height * 0.1f),
              radius = size.width * 0.65f,
            ),
            radius = size.width * 0.65f,
            center = Offset(size.width * 0.92f, size.height * 0.1f),
          )
        }
        .padding(14.dp),
      verticalArrangement = Arrangement.spacedBy(10.dp),
    ) {
      Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically,
      ) {
        Box(
          modifier = Modifier
            .size(38.dp)
            .clip(RoundedCornerShape(13.dp))
            .background(accentColor.copy(alpha = 0.14f)),
          contentAlignment = Alignment.Center,
        ) {
          Icon(icon, contentDescription = null, tint = accentColor, modifier = Modifier.size(20.dp))
        }
        Box(
          modifier = Modifier
            .size(8.dp)
            .clip(CircleShape)
            .background(accentColor.copy(alpha = 0.7f)),
        )
      }
      Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
        Text(
          text = value,
          style = MaterialTheme.typography.headlineMedium,
          fontWeight = FontWeight.ExtraBold,
          color = MaterialTheme.colorScheme.onSurface,
        )
        Text(
          text = label,
          style = MaterialTheme.typography.labelLarge,
          color = MaterialTheme.colorScheme.onSurface,
          maxLines = 1,
          overflow = TextOverflow.Ellipsis,
        )
        Text(
          text = subtitle,
          style = MaterialTheme.typography.labelSmall,
          color = MaterialTheme.colorScheme.onSurfaceVariant,
          maxLines = 1,
          overflow = TextOverflow.Ellipsis,
        )
      }
      Box(
        modifier = Modifier
          .fillMaxWidth(0.45f)
          .height(3.5.dp)
          .clip(RoundedCornerShape(99.dp))
          .background(accentColor.copy(alpha = 0.75f)),
      )
    }
  }
}

@Composable
fun MetricCard(
  label: String,
  value: String,
  icon: ImageVector,
  accentColor: Color = MaterialTheme.colorScheme.primary,
  modifier: Modifier = Modifier,
  onClick: (() -> Unit)? = null,
) {
  val cardShape = RoundedCornerShape(20.dp)
  Card(
    modifier = modifier
      .appCardShadow(elevation = 6.dp, shape = cardShape)
      .then(if (onClick != null) Modifier.clickable(onClick = onClick) else Modifier),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Row(
      modifier = Modifier.padding(14.dp),
      verticalAlignment = Alignment.CenterVertically,
      horizontalArrangement = Arrangement.spacedBy(12.dp),
    ) {
      Box(
        modifier = Modifier
          .size(42.dp)
          .clip(RoundedCornerShape(14.dp))
          .background(accentColor.copy(alpha = 0.13f)),
        contentAlignment = Alignment.Center,
      ) {
        Icon(icon, contentDescription = null, tint = accentColor, modifier = Modifier.size(21.dp))
      }
      Column(modifier = Modifier.weight(1f)) {
        Text(
          text = value,
          style = MaterialTheme.typography.headlineSmall,
          fontWeight = FontWeight.Bold,
          color = MaterialTheme.colorScheme.onSurface,
        )
        Text(
          text = label,
          style = MaterialTheme.typography.bodySmall,
          color = MaterialTheme.colorScheme.onSurfaceVariant,
          maxLines = 1,
          overflow = TextOverflow.Ellipsis,
        )
      }
    }
  }
}

@Composable
fun SlaDonutSummaryCard(
  resolved: Int,
  active: Int,
  nearSla: Int,
  breached: Int,
  modifier: Modifier = Modifier,
) {
  val total = (resolved + active + nearSla + breached).coerceAtLeast(1)
  val resolutionPct = ((resolved * 100f) / total).toInt().coerceIn(0, 100)
  val trackColor = MaterialTheme.colorScheme.surfaceVariant
  val segments = listOf(
    resolved.toFloat() to StatusGreenFg,
    active.toFloat() to StatusBlueFg,
    nearSla.toFloat() to StatusAmberFg,
    breached.toFloat() to StatusRedFg,
  )

  val cardShape = RoundedCornerShape(22.dp)
  Card(
    modifier = modifier
      .fillMaxWidth()
      .appCardShadow(elevation = 8.dp, shape = cardShape),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Row(
      modifier = Modifier.fillMaxWidth().padding(18.dp),
      verticalAlignment = Alignment.CenterVertically,
      horizontalArrangement = Arrangement.spacedBy(18.dp),
    ) {
      Box(modifier = Modifier.size(104.dp), contentAlignment = Alignment.Center) {
        Canvas(modifier = Modifier.size(104.dp)) {
          val strokeWidth = 13.dp.toPx()
          val inset = strokeWidth / 2f
          val arcSize = Size(size.width - strokeWidth, size.height - strokeWidth)
          drawArc(
            color = trackColor,
            startAngle = 0f,
            sweepAngle = 360f,
            useCenter = false,
            topLeft = Offset(inset, inset),
            size = arcSize,
            style = Stroke(width = strokeWidth),
          )
          var startAngle = -90f
          val sum = segments.sumOf { it.first.toDouble() }.toFloat()
          if (sum > 0f) {
            segments.forEach { (count, color) ->
              if (count > 0f) {
                val sweep = (count / sum) * 360f
                drawArc(
                  color = color,
                  startAngle = startAngle,
                  sweepAngle = (sweep - 2.5f).coerceAtLeast(2f),
                  useCenter = false,
                  topLeft = Offset(inset, inset),
                  size = arcSize,
                  style = Stroke(width = strokeWidth, cap = StrokeCap.Round),
                )
                startAngle += sweep
              }
            }
          }
        }
        Column(horizontalAlignment = Alignment.CenterHorizontally) {
          Text("$resolutionPct%", style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.ExtraBold)
          Text("Disposed", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
        }
      }
      Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(8.dp)) {
        Text("SLA Health Pulse", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
        DonutLegendRow("Resolved / Closed", resolved, StatusGreenFg)
        DonutLegendRow("Active Pipeline", active, StatusBlueFg)
        DonutLegendRow("Near SLA Warning", nearSla, StatusAmberFg)
        DonutLegendRow("SLA Breached", breached, StatusRedFg)
      }
    }
  }
}

@Composable
private fun DonutLegendRow(label: String, count: Int, dotColor: Color) {
  Row(
    modifier = Modifier.fillMaxWidth(),
    verticalAlignment = Alignment.CenterVertically,
    horizontalArrangement = Arrangement.SpaceBetween,
  ) {
    Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
      Box(modifier = Modifier.size(9.dp).clip(CircleShape).background(dotColor))
      Text(label, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    }
    Text(count.toString(), style = MaterialTheme.typography.labelLarge, fontWeight = FontWeight.Bold)
  }
}

@Composable
fun CaseLifecycleStepper(status: String, modifier: Modifier = Modifier) {
  val stages = listOf("Received", "Assigned", "In Progress", "Resolved", "Closed")
  val activeIdx = when (status.uppercase()) {
    "OPEN", "REOPENED" -> 0
    "ASSIGNED", "TRANSFERRED" -> 1
    "IN_PROGRESS", "MORE_INFO_REQUIRED", "UNDER_REVIEW", "ESCALATED" -> 2
    "RESOLVED" -> 3
    "CLOSED", "REJECTED" -> 4
    else -> 1
  }

  val cardShape = RoundedCornerShape(18.dp)
  Card(
    modifier = modifier
      .fillMaxWidth()
      .appCardShadow(elevation = 5.dp, shape = cardShape),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Column(modifier = Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
      Text("CASE PROGRESS", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
      Row(
        modifier = Modifier.fillMaxWidth(),
        verticalAlignment = Alignment.CenterVertically,
      ) {
        stages.forEachIndexed { idx, label ->
          val completed = idx < activeIdx
          val current = idx == activeIdx
          val nodeColor = when {
            completed -> StatusGreenFg
            current -> MaterialTheme.colorScheme.primary
            else -> MaterialTheme.colorScheme.surfaceVariant
          }
          Column(
            modifier = Modifier.weight(1f),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(5.dp),
          ) {
            Row(verticalAlignment = Alignment.CenterVertically, modifier = Modifier.fillMaxWidth()) {
              Box(
                modifier = Modifier
                  .weight(1f)
                  .height(2.5.dp)
                  .background(
                    if (idx == 0) Color.Transparent
                    else if (idx <= activeIdx) StatusGreenFg.copy(alpha = 0.7f)
                    else MaterialTheme.colorScheme.outline.copy(alpha = 0.35f)
                  ),
              )
              Box(
                modifier = Modifier
                  .size(if (current) 24.dp else 20.dp)
                  .clip(CircleShape)
                  .background(nodeColor),
                contentAlignment = Alignment.Center,
              ) {
                if (completed) {
                  Icon(Icons.Default.Check, contentDescription = null, tint = Color.White, modifier = Modifier.size(13.dp))
                } else {
                  Text(
                    text = "${idx + 1}",
                    style = MaterialTheme.typography.labelSmall,
                    color = if (current) MaterialTheme.colorScheme.onPrimary else MaterialTheme.colorScheme.onSurfaceVariant,
                  )
                }
              }
              Box(
                modifier = Modifier
                  .weight(1f)
                  .height(2.5.dp)
                  .background(
                    if (idx == stages.lastIndex) Color.Transparent
                    else if (idx < activeIdx) StatusGreenFg.copy(alpha = 0.7f)
                    else MaterialTheme.colorScheme.outline.copy(alpha = 0.35f)
                  ),
              )
            }
            Text(
              text = label,
              style = MaterialTheme.typography.labelSmall,
              color = if (current || completed) MaterialTheme.colorScheme.onSurface else MaterialTheme.colorScheme.onSurfaceVariant,
              fontWeight = if (current) FontWeight.Bold else FontWeight.Normal,
              maxLines = 1,
              overflow = TextOverflow.Ellipsis,
            )
          }
        }
      }
    }
  }
}

@Composable
fun CaseSummaryCard(
  item: CaseSummary,
  showOfficerMeta: Boolean,
  onClick: () -> Unit,
  modifier: Modifier = Modifier,
) {
  val (_, accentFg) = statusColorsFor(item.status)
  val isDark = LocalIsDarkTheme.current

  val cardShape = RoundedCornerShape(20.dp)
  Card(
    modifier = modifier
      .fillMaxWidth()
      .appCardShadow(elevation = 6.dp, shape = cardShape)
      .clickable(onClick = onClick)
      .testTag("case_card_${item.id}"),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Row(modifier = Modifier.fillMaxWidth().height(IntrinsicSize.Min)) {
      // Left status severity accent bar
      Box(
        modifier = Modifier
          .width(5.dp)
          .fillMaxHeight()
          .background(accentFg),
      )
      Column(
        modifier = Modifier.weight(1f).padding(horizontal = 14.dp, vertical = 14.dp),
        verticalArrangement = Arrangement.spacedBy(8.dp),
      ) {
        Row(
          modifier = Modifier.fillMaxWidth(),
          horizontalArrangement = Arrangement.SpaceBetween,
          verticalAlignment = Alignment.CenterVertically,
        ) {
          Text(
            text = item.referenceNo.ifBlank { item.id },
            style = MaterialTheme.typography.labelMedium,
            color = MaterialTheme.colorScheme.primary,
            fontWeight = FontWeight.Bold,
          )
          StatusPill(item.status)
        }
        Text(
          text = item.title,
          style = MaterialTheme.typography.titleMedium,
          color = MaterialTheme.colorScheme.onSurface,
          maxLines = 2,
          overflow = TextOverflow.Ellipsis,
        )
        if (showOfficerMeta && (item.hasUnreadCitizenUpdate || item.hasPendingTransferRequest || item.escalationLevel > 0)) {
          Row(horizontalArrangement = Arrangement.spacedBy(6.dp), verticalAlignment = Alignment.CenterVertically) {
            if (item.hasUnreadCitizenUpdate) {
              MiniBadge(
                "Citizen update",
                if (isDark) StatusBlueBgDark else StatusBlueBg,
                if (isDark) StatusBlueFgDark else StatusBlueFg,
                Icons.Default.NotificationsActive,
              )
            }
            if (item.hasPendingTransferRequest) {
              MiniBadge(
                "Transfer",
                if (isDark) StatusPurpleBgDark else StatusPurpleBg,
                if (isDark) StatusPurpleFgDark else StatusPurpleFg,
                Icons.Default.SwapHoriz,
              )
            }
            if (item.escalationLevel > 0) {
              MiniBadge(
                "Esc L${item.escalationLevel}",
                if (isDark) StatusRedBgDark else StatusRedBg,
                if (isDark) StatusRedFgDark else StatusRedFg,
                Icons.Default.WarningAmber,
              )
            }
          }
        }
        HorizontalDivider(color = MaterialTheme.colorScheme.outline.copy(alpha = 0.35f))
        Row(
          modifier = Modifier.fillMaxWidth(),
          horizontalArrangement = Arrangement.SpaceBetween,
          verticalAlignment = Alignment.CenterVertically,
        ) {
          Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
            val metaLine = listOf(item.categoryName, item.jurisdictionName).filter { it.isNotBlank() }.joinToString(" · ")
            Text(
              text = metaLine.ifBlank { "Grievance" },
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.onSurfaceVariant,
              maxLines = 1,
              overflow = TextOverflow.Ellipsis,
            )
            if (showOfficerMeta && (!item.requesterName.isNullOrBlank() || !item.slaDueAt.isNullOrBlank())) {
              Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(5.dp)) {
                Icon(Icons.Default.Schedule, contentDescription = null, modifier = Modifier.size(13.dp), tint = MaterialTheme.colorScheme.onSurfaceVariant)
                Text(
                  text = listOfNotNull(
                    item.requesterName,
                    item.slaDueAt?.let { "SLA ${formatShortDate(it)}" },
                  ).joinToString(" · "),
                  style = MaterialTheme.typography.labelSmall,
                  color = MaterialTheme.colorScheme.onSurfaceVariant,
                  maxLines = 1,
                  overflow = TextOverflow.Ellipsis,
                )
              }
            }
          }
          Icon(
            imageVector = Icons.AutoMirrored.Filled.KeyboardArrowRight,
            contentDescription = null,
            tint = MaterialTheme.colorScheme.onSurfaceVariant,
          )
        }
      }
    }
  }
}

@Composable
private fun MiniBadge(label: String, bg: Color, fg: Color, icon: ImageVector) {
  Surface(color = bg, shape = RoundedCornerShape(8.dp)) {
    Row(
      modifier = Modifier.padding(horizontal = 7.dp, vertical = 3.dp),
      verticalAlignment = Alignment.CenterVertically,
      horizontalArrangement = Arrangement.spacedBy(4.dp),
    ) {
      Icon(icon, contentDescription = null, tint = fg, modifier = Modifier.size(12.dp))
      Text(label, style = MaterialTheme.typography.labelSmall, color = fg)
    }
  }
}

@Composable
fun SectionHeader(
  eyebrow: String,
  title: String,
  actionLabel: String? = null,
  onAction: (() -> Unit)? = null,
) {
  Row(
    modifier = Modifier.fillMaxWidth().padding(top = 6.dp, bottom = 2.dp),
    horizontalArrangement = Arrangement.SpaceBetween,
    verticalAlignment = Alignment.Bottom,
  ) {
    Column(modifier = Modifier.weight(1f)) {
      Text(
        text = eyebrow.uppercase(),
        style = MaterialTheme.typography.labelSmall,
        color = MaterialTheme.colorScheme.primary,
        fontWeight = FontWeight.Bold,
      )
      Text(
        text = title,
        style = MaterialTheme.typography.titleLarge,
        color = MaterialTheme.colorScheme.onBackground,
      )
    }
    if (actionLabel != null && onAction != null) {
      TextButton(onClick = onAction) {
        Text(actionLabel)
      }
    }
  }
}

@Composable
fun EmptyStateCard(
  title: String,
  message: String,
  actionLabel: String? = null,
  onAction: (() -> Unit)? = null,
  modifier: Modifier = Modifier,
) {
  val cardShape = RoundedCornerShape(20.dp)
  Card(
    modifier = modifier
      .fillMaxWidth()
      .appCardShadow(elevation = 5.dp, shape = cardShape),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Column(
      modifier = Modifier.fillMaxWidth().padding(28.dp),
      horizontalAlignment = Alignment.CenterHorizontally,
      verticalArrangement = Arrangement.spacedBy(10.dp),
    ) {
      Box(
        modifier = Modifier
          .size(54.dp)
          .clip(RoundedCornerShape(18.dp))
          .background(MaterialTheme.colorScheme.primaryContainer.copy(alpha = 0.6f)),
        contentAlignment = Alignment.Center,
      ) {
        Icon(
          Icons.Outlined.Inbox,
          contentDescription = null,
          tint = MaterialTheme.colorScheme.primary,
          modifier = Modifier.size(28.dp),
        )
      }
      Text(title, style = MaterialTheme.typography.titleMedium, color = MaterialTheme.colorScheme.onSurface)
      Text(
        text = message,
        style = MaterialTheme.typography.bodyMedium,
        color = MaterialTheme.colorScheme.onSurfaceVariant,
      )
      if (actionLabel != null && onAction != null) {
        OutlinedButton(onClick = onAction, shape = RoundedCornerShape(12.dp)) { Text(actionLabel) }
      }
    }
  }
}

@Composable
fun LoadingStateCard(message: String = "Loading latest records…") {
  val cardShape = RoundedCornerShape(20.dp)
  Card(
    modifier = Modifier
      .fillMaxWidth()
      .appCardShadow(elevation = 5.dp, shape = cardShape),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Row(
      modifier = Modifier.fillMaxWidth().padding(22.dp),
      verticalAlignment = Alignment.CenterVertically,
      horizontalArrangement = Arrangement.spacedBy(16.dp),
    ) {
      CircularProgressIndicator(modifier = Modifier.size(24.dp), strokeWidth = 2.5.dp)
      Text(message, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
    }
  }
}

@Composable
fun <T> DropdownPickerField(
  label: String,
  selectedLabel: String,
  items: List<T>,
  itemLabel: (T) -> String,
  onSelect: (T) -> Unit,
  modifier: Modifier = Modifier,
  placeholder: String = "Select an option",
) {
  var expanded by remember { mutableStateOf(false) }
  Box(modifier = modifier.fillMaxWidth()) {
    OutlinedTextField(
      value = selectedLabel,
      onValueChange = {},
      readOnly = true,
      label = { Text(label) },
      placeholder = { Text(placeholder) },
      trailingIcon = { Icon(Icons.Default.ExpandMore, contentDescription = null) },
      modifier = Modifier.fillMaxWidth(),
      shape = RoundedCornerShape(12.dp),
    )
    Box(
      modifier = Modifier
        .matchParentSize()
        .clickable { expanded = true }
    )
    DropdownMenu(
      expanded = expanded,
      onDismissRequest = { expanded = false },
      modifier = Modifier.heightIn(max = 320.dp),
    ) {
      if (items.isEmpty()) {
        DropdownMenuItem(text = { Text("No options loaded") }, onClick = { expanded = false })
      } else {
        items.forEach { item ->
          DropdownMenuItem(
            text = { Text(itemLabel(item)) },
            onClick = {
              expanded = false
              onSelect(item)
            },
          )
        }
      }
    }
  }
}

@Composable
fun BarBreakdownCard(
  title: String,
  items: List<NamedMetric>,
  accentColor: Color = MaterialTheme.colorScheme.primary,
  formatLabel: (String) -> String = { it },
) {
  if (items.isEmpty()) return
  val maxVal = (items.maxOfOrNull { it.value } ?: 1).coerceAtLeast(1)
  val totalSum = items.sumOf { it.value }.coerceAtLeast(1)
  val cardShape = RoundedCornerShape(20.dp)
  Card(
    modifier = Modifier
      .fillMaxWidth()
      .appCardShadow(elevation = 6.dp, shape = cardShape),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
      Text(title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
      items.take(8).forEach { metric ->
        val sharePct = ((metric.value * 100f) / totalSum).toInt()
        Column(verticalArrangement = Arrangement.spacedBy(5.dp)) {
          Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
            Text(
              text = formatLabel(metric.name),
              style = MaterialTheme.typography.bodySmall,
              color = MaterialTheme.colorScheme.onSurface,
              maxLines = 1,
              overflow = TextOverflow.Ellipsis,
              modifier = Modifier.weight(1f),
            )
            Text(
              text = if (metric.secondary > 0) "${metric.value} (${metric.secondary} done)" else "${metric.value} · $sharePct%",
              style = MaterialTheme.typography.labelMedium,
              fontWeight = FontWeight.SemiBold,
              color = accentColor,
            )
          }
          Box(
            modifier = Modifier
              .fillMaxWidth()
              .height(8.dp)
              .clip(RoundedCornerShape(99.dp))
              .background(MaterialTheme.colorScheme.surfaceVariant),
          ) {
            Box(
              modifier = Modifier
                .fillMaxWidth(fraction = (metric.value.toFloat() / maxVal.toFloat()).coerceIn(0.06f, 1f))
                .height(8.dp)
                .clip(RoundedCornerShape(99.dp))
                .background(Brush.horizontalGradient(listOf(accentColor, accentColor.copy(alpha = 0.65f)))),
            )
          }
        }
      }
    }
  }
}

@Composable
fun TimelineSectionCard(
  title: String,
  entries: List<TimelineEntry>,
  emptyMessage: String = "Updates will appear here as the case progresses.",
) {
  val cardShape = RoundedCornerShape(20.dp)
  Card(
    modifier = Modifier
      .fillMaxWidth()
      .appCardShadow(elevation = 6.dp, shape = cardShape),
    shape = cardShape,
    colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
    border = appCardBorder(),
  ) {
    Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
      Text(title, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
      if (entries.isEmpty()) {
        Text(emptyMessage, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
      } else {
        entries.forEachIndexed { idx, entry ->
          Row(horizontalArrangement = Arrangement.spacedBy(12.dp), verticalAlignment = Alignment.Top) {
            Column(horizontalAlignment = Alignment.CenterHorizontally) {
              Box(
                modifier = Modifier
                  .padding(top = 4.dp)
                  .size(11.dp)
                  .clip(CircleShape)
                  .background(if (idx == 0) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.primary.copy(alpha = 0.55f)),
              )
              if (idx < entries.lastIndex) {
                Box(
                  modifier = Modifier
                    .width(2.dp)
                    .height(28.dp)
                    .background(MaterialTheme.colorScheme.outline.copy(alpha = 0.45f)),
                )
              }
            }
            Column(modifier = Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
              Text(entry.message, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurface)
              Text(
                text = listOfNotNull(
                  entry.status?.let { formatStatusLabel(it) },
                  entry.createdAt?.let { formatShortDate(it) },
                ).joinToString(" · "),
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
              )
            }
          }
        }
      }
    }
  }
}

@Composable
fun ServerConfigDialog(
  currentUrl: String,
  onDismiss: () -> Unit,
  onSave: (String) -> Unit,
) {
  var url by remember(currentUrl) { mutableStateOf(currentUrl) }
  AlertDialog(
    onDismissRequest = onDismiss,
    title = { Text("Server Connection") },
    text = {
      Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        Text(
          text = "Enter your Grievance API base URL (e.g. http://147.93.155.185:8081/api/v1 or https://api.example.gov.in/api/v1).",
          style = MaterialTheme.typography.bodySmall,
          color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
        OutlinedTextField(
          value = url,
          onValueChange = { url = it },
          label = { Text("API Base URL") },
          singleLine = true,
          modifier = Modifier.fillMaxWidth().testTag("server_url_input"),
        )
      }
    },
    confirmButton = {
      TextButton(
        onClick = {
          onSave(url)
          onDismiss()
        },
        modifier = Modifier.testTag("server_url_save"),
      ) { Text("Save") }
    },
    dismissButton = {
      TextButton(onClick = onDismiss) { Text("Cancel") }
    },
  )
}

data class AppTopTabItem(
  val key: String,
  val label: String,
  val count: Int? = null,
)

@Composable
fun AppTopTabBar(
  tabs: List<AppTopTabItem>,
  selectedIndex: Int,
  onSelect: (Int) -> Unit,
  modifier: Modifier = Modifier,
  testTagPrefix: String = "top_tab",
) {
  val safeIndex = selectedIndex.coerceIn(0, (tabs.size - 1).coerceAtLeast(0))
  Surface(
    color = MaterialTheme.colorScheme.surface,
    shadowElevation = 3.dp,
    modifier = modifier.fillMaxWidth(),
  ) {
    Column {
      ScrollableTabRow(
        selectedTabIndex = safeIndex,
        edgePadding = 12.dp,
        containerColor = MaterialTheme.colorScheme.surface,
        contentColor = MaterialTheme.colorScheme.primary,
        divider = {},
        indicator = { tabPositions ->
          if (safeIndex < tabPositions.size) {
            TabRowDefaults.SecondaryIndicator(
              modifier = Modifier.tabIndicatorOffset(tabPositions[safeIndex]),
              height = 3.dp,
              color = MaterialTheme.colorScheme.primary,
            )
          }
        },
      ) {
        tabs.forEachIndexed { idx, tab ->
          val selected = idx == safeIndex
          Tab(
            selected = selected,
            onClick = { onSelect(idx) },
            modifier = Modifier.testTag("${testTagPrefix}_${tab.key}"),
            text = {
              Row(
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(6.dp),
              ) {
                Text(
                  text = tab.label,
                  maxLines = 1,
                  fontWeight = if (selected) FontWeight.Bold else FontWeight.Medium,
                  color = if (selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurfaceVariant,
                )
                if (tab.count != null) {
                  Surface(
                    shape = RoundedCornerShape(999.dp),
                    color = if (selected) MaterialTheme.colorScheme.primaryContainer else MaterialTheme.colorScheme.surfaceVariant,
                  ) {
                    Text(
                      text = tab.count.toString(),
                      style = MaterialTheme.typography.labelSmall,
                      fontWeight = FontWeight.Bold,
                      color = if (selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurfaceVariant,
                      modifier = Modifier.padding(horizontal = 6.dp, vertical = 1.dp),
                    )
                  }
                }
              }
            },
          )
        }
      }
      HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline.copy(alpha = 0.45f))
    }
  }
}

@Composable
fun CollapsibleSearchFilterSortBar(
  summaryText: String,
  searchQuery: String,
  onSearchQueryChange: (String) -> Unit,
  searchPlaceholder: String = "Search…",
  onSearchSubmit: (() -> Unit)? = null,
  activeFilterCount: Int = 0,
  sortOptions: List<Pair<String, String>> = emptyList(),
  selectedSort: String = sortOptions.firstOrNull()?.first ?: "",
  defaultSort: String = sortOptions.firstOrNull()?.first ?: "",
  onSelectSort: ((String) -> Unit)? = null,
  onResetAll: () -> Unit,
  modifier: Modifier = Modifier,
  testTagPrefix: String = "filter_bar",
  trailingExtra: (@Composable () -> Unit)? = null,
  filterContent: (@Composable () -> Unit)? = null,
) {
  var searchOpen by remember { mutableStateOf(false) }
  var filterOpen by remember { mutableStateOf(false) }
  var sortOpen by remember { mutableStateOf(false) }

  val hasSortChanged = sortOptions.isNotEmpty() && selectedSort.isNotBlank() && selectedSort != defaultSort
  val hasAnyActive = searchQuery.isNotBlank() || activeFilterCount > 0 || hasSortChanged
  val barShape = RoundedCornerShape(16.dp)

  Column(modifier = modifier.fillMaxWidth(), verticalArrangement = Arrangement.spacedBy(8.dp)) {
    Surface(
      shape = barShape,
      color = MaterialTheme.colorScheme.surface,
      border = appCardBorder(),
      modifier = Modifier
        .fillMaxWidth()
        .appCardShadow(elevation = 4.dp, shape = barShape),
    ) {
      Row(
        modifier = Modifier
          .fillMaxWidth()
          .padding(start = 14.dp, end = 6.dp, top = 4.dp, bottom = 4.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(4.dp),
      ) {
        Text(
          text = summaryText,
          style = MaterialTheme.typography.labelLarge,
          color = MaterialTheme.colorScheme.onSurfaceVariant,
          maxLines = 1,
          overflow = TextOverflow.Ellipsis,
          modifier = Modifier.weight(1f),
        )

        // Search icon trigger
        val searchActive = searchOpen || searchQuery.isNotBlank()
        IconButton(
          onClick = {
            searchOpen = !searchOpen
            if (searchOpen) {
              filterOpen = false
              sortOpen = false
            }
          },
          colors = IconButtonDefaults.iconButtonColors(
            containerColor = if (searchActive) MaterialTheme.colorScheme.primaryContainer else Color.Transparent,
            contentColor = if (searchActive) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurfaceVariant,
          ),
          modifier = Modifier.testTag("${testTagPrefix}_search_toggle"),
        ) {
          Icon(Icons.Default.Search, contentDescription = "Toggle search")
        }

        // Filter icon trigger
        if (filterContent != null) {
          val filterActive = filterOpen || activeFilterCount > 0
          IconButton(
            onClick = {
              filterOpen = !filterOpen
              if (filterOpen) {
                searchOpen = false
                sortOpen = false
              }
            },
            colors = IconButtonDefaults.iconButtonColors(
              containerColor = if (filterActive) MaterialTheme.colorScheme.primaryContainer else Color.Transparent,
              contentColor = if (filterActive) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurfaceVariant,
            ),
            modifier = Modifier.testTag("${testTagPrefix}_filter_toggle"),
          ) {
            if (activeFilterCount > 0) {
              BadgedBox(badge = { Badge { Text(activeFilterCount.toString()) } }) {
                Icon(Icons.Default.FilterList, contentDescription = "Toggle filters")
              }
            } else {
              Icon(Icons.Default.FilterList, contentDescription = "Toggle filters")
            }
          }
        }

        // Sort icon trigger
        if (sortOptions.isNotEmpty() && onSelectSort != null) {
          val sortActive = sortOpen || hasSortChanged
          IconButton(
            onClick = {
              sortOpen = !sortOpen
              if (sortOpen) {
                searchOpen = false
                filterOpen = false
              }
            },
            colors = IconButtonDefaults.iconButtonColors(
              containerColor = if (sortActive) MaterialTheme.colorScheme.primaryContainer else Color.Transparent,
              contentColor = if (sortActive) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurfaceVariant,
            ),
            modifier = Modifier.testTag("${testTagPrefix}_sort_toggle"),
          ) {
            Icon(Icons.AutoMirrored.Filled.Sort, contentDescription = "Toggle sort options")
          }
        }

        // Icon-only Reset / Clear Filters button
        if (hasAnyActive) {
          IconButton(
            onClick = {
              onResetAll()
              searchOpen = false
              filterOpen = false
              sortOpen = false
            },
            colors = IconButtonDefaults.iconButtonColors(
              containerColor = MaterialTheme.colorScheme.errorContainer.copy(alpha = 0.75f),
              contentColor = MaterialTheme.colorScheme.error,
            ),
            modifier = Modifier.testTag("${testTagPrefix}_reset_btn"),
          ) {
            Icon(Icons.Default.FilterAltOff, contentDescription = "Reset filters")
          }
        }

        trailingExtra?.invoke()
      }
    }

    // Expandable Search Panel
    AnimatedVisibility(
      visible = searchOpen,
      enter = fadeIn() + expandVertically(),
      exit = fadeOut() + shrinkVertically(),
    ) {
      Card(
        shape = RoundedCornerShape(16.dp),
        colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
        border = appCardBorder(MaterialTheme.colorScheme.primary),
        modifier = Modifier
          .fillMaxWidth()
          .appCardShadow(elevation = 5.dp, shape = RoundedCornerShape(16.dp)),
      ) {
        Row(
          modifier = Modifier.fillMaxWidth().padding(10.dp),
          verticalAlignment = Alignment.CenterVertically,
          horizontalArrangement = Arrangement.spacedBy(8.dp),
        ) {
          OutlinedTextField(
            value = searchQuery,
            onValueChange = onSearchQueryChange,
            placeholder = { Text(searchPlaceholder) },
            leadingIcon = { Icon(Icons.Default.Search, contentDescription = null) },
            trailingIcon = {
              if (searchQuery.isNotEmpty()) {
                IconButton(onClick = { onSearchQueryChange("") }) {
                  Icon(Icons.Default.Close, contentDescription = "Clear search text")
                }
              }
            },
            singleLine = true,
            shape = RoundedCornerShape(12.dp),
            modifier = Modifier.weight(1f).testTag("${testTagPrefix}_search_input"),
          )
          if (onSearchSubmit != null) {
            IconButton(
              onClick = onSearchSubmit,
              colors = IconButtonDefaults.iconButtonColors(
                containerColor = MaterialTheme.colorScheme.primary,
                contentColor = MaterialTheme.colorScheme.onPrimary,
              ),
              modifier = Modifier.testTag("${testTagPrefix}_search_submit"),
            ) {
              Icon(Icons.Default.Search, contentDescription = "Run search")
            }
          }
        }
      }
    }

    // Expandable Filter Panel
    if (filterContent != null) {
      AnimatedVisibility(
        visible = filterOpen,
        enter = fadeIn() + expandVertically(),
        exit = fadeOut() + shrinkVertically(),
      ) {
        Card(
          shape = RoundedCornerShape(16.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(MaterialTheme.colorScheme.primary),
          modifier = Modifier
            .fillMaxWidth()
            .appCardShadow(elevation = 5.dp, shape = RoundedCornerShape(16.dp)),
        ) {
          Column(
            modifier = Modifier.fillMaxWidth().padding(12.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp),
          ) {
            filterContent()
          }
        }
      }
    }

    // Expandable Sort Panel
    if (sortOptions.isNotEmpty() && onSelectSort != null) {
      AnimatedVisibility(
        visible = sortOpen,
        enter = fadeIn() + expandVertically(),
        exit = fadeOut() + shrinkVertically(),
      ) {
        Card(
          shape = RoundedCornerShape(16.dp),
          colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.surface),
          border = appCardBorder(MaterialTheme.colorScheme.primary),
          modifier = Modifier
            .fillMaxWidth()
            .appCardShadow(elevation = 5.dp, shape = RoundedCornerShape(16.dp)),
        ) {
          Column(
            modifier = Modifier.fillMaxWidth().padding(12.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp),
          ) {
            Text("SORT BY", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
            Row(
              modifier = Modifier.fillMaxWidth().horizontalScroll(rememberScrollState()),
              horizontalArrangement = Arrangement.spacedBy(8.dp),
            ) {
              sortOptions.forEach { (key, label) ->
                FilterChip(
                  selected = selectedSort == key,
                  onClick = { onSelectSort(key) },
                  label = { Text(label) },
                  modifier = Modifier.testTag("${testTagPrefix}_sort_$key"),
                )
              }
            }
          }
        }
      }
    }
  }
}

