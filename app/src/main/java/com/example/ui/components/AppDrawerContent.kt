package com.example.ui.components

import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.expandVertically
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.shrinkVertically
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Assignment
import androidx.compose.material.icons.automirrored.filled.HelpOutline
import androidx.compose.material.icons.automirrored.filled.Login
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.filled.AccountBalance
import androidx.compose.material.icons.filled.Assessment
import androidx.compose.material.icons.filled.Balance
import androidx.compose.material.icons.filled.Campaign
import androidx.compose.material.icons.filled.DarkMode
import androidx.compose.material.icons.filled.Dashboard
import androidx.compose.material.icons.filled.ExpandLess
import androidx.compose.material.icons.filled.ExpandMore
import androidx.compose.material.icons.filled.FolderCopy
import androidx.compose.material.icons.filled.FolderOpen
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.Home
import androidx.compose.material.icons.filled.LightMode
import androidx.compose.material.icons.filled.LocalShipping
import androidx.compose.material.icons.filled.Notifications
import androidx.compose.material.icons.filled.Person
import androidx.compose.material.icons.filled.PostAdd
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.Shield
import androidx.compose.material.icons.filled.SupportAgent
import androidx.compose.material.icons.filled.Workspaces
import androidx.compose.material3.Badge
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalDrawerSheet
import androidx.compose.material3.NavigationDrawerItem
import androidx.compose.material3.NavigationDrawerItemDefaults
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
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
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.example.data.model.ActorType
import com.example.data.model.SessionState
import com.example.ui.theme.HeroTealEnd
import com.example.ui.theme.HeroTealStart
import com.example.ui.theme.OfficerNavyEnd
import com.example.ui.theme.OfficerNavyStart
import com.example.ui.viewmodel.AppScreen

private data class DrawerSubMenuItem(
  val label: String,
  val selected: Boolean,
  val testTag: String,
  val onClick: () -> Unit,
)

@Composable
fun AppDrawerContent(
  session: SessionState?,
  currentScreen: AppScreen,
  officerQueueKind: String,
  screenTabs: Map<String, Int>,
  isOnline: Boolean,
  isDarkTheme: Boolean,
  unreadNotifications: Int,
  cachedCaseCount: Int,
  onToggleTheme: () -> Unit,
  onNavigateRoot: (AppScreen) -> Unit,
  onNavigateRootWithTab: (AppScreen, String, Int) -> Unit,
  onNavigateScreen: (AppScreen) -> Unit,
  onNavigateScreenWithTab: (AppScreen, String, Int) -> Unit,
  onOpenOfficerQueue: (String) -> Unit,
  onOpenAuth: (Boolean) -> Unit,
  onLogout: () -> Unit,
  onCloseDrawer: () -> Unit,
) {
  val isInternal = session?.actorType == ActorType.INTERNAL
  val headerBrush = if (isInternal) {
    Brush.linearGradient(listOf(OfficerNavyStart, OfficerNavyEnd))
  } else {
    Brush.linearGradient(listOf(HeroTealStart, HeroTealEnd))
  }

  fun activeTab(key: String): Int = screenTabs[key] ?: 0

  ModalDrawerSheet(
    drawerContainerColor = MaterialTheme.colorScheme.surface,
    modifier = Modifier.testTag("app_navigation_drawer"),
  ) {
    Column(
      modifier = Modifier
        .fillMaxWidth()
        .verticalScroll(rememberScrollState()),
    ) {
      // Rich Gradient Profile / Brand Header
      Box(
        modifier = Modifier
          .fillMaxWidth()
          .background(headerBrush)
          .padding(horizontal = 20.dp, vertical = 22.dp),
      ) {
        Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
          Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically,
          ) {
            Box(
              modifier = Modifier
                .size(48.dp)
                .clip(CircleShape)
                .background(Color.White.copy(alpha = 0.2f)),
              contentAlignment = Alignment.Center,
            ) {
              val initials = session?.user?.fullName
                ?.split(" ")
                ?.filter { it.isNotBlank() }
                ?.take(2)
                ?.joinToString("") { it.first().uppercaseChar().toString() }
                ?.ifBlank { "GR" }
              if (initials != null) {
                Text(
                  text = initials,
                  style = MaterialTheme.typography.titleMedium,
                  color = Color.White,
                  fontWeight = FontWeight.Bold,
                )
              } else {
                Icon(Icons.Default.AccountBalance, contentDescription = null, tint = Color.White)
              }
            }

            // Quick Theme Toggle Pill inside Drawer Header
            Surface(
              onClick = onToggleTheme,
              color = Color.White.copy(alpha = 0.18f),
              shape = RoundedCornerShape(999.dp),
              modifier = Modifier.testTag("drawer_theme_toggle"),
            ) {
              Row(
                modifier = Modifier.padding(horizontal = 10.dp, vertical = 6.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(5.dp),
              ) {
                Icon(
                  imageVector = if (isDarkTheme) Icons.Default.LightMode else Icons.Default.DarkMode,
                  contentDescription = "Switch theme",
                  tint = Color.White,
                  modifier = Modifier.size(16.dp),
                )
                Text(
                  text = if (isDarkTheme) "Light" else "Dark",
                  style = MaterialTheme.typography.labelSmall,
                  color = Color.White,
                  fontWeight = FontWeight.SemiBold,
                )
              }
            }
          }

          Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
            Text(
              text = session?.user?.fullName?.ifBlank { "Grievance Portal" } ?: "Grievance Portal",
              style = MaterialTheme.typography.titleMedium,
              color = Color.White,
              fontWeight = FontWeight.Bold,
              maxLines = 1,
              overflow = TextOverflow.Ellipsis,
            )
            Text(
              text = when {
                isInternal -> listOfNotNull(
                  session?.user?.designationName,
                  session?.user?.jurisdictionName,
                ).joinToString(" · ").ifBlank { "Officer Command Workspace" }
                session != null -> session.user.mobile ?: session.user.email ?: "Citizen Account"
                else -> "Citizen Redressal & Tracking"
              },
              style = MaterialTheme.typography.bodySmall,
              color = Color.White.copy(alpha = 0.85f),
              maxLines = 1,
              overflow = TextOverflow.Ellipsis,
            )
          }

          Row(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalAlignment = Alignment.CenterVertically) {
            Surface(
              color = if (isOnline) Color(0xFF10B981).copy(alpha = 0.25f) else Color(0xFFF59E0B).copy(alpha = 0.28f),
              shape = RoundedCornerShape(999.dp),
            ) {
              Row(
                modifier = Modifier.padding(horizontal = 8.dp, vertical = 3.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(5.dp),
              ) {
                Box(
                  modifier = Modifier
                    .size(7.dp)
                    .clip(CircleShape)
                    .background(if (isOnline) Color(0xFF6EE7B7) else Color(0xFFFCD34D)),
                )
                Text(
                  text = if (isOnline) "Online" else "Offline Cache",
                  style = MaterialTheme.typography.labelSmall,
                  color = Color.White,
                )
              }
            }
            if (cachedCaseCount > 0) {
              Text(
                text = "$cachedCaseCount cached",
                style = MaterialTheme.typography.labelSmall,
                color = Color.White.copy(alpha = 0.78f),
              )
            }
          }
        }
      }

      Spacer(Modifier.height(10.dp))

      if (isInternal && session != null) {
        // ---- OFFICER SIDEBAR (ZERO ADMIN LINKS, COLLAPSIBLE SUBMENUS FOR ALL TABBED PAGES) ----
        DrawerSectionLabel("OFFICER WORKSPACE")

        ExpandableDrawerNavGroup(
          label = "Command Dashboard",
          icon = Icons.Default.Dashboard,
          selected = currentScreen == AppScreen.OfficerDashboard,
          testTag = "drawer_officer_dashboard",
          onClickMain = {
            onCloseDrawer()
            onNavigateRootWithTab(AppScreen.OfficerDashboard, "officer_dashboard", 0)
          },
          subItems = listOf("Overview", "Analytics", "Workload", "Recent Cases").mapIndexed { idx, tabLabel ->
            DrawerSubMenuItem(
              label = tabLabel,
              selected = currentScreen == AppScreen.OfficerDashboard && activeTab("officer_dashboard") == idx,
              testTag = "drawer_dashboard_tab_$idx",
              onClick = {
                onCloseDrawer()
                onNavigateRootWithTab(AppScreen.OfficerDashboard, "officer_dashboard", idx)
              },
            )
          },
        )

        val queueSubItems = buildList {
          add(
            DrawerSubMenuItem(
              label = "Assigned to Me",
              selected = currentScreen == AppScreen.OfficerQueue && officerQueueKind == "assigned",
              testTag = "drawer_queue_assigned",
              onClick = {
                onCloseDrawer()
                onOpenOfficerQueue("assigned")
              },
            ),
          )
          if (session.hasAnyPermission("CASE_VIEW_JURISDICTION", "CASE_VIEW_STATE", "CASE_VIEW_ALL")) {
            add(
              DrawerSubMenuItem(
                label = "Jurisdiction",
                selected = currentScreen == AppScreen.OfficerQueue && officerQueueKind == "jurisdiction",
                testTag = "drawer_queue_jurisdiction",
                onClick = {
                  onCloseDrawer()
                  onOpenOfficerQueue("jurisdiction")
                },
              ),
            )
          }
          add(
            DrawerSubMenuItem(
              label = "Escalated",
              selected = currentScreen == AppScreen.OfficerQueue && officerQueueKind == "escalated",
              testTag = "drawer_queue_escalated",
              onClick = {
                onCloseDrawer()
                onOpenOfficerQueue("escalated")
              },
            ),
          )
          add(
            DrawerSubMenuItem(
              label = "Near SLA",
              selected = currentScreen == AppScreen.OfficerQueue && officerQueueKind == "sla-warning",
              testTag = "drawer_queue_sla_warning",
              onClick = {
                onCloseDrawer()
                onOpenOfficerQueue("sla-warning")
              },
            ),
          )
          add(
            DrawerSubMenuItem(
              label = "SLA Breached",
              selected = currentScreen == AppScreen.OfficerQueue && officerQueueKind == "sla_breached",
              testTag = "drawer_queue_sla",
              onClick = {
                onCloseDrawer()
                onOpenOfficerQueue("sla_breached")
              },
            ),
          )
          if (session.hasAnyPermission("CASE_VIEW_ALL", "CASE_VIEW_STATE", "CASE_VIEW_JURISDICTION")) {
            add(
              DrawerSubMenuItem(
                label = "All Grievances",
                selected = currentScreen == AppScreen.OfficerQueue && officerQueueKind == "all",
                testTag = "drawer_queue_all",
                onClick = {
                  onCloseDrawer()
                  onOpenOfficerQueue("all")
                },
              ),
            )
          }
        }

        ExpandableDrawerNavGroup(
          label = "Grievances",
          icon = Icons.AutoMirrored.Filled.Assignment,
          selected = currentScreen == AppScreen.OfficerQueue,
          testTag = "drawer_grievances_group",
          onClickMain = {
            onCloseDrawer()
            onOpenOfficerQueue(officerQueueKind)
          },
          subItems = queueSubItems,
        )

        if (session.hasAnyPermission("HEARING_VIEW", "CASEMGMT_VIEW_ASSIGNED", "CASEMGMT_VIEW_JURISDICTION", "CASEMGMT_VIEW_STATE")) {
          ExpandableDrawerNavGroup(
            label = "Hearings & Legal Cases",
            icon = Icons.Default.Gavel,
            selected = currentScreen == AppScreen.OperationWorkspace("hearings"),
            testTag = "drawer_ops_hearings",
            onClickMain = {
              onCloseDrawer()
              onNavigateRootWithTab(AppScreen.OperationWorkspace("hearings"), "hearings", 0)
            },
            subItems = listOf("Cause List", "Legal Cases").mapIndexed { idx, tabLabel ->
              DrawerSubMenuItem(
                label = tabLabel,
                selected = currentScreen == AppScreen.OperationWorkspace("hearings") && activeTab("hearings") == idx,
                testTag = "drawer_hearings_tab_$idx",
                onClick = {
                  onCloseDrawer()
                  onNavigateRootWithTab(AppScreen.OperationWorkspace("hearings"), "hearings", idx)
                },
              )
            },
          )
        }

        HorizontalDivider(modifier = Modifier.padding(vertical = 8.dp, horizontal = 16.dp), color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
        DrawerSectionLabel("OPERATIONS MODULES")
        DrawerNavRow(
          label = "Operations Hub",
          icon = Icons.Default.Workspaces,
          selected = currentScreen == AppScreen.OfficerOperations,
          testTag = "drawer_ops_hub",
          onClick = {
            onCloseDrawer()
            onNavigateRoot(AppScreen.OfficerOperations)
          },
        )
        if (session.hasPermission("CASE_CREATE_HELPDESK")) {
          DrawerNavRow(
            label = "Helpdesk Intake",
            icon = Icons.Default.SupportAgent,
            selected = currentScreen == AppScreen.HelpdeskIntake,
            testTag = "drawer_ops_helpdesk",
            onClick = {
              onCloseDrawer()
              onNavigateScreen(AppScreen.HelpdeskIntake)
            },
          )
        }
        if (session.hasAnyPermission("NOTICE_VIEW_ASSIGNED", "NOTICE_VIEW_JURISDICTION", "NOTICE_VIEW_STATE", "NOTICE_CREATE")) {
          ExpandableDrawerNavGroup(
            label = "Notice Management",
            icon = Icons.Default.Campaign,
            selected = currentScreen == AppScreen.OperationWorkspace("notices"),
            testTag = "drawer_ops_notices",
            onClickMain = {
              onCloseDrawer()
              onNavigateScreenWithTab(AppScreen.OperationWorkspace("notices"), "notices", 0)
            },
            subItems = listOf("All", "Draft", "Generated", "Issued", "Cancelled", "Templates").mapIndexed { idx, tabLabel ->
              DrawerSubMenuItem(
                label = tabLabel,
                selected = currentScreen == AppScreen.OperationWorkspace("notices") && activeTab("notices") == idx,
                testTag = "drawer_notices_tab_$idx",
                onClick = {
                  onCloseDrawer()
                  onNavigateScreenWithTab(AppScreen.OperationWorkspace("notices"), "notices", idx)
                },
              )
            },
          )
        }
        if (session.hasAnyPermission("FILE_MOVEMENT_VIEW", "FILE_MOVEMENT_MANAGE")) {
          ExpandableDrawerNavGroup(
            label = "File Movements",
            icon = Icons.Default.LocalShipping,
            selected = currentScreen == AppScreen.OperationWorkspace("movements"),
            testTag = "drawer_ops_movements",
            onClickMain = {
              onCloseDrawer()
              onNavigateScreenWithTab(AppScreen.OperationWorkspace("movements"), "movements", 0)
            },
            subItems = listOf("All", "In Transit", "Received", "Returned").mapIndexed { idx, tabLabel ->
              DrawerSubMenuItem(
                label = tabLabel,
                selected = currentScreen == AppScreen.OperationWorkspace("movements") && activeTab("movements") == idx,
                testTag = "drawer_movements_tab_$idx",
                onClick = {
                  onCloseDrawer()
                  onNavigateScreenWithTab(AppScreen.OperationWorkspace("movements"), "movements", idx)
                },
              )
            },
          )
        }
        if (session.hasAnyPermission("DOC_REPO_VIEW_ASSIGNED", "DOC_REPO_VIEW_JURISDICTION", "DOC_REPO_VIEW_STATE", "DOC_REPO_UPLOAD")) {
          ExpandableDrawerNavGroup(
            label = "Document Repository",
            icon = Icons.Default.FolderCopy,
            selected = currentScreen == AppScreen.OperationWorkspace("repository"),
            testTag = "drawer_ops_repository",
            onClickMain = {
              onCloseDrawer()
              onNavigateScreenWithTab(AppScreen.OperationWorkspace("repository"), "repository", 0)
            },
            subItems = listOf("All", "Internal", "Public", "Restricted").mapIndexed { idx, tabLabel ->
              DrawerSubMenuItem(
                label = tabLabel,
                selected = currentScreen == AppScreen.OperationWorkspace("repository") && activeTab("repository") == idx,
                testTag = "drawer_repository_tab_$idx",
                onClick = {
                  onCloseDrawer()
                  onNavigateScreenWithTab(AppScreen.OperationWorkspace("repository"), "repository", idx)
                },
              )
            },
          )
        }
        if (session.modules.legalManagement && session.hasAnyPermission("LEGAL_VIEW_ASSIGNED", "LEGAL_VIEW_JURISDICTION", "LEGAL_VIEW_STATE")) {
          ExpandableDrawerNavGroup(
            label = "Legal Management",
            icon = Icons.Default.Balance,
            selected = currentScreen == AppScreen.OperationWorkspace("legal"),
            testTag = "drawer_ops_legal",
            onClickMain = {
              onCloseDrawer()
              onNavigateScreenWithTab(AppScreen.OperationWorkspace("legal"), "legal", 0)
            },
            subItems = listOf("Overview", "Cases", "Pending Actions", "Advisers").mapIndexed { idx, tabLabel ->
              DrawerSubMenuItem(
                label = tabLabel,
                selected = currentScreen == AppScreen.OperationWorkspace("legal") && activeTab("legal") == idx,
                testTag = "drawer_legal_tab_$idx",
                onClick = {
                  onCloseDrawer()
                  onNavigateScreenWithTab(AppScreen.OperationWorkspace("legal"), "legal", idx)
                },
              )
            },
          )
        }
        if (session.modules.complianceManagement && session.hasAnyPermission("COMPLIANCE_VIEW_ASSIGNED", "COMPLIANCE_VIEW_JURISDICTION", "COMPLIANCE_VIEW_STATE")) {
          ExpandableDrawerNavGroup(
            label = "Compliance & Contempt",
            icon = Icons.Default.Shield,
            selected = currentScreen == AppScreen.OperationWorkspace("compliance"),
            testTag = "drawer_ops_compliance",
            onClickMain = {
              onCloseDrawer()
              onNavigateScreenWithTab(AppScreen.OperationWorkspace("compliance"), "compliance", 0)
            },
            subItems = listOf("All", "Active", "Overdue", "Escalated", "Contempt").mapIndexed { idx, tabLabel ->
              DrawerSubMenuItem(
                label = tabLabel,
                selected = currentScreen == AppScreen.OperationWorkspace("compliance") && activeTab("compliance") == idx,
                testTag = "drawer_compliance_tab_$idx",
                onClick = {
                  onCloseDrawer()
                  onNavigateScreenWithTab(AppScreen.OperationWorkspace("compliance"), "compliance", idx)
                },
              )
            },
          )
        }
        if (session.hasAnyPermission("REPORT_VIEW", "REPORT_EXPORT")) {
          ExpandableDrawerNavGroup(
            label = "Reports & MIS",
            icon = Icons.Default.Assessment,
            selected = currentScreen == AppScreen.OperationWorkspace("reports"),
            testTag = "drawer_ops_reports",
            onClickMain = {
              onCloseDrawer()
              onNavigateScreenWithTab(AppScreen.OperationWorkspace("reports"), "reports", 0)
            },
            subItems = listOf("MIS Analytics", "Case Summary", "Breakdowns", "Schedules").mapIndexed { idx, tabLabel ->
              DrawerSubMenuItem(
                label = tabLabel,
                selected = currentScreen == AppScreen.OperationWorkspace("reports") && activeTab("reports") == idx,
                testTag = "drawer_reports_tab_$idx",
                onClick = {
                  onCloseDrawer()
                  onNavigateScreenWithTab(AppScreen.OperationWorkspace("reports"), "reports", idx)
                },
              )
            },
          )
        }
      } else {
        // ---- CITIZEN / GUEST SIDEBAR (COLLAPSIBLE SUBMENUS FOR ALL TABBED PAGES) ----
        DrawerSectionLabel("CITIZEN PORTAL")

        ExpandableDrawerNavGroup(
          label = "Home",
          icon = Icons.Default.Home,
          selected = currentScreen == AppScreen.Home,
          testTag = "drawer_home",
          onClickMain = {
            onCloseDrawer()
            onNavigateRootWithTab(AppScreen.Home, "citizen_home", 0)
          },
          subItems = listOf("Overview", "Portal & Notices", "How It Works").mapIndexed { idx, tabLabel ->
            DrawerSubMenuItem(
              label = tabLabel,
              selected = currentScreen == AppScreen.Home && activeTab("citizen_home") == idx,
              testTag = "drawer_home_tab_$idx",
              onClick = {
                onCloseDrawer()
                onNavigateRootWithTab(AppScreen.Home, "citizen_home", idx)
              },
            )
          },
        )

        DrawerNavRow(
          label = "Submit Grievance",
          icon = Icons.Default.PostAdd,
          selected = currentScreen == AppScreen.SubmitGrievance,
          testTag = "drawer_submit",
          onClick = {
            onCloseDrawer()
            if (session == null) onOpenAuth(false) else onNavigateScreen(AppScreen.SubmitGrievance)
          },
        )
        DrawerNavRow(
          label = "Track Grievance",
          icon = Icons.Default.Search,
          selected = currentScreen == AppScreen.TrackGrievance,
          testTag = "drawer_track",
          onClick = {
            onCloseDrawer()
            onNavigateRoot(AppScreen.TrackGrievance)
          },
        )

        ExpandableDrawerNavGroup(
          label = "My Grievances",
          icon = Icons.Default.FolderOpen,
          selected = currentScreen == AppScreen.CitizenCases,
          testTag = "drawer_my_cases",
          onClickMain = {
            onCloseDrawer()
            if (session == null) onOpenAuth(false) else onNavigateRootWithTab(AppScreen.CitizenCases, "citizen_cases", 0)
          },
          subItems = listOf("All", "Active", "Resolved", "Closed").mapIndexed { idx, tabLabel ->
            DrawerSubMenuItem(
              label = tabLabel,
              selected = currentScreen == AppScreen.CitizenCases && activeTab("citizen_cases") == idx,
              testTag = "drawer_cases_tab_$idx",
              onClick = {
                onCloseDrawer()
                if (session == null) onOpenAuth(false) else onNavigateRootWithTab(AppScreen.CitizenCases, "citizen_cases", idx)
              },
            )
          },
        )

        ExpandableDrawerNavGroup(
          label = "Help & Guide",
          icon = Icons.AutoMirrored.Filled.HelpOutline,
          selected = currentScreen == AppScreen.Help,
          testTag = "drawer_help",
          onClickMain = {
            onCloseDrawer()
            onNavigateScreenWithTab(AppScreen.Help, "citizen_help", 0)
          },
          subItems = listOf("FAQ", "How It Works", "Helpline & Office").mapIndexed { idx, tabLabel ->
            DrawerSubMenuItem(
              label = tabLabel,
              selected = currentScreen == AppScreen.Help && activeTab("citizen_help") == idx,
              testTag = "drawer_help_tab_$idx",
              onClick = {
                onCloseDrawer()
                onNavigateScreenWithTab(AppScreen.Help, "citizen_help", idx)
              },
            )
          },
        )
      }

      HorizontalDivider(modifier = Modifier.padding(vertical = 8.dp, horizontal = 16.dp), color = MaterialTheme.colorScheme.outline.copy(alpha = 0.4f))
      DrawerSectionLabel("ACCOUNT & SETTINGS")

      if (session != null) {
        ExpandableDrawerNavGroup(
          label = "Notifications",
          icon = Icons.Default.Notifications,
          selected = currentScreen == AppScreen.Notifications,
          badgeCount = unreadNotifications,
          testTag = "drawer_notifications",
          onClickMain = {
            onCloseDrawer()
            onNavigateScreenWithTab(AppScreen.Notifications, "notifications", 0)
          },
          subItems = listOf("All", "Unread", "In-App", "Email", "SMS").mapIndexed { idx, tabLabel ->
            DrawerSubMenuItem(
              label = tabLabel,
              selected = currentScreen == AppScreen.Notifications && activeTab("notifications") == idx,
              testTag = "drawer_notifications_tab_$idx",
              onClick = {
                onCloseDrawer()
                onNavigateScreenWithTab(AppScreen.Notifications, "notifications", idx)
              },
            )
          },
        )
      }

      DrawerNavRow(
        label = "Settings & Profile",
        icon = Icons.Default.Person,
        selected = currentScreen == AppScreen.Profile,
        testTag = "drawer_profile",
        onClick = {
          onCloseDrawer()
          onNavigateRoot(AppScreen.Profile)
        },
      )

      if (session == null) {
        DrawerNavRow(
          label = "Citizen Sign In (OTP)",
          icon = Icons.AutoMirrored.Filled.Login,
          selected = false,
          testTag = "drawer_citizen_sign_in",
          onClick = {
            onCloseDrawer()
            onOpenAuth(false)
          },
        )
        DrawerNavRow(
          label = "Officer Portal Login",
          icon = Icons.Default.Shield,
          selected = false,
          testTag = "drawer_officer_sign_in",
          onClick = {
            onCloseDrawer()
            onOpenAuth(true)
          },
        )
      } else {
        DrawerNavRow(
          label = "Sign Out",
          icon = Icons.AutoMirrored.Filled.Logout,
          selected = false,
          testTag = "drawer_logout",
          onClick = {
            onCloseDrawer()
            onLogout()
          },
        )
      }

      Spacer(Modifier.height(20.dp))
    }
  }
}

@Composable
private fun DrawerSectionLabel(text: String) {
  Text(
    text = text,
    style = MaterialTheme.typography.labelSmall,
    color = MaterialTheme.colorScheme.primary,
    fontWeight = FontWeight.Bold,
    modifier = Modifier.padding(horizontal = 24.dp, vertical = 6.dp),
  )
}

@Composable
private fun DrawerNavRow(
  label: String,
  icon: ImageVector,
  selected: Boolean,
  testTag: String,
  badgeCount: Int = 0,
  onClick: () -> Unit,
) {
  NavigationDrawerItem(
    label = {
      Text(
        text = label,
        maxLines = 1,
        overflow = TextOverflow.Ellipsis,
        fontWeight = if (selected) FontWeight.SemiBold else FontWeight.Medium,
      )
    },
    icon = { Icon(icon, contentDescription = null) },
    badge = if (badgeCount > 0) {
      {
        Badge {
          Text(if (badgeCount > 99) "99+" else badgeCount.toString())
        }
      }
    } else null,
    selected = selected,
    onClick = onClick,
    modifier = Modifier
      .padding(NavigationDrawerItemDefaults.ItemPadding)
      .testTag(testTag),
  )
}

@Composable
private fun ExpandableDrawerNavGroup(
  label: String,
  icon: ImageVector,
  selected: Boolean,
  testTag: String,
  subItems: List<DrawerSubMenuItem>,
  badgeCount: Int = 0,
  onClickMain: () -> Unit,
) {
  // Collapsed by default per design requirement
  var expanded by remember { mutableStateOf(false) }

  Column(modifier = Modifier.fillMaxWidth()) {
    Surface(
      shape = RoundedCornerShape(28.dp),
      color = if (selected) MaterialTheme.colorScheme.secondaryContainer else Color.Transparent,
      modifier = Modifier
        .fillMaxWidth()
        .padding(NavigationDrawerItemDefaults.ItemPadding),
    ) {
      Row(
        modifier = Modifier
          .fillMaxWidth()
          .heightIn(min = 52.dp),
        verticalAlignment = Alignment.CenterVertically,
      ) {
        Row(
          modifier = Modifier
            .weight(1f)
            .heightIn(min = 52.dp)
            .clickable(onClick = onClickMain)
            .padding(start = 16.dp, end = 4.dp)
            .testTag(testTag),
          verticalAlignment = Alignment.CenterVertically,
          horizontalArrangement = Arrangement.spacedBy(12.dp),
        ) {
          Icon(
            imageVector = icon,
            contentDescription = null,
            tint = if (selected) MaterialTheme.colorScheme.onSecondaryContainer else MaterialTheme.colorScheme.onSurfaceVariant,
          )
          Text(
            text = label,
            style = MaterialTheme.typography.labelLarge,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis,
            fontWeight = if (selected) FontWeight.SemiBold else FontWeight.Medium,
            color = if (selected) MaterialTheme.colorScheme.onSecondaryContainer else MaterialTheme.colorScheme.onSurfaceVariant,
            modifier = Modifier.weight(1f),
          )
          if (badgeCount > 0) {
            Badge {
              Text(if (badgeCount > 99) "99+" else badgeCount.toString())
            }
          }
        }

        IconButton(
          onClick = { expanded = !expanded },
          modifier = Modifier.testTag("${testTag}_expand"),
        ) {
          Icon(
            imageVector = if (expanded) Icons.Default.ExpandLess else Icons.Default.ExpandMore,
            contentDescription = if (expanded) "Collapse $label tabs" else "Expand $label tabs",
            tint = if (selected) MaterialTheme.colorScheme.onSecondaryContainer else MaterialTheme.colorScheme.onSurfaceVariant,
          )
        }
      }
    }

    AnimatedVisibility(
      visible = expanded,
      enter = fadeIn() + expandVertically(),
      exit = fadeOut() + shrinkVertically(),
    ) {
      Column(
        modifier = Modifier
          .fillMaxWidth()
          .padding(start = 30.dp, end = 16.dp, top = 2.dp, bottom = 6.dp),
        verticalArrangement = Arrangement.spacedBy(2.dp),
      ) {
        subItems.forEach { sub ->
          Surface(
            shape = RoundedCornerShape(12.dp),
            color = if (sub.selected) MaterialTheme.colorScheme.primaryContainer.copy(alpha = 0.7f) else Color.Transparent,
            modifier = Modifier
              .fillMaxWidth()
              .clip(RoundedCornerShape(12.dp))
              .clickable(onClick = sub.onClick)
              .testTag(sub.testTag),
          ) {
            Row(
              modifier = Modifier
                .fillMaxWidth()
                .heightIn(min = 42.dp)
                .padding(horizontal = 12.dp, vertical = 8.dp),
              verticalAlignment = Alignment.CenterVertically,
              horizontalArrangement = Arrangement.spacedBy(10.dp),
            ) {
              Box(
                modifier = Modifier
                  .size(6.dp)
                  .clip(CircleShape)
                  .background(
                    if (sub.selected) MaterialTheme.colorScheme.primary
                    else MaterialTheme.colorScheme.outline.copy(alpha = 0.55f),
                  ),
              )
              Text(
                text = sub.label,
                style = MaterialTheme.typography.bodySmall,
                fontWeight = if (sub.selected) FontWeight.SemiBold else FontWeight.Medium,
                color = if (sub.selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurfaceVariant,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis,
              )
            }
          }
        }
      }
    }
  }
}
