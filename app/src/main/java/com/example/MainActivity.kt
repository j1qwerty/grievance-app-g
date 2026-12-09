package com.example

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.os.Bundle
import android.webkit.MimeTypeMap
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.background
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawing
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.Assignment
import androidx.compose.material.icons.filled.DarkMode
import androidx.compose.material.icons.filled.Dashboard
import androidx.compose.material.icons.filled.FolderOpen
import androidx.compose.material.icons.filled.Gavel
import androidx.compose.material.icons.filled.Home
import androidx.compose.material.icons.filled.LightMode
import androidx.compose.material.icons.filled.Menu
import androidx.compose.material.icons.filled.Notifications
import androidx.compose.material.icons.filled.Person
import androidx.compose.material.icons.filled.PostAdd
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.SupportAgent
import androidx.compose.material.icons.filled.Workspaces
import androidx.compose.material3.Badge
import androidx.compose.material3.BadgedBox
import androidx.compose.material3.DrawerValue
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.ExtendedFloatingActionButton
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalNavigationDrawer
import androidx.compose.material3.NavigationBar
import androidx.compose.material3.NavigationBarItem
import androidx.compose.material3.NavigationBarItemDefaults
import androidx.compose.material3.NavigationRail
import androidx.compose.material3.NavigationRailItem
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.material3.rememberDrawerState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.SideEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalView
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.core.content.FileProvider
import androidx.core.view.WindowCompat
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import com.example.data.local.SessionPreferences
import com.example.data.model.ActorType
import com.example.ui.components.AppDrawerContent
import com.example.ui.components.OfflineStatusBanner
import com.example.ui.screens.AuthFullScreen
import com.example.ui.screens.CitizenCaseDetailScreen
import com.example.ui.screens.CitizenCasesScreen
import com.example.ui.screens.CitizenHelpScreen
import com.example.ui.screens.CitizenHomeScreen
import com.example.ui.screens.ComplianceDetailScreen
import com.example.ui.screens.ComplianceWorkspaceScreen
import com.example.ui.screens.DocumentRepositoryWorkspaceScreen
import com.example.ui.screens.FileMovementDetailScreen
import com.example.ui.screens.FileMovementsWorkspaceScreen
import com.example.ui.screens.HearingsAndCasesWorkspaceScreen
import com.example.ui.screens.HelpdeskIntakeScreen
import com.example.ui.screens.LegalCaseDetailScreen
import com.example.ui.screens.LegalManagementWorkspaceScreen
import com.example.ui.screens.LegalMgmtCaseDetailScreen
import com.example.ui.screens.NoticeDetailScreen
import com.example.ui.screens.NoticesWorkspaceScreen
import com.example.ui.screens.NotificationsScreen
import com.example.ui.screens.OfficerCaseDetailScreen
import com.example.ui.screens.OfficerDashboardScreen
import com.example.ui.screens.OfficerOperationsHubScreen
import com.example.ui.screens.OfficerQueueScreen
import com.example.ui.screens.ProfileScreen
import com.example.ui.screens.RepoDocumentDetailScreen
import com.example.ui.screens.ReportsAndMisWorkspaceScreen
import com.example.ui.screens.SubmitGrievanceScreen
import com.example.ui.screens.TrackGrievanceScreen
import com.example.ui.theme.BackgroundDark
import com.example.ui.theme.BackgroundLight
import com.example.ui.theme.CanvasGradientBottomDark
import com.example.ui.theme.CanvasGradientBottomLight
import com.example.ui.theme.CanvasGradientTopDark
import com.example.ui.theme.CanvasGradientTopLight
import com.example.ui.theme.GrievanceTheme
import com.example.ui.viewmodel.AppScreen
import com.example.ui.viewmodel.GrievanceViewModel
import com.example.ui.viewmodel.UiEvent
import java.io.File
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.launch

class MainActivity : ComponentActivity() {
  override fun onCreate(savedInstanceState: Bundle?) {
    super.onCreate(savedInstanceState)
    enableEdgeToEdge()
    setContent {
      GrievanceApp()
    }
  }
}

private data class NavTab(
  val screen: AppScreen,
  val label: String,
  val icon: ImageVector,
  val testTag: String,
  val requiresCitizenAuth: Boolean = false,
)

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun GrievanceApp(vm: GrievanceViewModel = viewModel()) {
  val uiState by vm.uiState.collectAsStateWithLifecycle()
  val themeMode by vm.themeMode.collectAsStateWithLifecycle()
  val baseUrl by vm.baseUrl.collectAsStateWithLifecycle()
  val lastSyncMs by vm.lastSyncMs.collectAsStateWithLifecycle()
  val cachedCaseCount by vm.cachedCaseCount.collectAsStateWithLifecycle()
  val cachedPayloadCount by vm.cachedPayloadCount.collectAsStateWithLifecycle()
  val notifications by vm.notifications.collectAsStateWithLifecycle()
  val unreadNotifications by vm.unreadNotifications.collectAsStateWithLifecycle()
  val offlineDrafts by vm.offlineDrafts.collectAsStateWithLifecycle()

  val systemDark = isSystemInDarkTheme()
  val isDarkTheme = when (themeMode) {
    SessionPreferences.THEME_DARK -> true
    SessionPreferences.THEME_SYSTEM -> systemDark
    else -> false // Light Mode is the default
  }

  val view = LocalView.current
  SideEffect {
    val window = (view.context as? Activity)?.window
    if (window != null) {
      val controller = WindowCompat.getInsetsController(window, view)
      controller.isAppearanceLightStatusBars = !isDarkTheme
      controller.isAppearanceLightNavigationBars = !isDarkTheme
    }
  }

  GrievanceTheme(darkTheme = isDarkTheme) {
    val snackbarHostState = remember { SnackbarHostState() }
    val drawerState = rememberDrawerState(initialValue = DrawerValue.Closed)
    val scope = rememberCoroutineScope()
    val context = LocalContext.current

    var screenTabs by remember { mutableStateOf<Map<String, Int>>(emptyMap()) }
    var tabNavTick by remember { mutableIntStateOf(0) }
    var lastBackPressMs by remember { mutableLongStateOf(0L) }

    fun setScreenTab(key: String, tabIndex: Int) {
      screenTabs = screenTabs + (key to tabIndex)
      tabNavTick++
    }

    val navTabs = remember(uiState.isInternal) {
      if (uiState.isInternal) {
        listOf(
          NavTab(AppScreen.OfficerDashboard, "Dashboard", Icons.Default.Dashboard, "nav_officer_dashboard"),
          NavTab(AppScreen.OfficerQueue, "Grievances", Icons.AutoMirrored.Filled.Assignment, "nav_officer_queue"),
          NavTab(AppScreen.OperationWorkspace("hearings"), "Cases", Icons.Default.Gavel, "nav_officer_cases"),
          NavTab(AppScreen.OfficerOperations, "Operations", Icons.Default.Workspaces, "nav_officer_ops"),
          NavTab(AppScreen.Profile, "Profile", Icons.Default.Person, "nav_profile"),
        )
      } else {
        listOf(
          NavTab(AppScreen.Home, "Home", Icons.Default.Home, "nav_home"),
          NavTab(AppScreen.TrackGrievance, "Track", Icons.Default.Search, "nav_track"),
          NavTab(AppScreen.CitizenCases, "My Cases", Icons.Default.FolderOpen, "nav_my_cases", requiresCitizenAuth = true),
          NavTab(AppScreen.Profile, "Profile", Icons.Default.Person, "nav_profile"),
        )
      }
    }

    val currentScreen = uiState.currentScreen
    val defaultHomeScreen = if (uiState.isInternal) AppScreen.OfficerDashboard else AppScreen.Home
    val isRootTab = uiState.backStack.size <= 1 && navTabs.any { it.screen == currentScreen }

    // Back navigation hierarchy:
    // 1. Close drawer if open
    // 2. Pop sub-screen backstack if depth > 1
    // 3. On any secondary main tab, return to Dashboard / Home tab
    // 4. On Dashboard / Home tab, warn once and exit on double back press
    BackHandler(enabled = drawerState.isOpen && !uiState.showAuthSheet) {
      scope.launch { drawerState.close() }
    }
    BackHandler(enabled = !drawerState.isOpen && !uiState.showAuthSheet && uiState.backStack.size > 1) {
      vm.navigateBack()
    }
    BackHandler(
      enabled = !drawerState.isOpen && !uiState.showAuthSheet && uiState.backStack.size <= 1 && currentScreen != defaultHomeScreen,
    ) {
      vm.switchRootTab(defaultHomeScreen)
    }
    BackHandler(
      enabled = !drawerState.isOpen && !uiState.showAuthSheet && uiState.backStack.size <= 1 && currentScreen == defaultHomeScreen,
    ) {
      val now = System.currentTimeMillis()
      if (now - lastBackPressMs < 2500L) {
        (context as? Activity)?.finish()
      } else {
        lastBackPressMs = now
        scope.launch {
          snackbarHostState.currentSnackbarData?.dismiss()
          snackbarHostState.showSnackbar("Press back again to exit Grievance")
        }
      }
    }

    LaunchedEffect(Unit) {
      vm.events.collectLatest { event ->
        when (event) {
          is UiEvent.Message -> snackbarHostState.showSnackbar(event.text)
          is UiEvent.OpenDownloadedFile -> openOrShareDownloadedFile(context, event.file) { err ->
            scope.launch { snackbarHostState.showSnackbar(err) }
          }
          is UiEvent.ShareText -> {
            val intent = Intent(Intent.ACTION_SEND).apply {
              type = "text/plain"
              putExtra(Intent.EXTRA_SUBJECT, event.title)
              putExtra(Intent.EXTRA_TEXT, event.text)
            }
            runCatching {
              context.startActivity(Intent.createChooser(intent, event.title))
            }.onFailure {
              scope.launch { snackbarHostState.showSnackbar("Unable to open share sheet.") }
            }
          }
        }
      }
    }

    val topBarTitle = when (currentScreen) {
      AppScreen.Home, AppScreen.OfficerDashboard -> "Grievance"
      AppScreen.TrackGrievance -> "Track Grievance"
      AppScreen.CitizenCases -> "My Grievances"
      AppScreen.SubmitGrievance -> "Submit Grievance"
      AppScreen.Help -> "Help & Guide"
      AppScreen.OfficerQueue -> "Grievances"
      AppScreen.OfficerOperations -> "Operations Hub"
      AppScreen.HelpdeskIntake -> "Helpdesk Intake"
      AppScreen.Notifications -> "Notifications"
      AppScreen.Profile -> "Settings & Profile"
      is AppScreen.CaseDetail -> uiState.selectedCase?.referenceNo?.ifBlank { "Case Details" } ?: "Case Details"
      is AppScreen.OperationWorkspace -> when (currentScreen.moduleId) {
        "hearings" -> "Hearings & Legal Cases"
        "notices" -> "Notice Management"
        "movements" -> "File Movements"
        "repository" -> "Document Repository"
        "legal" -> "Legal Management"
        "compliance" -> "Compliance & Contempt"
        "reports" -> "Reports & MIS"
        else -> "Operations"
      }
      is AppScreen.LegalCaseDetail -> uiState.selectedLegalCase?.caseNumber ?: "Legal Case"
      is AppScreen.NoticeDetail -> uiState.selectedNotice?.noticeNumber ?: "Notice Details"
      is AppScreen.FileMovementDetail -> uiState.selectedFileMovement?.movement?.fileReference ?: "File Movement"
      is AppScreen.RepoDocumentDetail -> uiState.selectedRepoDoc?.doc?.documentNumber ?: "Repository Document"
      is AppScreen.LegalMgmtCaseDetail -> uiState.selectedLegalMgmtCase?.caseNumber ?: "Legal Case"
      is AppScreen.ComplianceDetail -> uiState.selectedCompliance?.obligation?.complianceNumber ?: "Compliance"
    }

    ModalNavigationDrawer(
      drawerState = drawerState,
      gesturesEnabled = isRootTab && !uiState.showAuthSheet,
      drawerContent = {
        AppDrawerContent(
          session = uiState.session,
          currentScreen = currentScreen,
          officerQueueKind = uiState.officerQueueKind,
          screenTabs = screenTabs,
          isOnline = uiState.isOnline,
          isDarkTheme = isDarkTheme,
          unreadNotifications = unreadNotifications,
          cachedCaseCount = cachedCaseCount,
          onToggleTheme = { vm.toggleTheme(isDarkTheme) },
          onNavigateRoot = { screen -> vm.switchRootTab(screen) },
          onNavigateRootWithTab = { screen, key, tabIndex ->
            setScreenTab(key, tabIndex)
            vm.switchRootTab(screen)
          },
          onNavigateScreen = { screen ->
            if (screen == AppScreen.SubmitGrievance) vm.openSubmitWithDraft(null)
            else vm.navigateTo(screen)
          },
          onNavigateScreenWithTab = { screen, key, tabIndex ->
            setScreenTab(key, tabIndex)
            vm.navigateTo(screen)
          },
          onOpenOfficerQueue = { kind ->
            vm.selectOfficerQueue(kind)
            vm.switchRootTab(AppScreen.OfficerQueue)
          },
          onOpenAuth = { staff -> vm.openAuthSheet(staff) },
          onLogout = { vm.logout() },
          onCloseDrawer = { scope.launch { drawerState.close() } },
        )
      },
    ) {
      BoxWithConstraints(modifier = Modifier.fillMaxSize()) {
        val useRail = maxWidth >= 600.dp

        Row(modifier = Modifier.fillMaxSize()) {
          if (useRail) {
            NavigationRail(
              modifier = Modifier.fillMaxHeight(),
              containerColor = MaterialTheme.colorScheme.surface,
            ) {
              navTabs.forEach { tab ->
                val selected = currentScreen == tab.screen
                NavigationRailItem(
                  selected = selected,
                  onClick = {
                    if (tab.requiresCitizenAuth && uiState.session == null) {
                      vm.openAuthSheet(staffDefault = false)
                    } else {
                      vm.switchRootTab(tab.screen)
                    }
                  },
                  icon = { Icon(tab.icon, contentDescription = tab.label) },
                  label = { Text(tab.label) },
                  modifier = Modifier.testTag(tab.testTag),
                )
              }
            }
          }

          Scaffold(
            modifier = Modifier.weight(1f),
            contentWindowInsets = WindowInsets.safeDrawing,
            containerColor = MaterialTheme.colorScheme.background,
            snackbarHost = { SnackbarHost(snackbarHostState) },
            topBar = {
              Surface(
                color = MaterialTheme.colorScheme.surface,
                shadowElevation = 6.dp,
              ) {
                Column {
                  TopAppBar(
                    colors = TopAppBarDefaults.topAppBarColors(
                      containerColor = MaterialTheme.colorScheme.surface,
                      titleContentColor = MaterialTheme.colorScheme.onSurface,
                    ),
                    navigationIcon = {
                      if (uiState.backStack.size > 1) {
                        IconButton(
                          onClick = { vm.navigateBack() },
                          modifier = Modifier.testTag("top_bar_back"),
                        ) {
                          Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = "Back")
                        }
                      } else {
                        IconButton(
                          onClick = { scope.launch { drawerState.open() } },
                          modifier = Modifier.testTag("top_bar_menu"),
                        ) {
                          Icon(Icons.Default.Menu, contentDescription = "Open sidebar menu")
                        }
                      }
                    },
                    title = {
                      Text(
                        text = topBarTitle,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis,
                        fontWeight = FontWeight.Bold,
                      )
                    },
                    actions = {
                      IconButton(
                        onClick = { vm.toggleTheme(isDarkTheme) },
                        modifier = Modifier.testTag("top_bar_theme_toggle"),
                      ) {
                        Icon(
                          imageVector = if (isDarkTheme) Icons.Default.LightMode else Icons.Default.DarkMode,
                          contentDescription = if (isDarkTheme) "Switch to Light Mode" else "Switch to Dark Mode",
                        )
                      }
                      if (uiState.session != null) {
                        IconButton(
                          onClick = { vm.navigateTo(AppScreen.Notifications) },
                          modifier = Modifier.testTag("top_bar_notifications"),
                        ) {
                          BadgedBox(
                            badge = {
                              if (unreadNotifications > 0) {
                                Badge { Text(if (unreadNotifications > 99) "99+" else unreadNotifications.toString()) }
                              }
                            },
                          ) {
                            Icon(Icons.Default.Notifications, contentDescription = "Notifications")
                          }
                        }
                        IconButton(
                          onClick = { vm.syncAllData(silent = false) },
                          modifier = Modifier.testTag("top_bar_sync"),
                        ) {
                          Icon(Icons.Default.Refresh, contentDescription = "Sync data")
                        }
                      } else {
                        TextButton(
                          onClick = { vm.openAuthSheet(staffDefault = false) },
                          modifier = Modifier.testTag("top_bar_sign_in"),
                        ) {
                          Text("Sign In")
                        }
                      }
                    },
                  )
                  HorizontalDivider(
                    thickness = 1.dp,
                    color = MaterialTheme.colorScheme.outline.copy(alpha = 0.55f),
                  )
                }
              }
            },
            floatingActionButton = {
              when {
                !uiState.isInternal && (currentScreen == AppScreen.Home || currentScreen == AppScreen.CitizenCases) -> {
                  ExtendedFloatingActionButton(
                    onClick = {
                      if (uiState.session == null) vm.openAuthSheet(staffDefault = false)
                      else vm.openSubmitWithDraft(null)
                    },
                    icon = { Icon(Icons.Default.PostAdd, contentDescription = null) },
                    text = { Text("File Grievance") },
                    shape = RoundedCornerShape(18.dp),
                    containerColor = MaterialTheme.colorScheme.primary,
                    contentColor = MaterialTheme.colorScheme.onPrimary,
                    modifier = Modifier.testTag("fab_file_grievance"),
                  )
                }
                uiState.isInternal && currentScreen == AppScreen.OfficerQueue && uiState.session?.hasPermission("CASE_CREATE_HELPDESK") == true -> {
                  ExtendedFloatingActionButton(
                    onClick = { vm.navigateTo(AppScreen.HelpdeskIntake) },
                    icon = { Icon(Icons.Default.SupportAgent, contentDescription = null) },
                    text = { Text("Helpdesk") },
                    shape = RoundedCornerShape(18.dp),
                    containerColor = MaterialTheme.colorScheme.primary,
                    contentColor = MaterialTheme.colorScheme.onPrimary,
                    modifier = Modifier.testTag("fab_helpdesk_intake"),
                  )
                }
              }
            },
            bottomBar = {
              if (!useRail && isRootTab) {
                Surface(
                  color = MaterialTheme.colorScheme.surface,
                  shadowElevation = 12.dp,
                ) {
                  Column {
                    HorizontalDivider(
                      thickness = 1.dp,
                      color = MaterialTheme.colorScheme.outline.copy(alpha = 0.55f),
                    )
                    NavigationBar(
                      containerColor = MaterialTheme.colorScheme.surface,
                      tonalElevation = 0.dp,
                    ) {
                      navTabs.forEach { tab ->
                        val selected = currentScreen == tab.screen
                        NavigationBarItem(
                          selected = selected,
                          onClick = {
                            if (tab.requiresCitizenAuth && uiState.session == null) {
                              vm.openAuthSheet(staffDefault = false)
                            } else {
                              vm.switchRootTab(tab.screen)
                            }
                          },
                          icon = { Icon(tab.icon, contentDescription = tab.label) },
                          label = {
                            Text(
                              text = tab.label,
                              maxLines = 1,
                              softWrap = false,
                              overflow = TextOverflow.Ellipsis,
                              fontWeight = if (selected) FontWeight.SemiBold else FontWeight.Normal,
                            )
                          },
                          colors = NavigationBarItemDefaults.colors(
                            indicatorColor = MaterialTheme.colorScheme.primaryContainer,
                            selectedIconColor = MaterialTheme.colorScheme.primary,
                            selectedTextColor = MaterialTheme.colorScheme.primary,
                            unselectedIconColor = MaterialTheme.colorScheme.onSurfaceVariant,
                            unselectedTextColor = MaterialTheme.colorScheme.onSurfaceVariant,
                          ),
                          modifier = Modifier.testTag(tab.testTag),
                        )
                      }
                    }
                  }
                }
              }
            },
          ) { innerPadding ->
            val canvasBrush = if (isDarkTheme) {
              Brush.verticalGradient(listOf(CanvasGradientTopDark, BackgroundDark, CanvasGradientBottomDark))
            } else {
              Brush.verticalGradient(listOf(CanvasGradientTopLight, BackgroundLight, CanvasGradientBottomLight))
            }
            Box(
              modifier = Modifier
                .fillMaxSize()
                .background(canvasBrush)
                .padding(innerPadding),
              contentAlignment = Alignment.TopCenter,
            ) {
              Column(
                modifier = Modifier
                  .fillMaxSize()
                  .widthIn(max = 920.dp),
              ) {
                OfflineStatusBanner(
                  isOnline = uiState.isOnline,
                  showingCachedData = uiState.showingCachedData,
                  lastSyncedAt = lastSyncMs,
                  onSyncClick = { vm.syncAllData(silent = false) },
                  modifier = Modifier.padding(horizontal = 16.dp, vertical = 6.dp),
                )

                Box(modifier = Modifier.weight(1f).fillMaxWidth()) {
                  when (currentScreen) {
                    AppScreen.Home -> CitizenHomeScreen(
                      user = uiState.session?.takeIf { it.actorType == ActorType.PUBLIC }?.user,
                      dashboard = uiState.publicDashboard,
                      cases = uiState.cases,
                      drafts = offlineDrafts,
                      isOnline = uiState.isOnline,
                      busy = uiState.busy,
                      onRefresh = { vm.syncAllData(silent = false) },
                      onSubmitClick = {
                        if (uiState.session == null) vm.openAuthSheet(staffDefault = false)
                        else vm.openSubmitWithDraft(null)
                      },
                      onTrackClick = { vm.navigateTo(AppScreen.TrackGrievance) },
                      onCitizenSignIn = { vm.openAuthSheet(staffDefault = false) },
                      onOfficerSignIn = { vm.openAuthSheet(staffDefault = true) },
                      onViewAllCases = { vm.switchRootTab(AppScreen.CitizenCases) },
                      onOpenCase = { id -> vm.navigateTo(AppScreen.CaseDetail(id, isInternal = false)) },
                      onResumeDraft = { draft -> vm.openSubmitWithDraft(draft) },
                      onSubmitDraftNow = { draft -> vm.submitDraftDirectly(draft) },
                      onDeleteDraft = { id -> vm.deleteOfflineDraft(id) },
                      onOpenHelp = { vm.navigateTo(AppScreen.Help) },
                      initialTab = screenTabs["citizen_home"] ?: 0,
                      tabNavTick = tabNavTick,
                    )

                    AppScreen.TrackGrievance -> TrackGrievanceScreen(
                      busy = uiState.busy,
                      onTrack = { ref, mob -> vm.trackPublicGrievance(ref, mob) },
                    )

                    AppScreen.CitizenCases -> CitizenCasesScreen(
                      cases = uiState.cases,
                      busy = uiState.busy,
                      onSearch = { q -> vm.loadCitizenCases(q) },
                      onRefresh = { vm.loadCitizenCases() },
                      onOpenCase = { id -> vm.navigateTo(AppScreen.CaseDetail(id, isInternal = false)) },
                      onSubmitNew = { vm.openSubmitWithDraft(null) },
                      initialTab = screenTabs["citizen_cases"] ?: 0,
                      tabNavTick = tabNavTick,
                    )

                    AppScreen.SubmitGrievance -> SubmitGrievanceScreen(
                      user = uiState.session?.user,
                      lookups = uiState.lookups,
                      initialDraft = uiState.activeDraft,
                      isOnline = uiState.isOnline,
                      busy = uiState.busy,
                      onSubmit = { name, mobile, email, addr, jurId, catId, priId, title, desc, incDate, loc, files, draftId ->
                        vm.submitCitizenGrievance(
                          name, mobile, email, addr, jurId, catId, priId, title, desc, incDate, loc, files, draftId,
                        )
                      },
                      onSaveDraft = { draft -> vm.saveOfflineDraft(draft) },
                      onMessage = { msg -> scope.launch { snackbarHostState.showSnackbar(msg) } },
                    )

                    AppScreen.Help -> CitizenHelpScreen(
                      onTrackClick = { vm.navigateTo(AppScreen.TrackGrievance) },
                      onSubmitClick = {
                        if (uiState.session == null) vm.openAuthSheet(staffDefault = false)
                        else vm.openSubmitWithDraft(null)
                      },
                      initialTab = screenTabs["citizen_help"] ?: 0,
                      tabNavTick = tabNavTick,
                    )

                    AppScreen.OfficerDashboard -> {
                      val session = uiState.session
                      if (session != null) {
                        OfficerDashboardScreen(
                          session = session,
                          dashboard = uiState.internalDashboard,
                          busy = uiState.busy,
                          onOpenQueue = { kind ->
                            vm.selectOfficerQueue(kind)
                            vm.switchRootTab(AppScreen.OfficerQueue)
                          },
                          onOpenOperations = { vm.switchRootTab(AppScreen.OfficerOperations) },
                          onOpenHelpdesk = { vm.navigateTo(AppScreen.HelpdeskIntake) },
                          onOpenCase = { id -> vm.navigateTo(AppScreen.CaseDetail(id, isInternal = true)) },
                          onRefresh = { vm.syncAllData(silent = false) },
                          initialTab = screenTabs["officer_dashboard"] ?: 0,
                          tabNavTick = tabNavTick,
                        )
                      }
                    }

                    AppScreen.OfficerQueue -> {
                      val session = uiState.session
                      if (session != null) {
                        OfficerQueueScreen(
                          session = session,
                          lookups = uiState.lookups,
                          queueKind = uiState.officerQueueKind,
                          cases = uiState.cases,
                          nextCursor = uiState.casesNextCursor,
                          busy = uiState.busy,
                          onSelectQueue = { kind -> vm.selectOfficerQueue(kind) },
                          onFilterCases = { kind, search, status -> vm.loadOfficerCases(kind, search, status) },
                          onLoadMore = { search, status ->
                            vm.loadOfficerCases(uiState.officerQueueKind, search, status, uiState.casesNextCursor)
                          },
                          onOpenCase = { id -> vm.navigateTo(AppScreen.CaseDetail(id, isInternal = true)) },
                          onOpenHelpdesk = { vm.navigateTo(AppScreen.HelpdeskIntake) },
                        )
                      }
                    }

                    AppScreen.OfficerOperations -> {
                      val session = uiState.session
                      if (session != null) {
                        OfficerOperationsHubScreen(
                          session = session,
                          onOpenModule = { moduleId -> vm.navigateTo(AppScreen.OperationWorkspace(moduleId)) },
                          onOpenHelpdesk = { vm.navigateTo(AppScreen.HelpdeskIntake) },
                        )
                      }
                    }

                    AppScreen.HelpdeskIntake -> HelpdeskIntakeScreen(
                      lookups = uiState.lookups,
                      busy = uiState.busy,
                      onSubmit = { name, mob, email, addr, jur, cat, pri, title, desc, inc, loc ->
                        vm.createHelpdeskGrievance(name, mob, email, addr, jur, cat, pri, title, desc, inc, loc)
                      },
                    )

                    is AppScreen.CaseDetail -> {
                      if (currentScreen.isInternal && uiState.session != null) {
                        OfficerCaseDetailScreen(
                          session = uiState.session!!,
                          caseDetail = uiState.selectedCase,
                          lookups = uiState.lookups,
                          eligibleAssignees = uiState.eligibleAssignees,
                          transferDesignations = uiState.transferDesignations,
                          transferEligibleAssignees = uiState.transferEligibleAssignees,
                          busy = uiState.busy,
                          onLoadEligibleAssignees = { jurId -> vm.loadEligibleAssignees(jurId) },
                          onLoadTransferDesignations = { id -> vm.loadTransferDesignations(id) },
                          onLoadTransferAssignees = { caseId, reqId -> vm.loadTransferEligibleAssignees(caseId, reqId) },
                          onAssign = { assigneeId, remarks -> vm.assignCase(currentScreen.id, assigneeId, remarks) },
                          onUpdateStatus = { st, im, pm -> vm.updateCaseStatus(currentScreen.id, st, im, pm) },
                          onAddRemark = { type, msg -> vm.addCaseRemark(currentScreen.id, type, msg) },
                          onRequestTransfer = { jur, cat, des, reason -> vm.requestTransfer(currentScreen.id, jur, cat, des, reason) },
                          onDirectTransfer = { jur, cat, asg, reason, pm -> vm.directTransfer(currentScreen.id, jur, cat, asg, reason, pm) },
                          onDecideTransfer = { reqId, dec, asg, reason, pm -> vm.decideTransferRequest(currentScreen.id, reqId, dec, asg, reason, pm) },
                          onEscalate = { target, reason, pm -> vm.escalateCase(currentScreen.id, target, reason, pm) },
                          onResolve = { summary, pm, review -> vm.resolveCase(currentScreen.id, summary, pm, review) },
                          onReview = { dec, rem, pm -> vm.reviewCase(currentScreen.id, dec, rem, pm) },
                          onClose = { sum, pm -> vm.closeCase(currentScreen.id, sum, pm) },
                          onAcknowledgeCitizenUpdate = { vm.acknowledgeOfficerCitizenUpdate(currentScreen.id) },
                          onUploadDocument = { vis, type, file -> vm.uploadOfficerDocument(currentScreen.id, vis, type, file) },
                          onDownloadDocument = { docId, name -> vm.downloadCaseDocument(currentScreen.id, docId, name, isInternal = true) },
                          fileMovements = uiState.fileMovements,
                          onOpenFileMovements = { vm.navigateTo(AppScreen.OperationWorkspace("movements")) },
                          onDispatchFile = { ref, from, to, purp, rem -> vm.dispatchFileMovement(ref, from, to, purp, rem) },
                        )
                      } else {
                        CitizenCaseDetailScreen(
                          detail = uiState.selectedCase,
                          isSignedInCitizen = uiState.isPublic,
                          isOnline = uiState.isOnline,
                          busy = uiState.busy,
                          onEditDetails = { id, t, d -> vm.updateCitizenGrievance(id, t, d) },
                          onAcknowledge = { id -> vm.acknowledgeCitizenCase(id) },
                          onReopen = { id, r -> vm.reopenCitizenGrievance(id, r) },
                          onUploadDocument = { id, f -> vm.uploadCitizenDocument(id, f) },
                          onDownloadDocument = { cid, did, name -> vm.downloadCaseDocument(cid, did, name, isInternal = false) },
                          onMessage = { msg -> scope.launch { snackbarHostState.showSnackbar(msg) } },
                        )
                      }
                    }

                    is AppScreen.OperationWorkspace -> {
                      val session = uiState.session
                      if (session != null) {
                        when (currentScreen.moduleId) {
                          "hearings" -> HearingsAndCasesWorkspaceScreen(
                            session = session,
                            lookups = uiState.lookups,
                            causeList = uiState.causeList,
                            legalCases = uiState.legalCases,
                            busy = uiState.busy,
                            onOpenLegalCase = { id -> vm.navigateTo(AppScreen.LegalCaseDetail(id)) },
                            onCreateLegalCase = { t, ty, j, d, c, p, r, m -> vm.createLegalCase(t, ty, j, d, c, p, r, m) },
                            onShareWhatsApp = { cid, hid, m -> vm.shareHearingWhatsApp(cid, hid, m) },
                            initialTab = screenTabs["hearings"] ?: 0,
                            tabNavTick = tabNavTick,
                          )
                          "notices" -> NoticesWorkspaceScreen(
                            session = session,
                            lookups = uiState.lookups,
                            notices = uiState.notices,
                            templates = uiState.noticeTemplates,
                            busy = uiState.busy,
                            onOpenNotice = { id -> vm.navigateTo(AppScreen.NoticeDetail(id)) },
                            onCreateNotice = { ty, j, s, b, r, m, e -> vm.createNotice(ty, j, s, b, r, m, e) },
                            initialTab = screenTabs["notices"] ?: 0,
                            tabNavTick = tabNavTick,
                          )
                          "movements" -> FileMovementsWorkspaceScreen(
                            session = session,
                            movements = uiState.fileMovements,
                            busy = uiState.busy,
                            onOpenMovement = { id -> vm.navigateTo(AppScreen.FileMovementDetail(id)) },
                            onDispatch = { ref, from, to, purp, rem -> vm.dispatchFileMovement(ref, from, to, purp, rem) },
                            initialTab = screenTabs["movements"] ?: 0,
                            tabNavTick = tabNavTick,
                          )
                          "repository" -> DocumentRepositoryWorkspaceScreen(
                            session = session,
                            lookups = uiState.lookups,
                            documents = uiState.repoDocuments,
                            busy = uiState.busy,
                            onOpenDoc = { id -> vm.navigateTo(AppScreen.RepoDocumentDetail(id)) },
                            onUpload = { t, c, v, j, f -> vm.uploadRepoDocument(t, c, v, j, f) },
                            initialTab = screenTabs["repository"] ?: 0,
                            tabNavTick = tabNavTick,
                          )
                          "legal" -> LegalManagementWorkspaceScreen(
                            session = session,
                            lookups = uiState.lookups,
                            dashboard = uiState.legalDashboard,
                            advisers = uiState.legalAdvisers,
                            busy = uiState.busy,
                            onOpenLegalCase = { id -> vm.navigateTo(AppScreen.LegalMgmtCaseDetail(id)) },
                            onCreateAdviser = { n, ty, en, sp, m, e, j -> vm.createLegalAdviser(n, ty, en, sp, m, e, j) },
                            initialTab = screenTabs["legal"] ?: 0,
                            tabNavTick = tabNavTick,
                          )
                          "compliance" -> ComplianceWorkspaceScreen(
                            session = session,
                            dashboard = uiState.complianceDashboard,
                            obligations = uiState.complianceObligations,
                            busy = uiState.busy,
                            onOpenCompliance = { id -> vm.navigateTo(AppScreen.ComplianceDetail(id)) },
                            onCreateObligation = { cid, t, d, p, due, pri -> vm.createComplianceObligation(cid, t, d, p, due, pri) },
                            initialTab = screenTabs["compliance"] ?: 0,
                            tabNavTick = tabNavTick,
                          )
                          "reports" -> ReportsAndMisWorkspaceScreen(
                            session = session,
                            summary = uiState.reportSummary,
                            mis = uiState.misReport,
                            misPeriod = uiState.misPeriod,
                            schedules = uiState.reportSchedules,
                            busy = uiState.busy,
                            onSelectPeriod = { p -> vm.selectMisPeriod(p) },
                            onExport = { isMis, fmt -> vm.exportReport(isMis, fmt) },
                            onCreateSchedule = { n, rt, f, fr, em -> vm.createReportSchedule(n, rt, f, fr, em) },
                            onToggleSchedule = { id, act -> vm.toggleReportSchedule(id, act) },
                            onRunSchedule = { id -> vm.runReportSchedule(id) },
                            initialTab = screenTabs["reports"] ?: 0,
                            tabNavTick = tabNavTick,
                          )
                        }
                      }
                    }

                    is AppScreen.LegalCaseDetail -> {
                      val session = uiState.session
                      if (session != null) {
                        LegalCaseDetailScreen(
                          session = session,
                          detail = uiState.selectedLegalCase,
                          busy = uiState.busy,
                          onUpdateLegalCase = { t, c, p, r, s, d -> vm.updateLegalCase(currentScreen.id, t, c, p, r, s, d) },
                          onScheduleHearing = { t, s, m, v, l, a -> vm.scheduleHearing(currentScreen.id, t, s, m, v, l, a) },
                          onUpdateHearing = { hid, st, sum -> vm.updateHearingStatus(currentScreen.id, hid, st, sum) },
                          onAddProceeding = { hid, note -> vm.addHearingProceeding(currentScreen.id, hid, note) },
                          onRecordOrder = { ty, dt, t, s, no -> vm.recordCaseOrder(currentScreen.id, ty, dt, t, s, no) },
                          onShareWhatsApp = { hid, mob -> vm.shareHearingWhatsApp(currentScreen.id, hid, mob) },
                        )
                      }
                    }

                    is AppScreen.NoticeDetail -> {
                      val session = uiState.session
                      if (session != null) {
                        NoticeDetailScreen(
                          session = session,
                          detail = uiState.selectedNotice,
                          busy = uiState.busy,
                          onUpdateNotice = { s, b -> vm.updateNotice(currentScreen.id, s, b) },
                          onGenerate = { vm.generateNotice(currentScreen.id) },
                          onIssue = { vm.issueNotice(currentScreen.id) },
                          onRemind = { vm.remindNotice(currentScreen.id) },
                          onCancel = { r -> vm.cancelNotice(currentScreen.id, r) },
                          onLogDelivery = { rid, ch, st -> vm.logNoticeDelivery(currentScreen.id, rid, ch, st) },
                        )
                      }
                    }

                    is AppScreen.FileMovementDetail -> {
                      val session = uiState.session
                      if (session != null) {
                        FileMovementDetailScreen(
                          session = session,
                          detail = uiState.selectedFileMovement,
                          busy = uiState.busy,
                          onReceive = { rem -> vm.receiveFileMovement(currentScreen.id, rem) },
                          onReturn = { rem -> vm.returnFileMovement(currentScreen.id, rem) },
                        )
                      }
                    }

                    is AppScreen.RepoDocumentDetail -> {
                      val session = uiState.session
                      if (session != null) {
                        RepoDocumentDetailScreen(
                          session = session,
                          detail = uiState.selectedRepoDoc,
                          busy = uiState.busy,
                          onAddVersion = { f -> vm.addRepoDocumentVersion(currentScreen.id, f) },
                          onDownload = { name, ver -> vm.downloadRepoDocument(currentScreen.id, name, ver) },
                        )
                      }
                    }

                    is AppScreen.LegalMgmtCaseDetail -> {
                      val session = uiState.session
                      if (session != null) {
                        LegalMgmtCaseDetailScreen(
                          session = session,
                          detail = uiState.selectedLegalMgmtCase,
                          advisers = uiState.legalAdvisers,
                          busy = uiState.busy,
                          onAssignAdviser = { aid, notes -> vm.assignLegalAdviser(currentScreen.id, aid, notes) },
                          onAddProgress = { aid, pct, note -> vm.addLegalProgress(currentScreen.id, aid, pct, note) },
                          onSubmitOpinion = { sub, txt, rec -> vm.submitLegalOpinion(currentScreen.id, sub, txt, rec) },
                          onCreateAction = { ty, t, d, due -> vm.createLegalAction(currentScreen.id, ty, t, d, due) },
                          onUpdateAction = { actId, st, pct -> vm.updateLegalAction(currentScreen.id, actId, st, pct) },
                        )
                      }
                    }

                    is AppScreen.ComplianceDetail -> {
                      val session = uiState.session
                      if (session != null) {
                        ComplianceDetailScreen(
                          session = session,
                          detail = uiState.selectedCompliance,
                          busy = uiState.busy,
                          onSubmitAtr = { res, txt -> vm.submitComplianceAtr(currentScreen.id, res, txt) },
                          onReviewAtr = { atrId, st, note -> vm.reviewComplianceAtr(currentScreen.id, atrId, st, note) },
                          onEscalate = { r -> vm.escalateCompliance(currentScreen.id, r) },
                          onReviewContempt = { st, r -> vm.reviewContempt(currentScreen.id, st, r) },
                          onClose = { n -> vm.closeCompliance(currentScreen.id, n) },
                        )
                      }
                    }

                    AppScreen.Notifications -> NotificationsScreen(
                      notifications = notifications,
                      unreadCount = unreadNotifications,
                      busy = uiState.busy,
                      onFilterChannel = { ch -> vm.refreshNotifications(ch) },
                      onClickNotification = { id, gid -> vm.markNotificationRead(id, gid) },
                      onMarkAllRead = { vm.markAllNotificationsRead() },
                      initialTab = screenTabs["notifications"] ?: 0,
                      tabNavTick = tabNavTick,
                    )

                    AppScreen.Profile -> ProfileScreen(
                      session = uiState.session,
                      lookups = uiState.lookups,
                      isOnline = uiState.isOnline,
                      themeMode = themeMode,
                      baseUrl = baseUrl,
                      lastSyncedAt = lastSyncMs,
                      cachedCaseCount = cachedCaseCount,
                      cachedPayloadCount = cachedPayloadCount,
                      busy = uiState.busy,
                      onSelectTheme = { mode -> vm.setThemeMode(mode) },
                      onOpenAuth = { staff -> vm.openAuthSheet(staff) },
                      onSyncNow = { vm.syncAllData(silent = false) },
                      onSaveServerUrl = { url -> vm.updateServerUrl(url) },
                      onUpdateCitizenProfile = { fn, em, addr, g, dob, d -> vm.updateCitizenProfile(fn, em, addr, g, dob, d) },
                      onRequestEmailVerification = { em -> vm.requestEmailVerification(em) },
                      onVerifyEmail = { em, otp -> vm.verifyEmail(em, otp) },
                      onUpdateOfficerProfile = { fn, em, ph -> vm.updateOfficerProfile(fn, em, ph) },
                      onChangeOfficerPassword = { cur, nxt -> vm.changeOfficerPassword(cur, nxt) },
                      onLogout = { vm.logout() },
                    )
                  }
                }
              }
            }
          }
        }
      }
    }

    if (uiState.showAuthSheet) {
      AuthFullScreen(
        defaultStaff = uiState.authDefaultStaff,
        busy = uiState.busy,
        baseUrl = baseUrl,
        lookups = uiState.lookups,
        onDismiss = { vm.closeAuthSheet() },
        onRequestOtp = { mob -> vm.requestCitizenOtp(mob) },
        onVerifyOtp = { mob, otp, fn, em, dist -> vm.verifyCitizenOtp(mob, otp, fn, em, dist) },
        onOfficerLogin = { user, pass -> vm.loginOfficer(user, pass) },
        onForgotPassword = { id -> vm.forgotPassword(id) },
        onResetPassword = { id, otp, pw -> vm.resetPassword(id, otp, pw) },
        onSaveServerUrl = { url -> vm.updateServerUrl(url) },
      )
    }
  }
}

private fun openOrShareDownloadedFile(context: Context, file: File, onError: (String) -> Unit) {
  runCatching {
    val uri = FileProvider.getUriForFile(context, "${context.packageName}.fileprovider", file)
    val ext = file.extension.lowercase()
    val mime = MimeTypeMap.getSingleton().getMimeTypeFromExtension(ext) ?: "application/octet-stream"
    val viewIntent = Intent(Intent.ACTION_VIEW).apply {
      setDataAndType(uri, mime)
      addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
    }
    try {
      context.startActivity(Intent.createChooser(viewIntent, "Open ${file.name}"))
    } catch (_: Exception) {
      val shareIntent = Intent(Intent.ACTION_SEND).apply {
        type = mime
        putExtra(Intent.EXTRA_STREAM, uri)
        addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
      }
      context.startActivity(Intent.createChooser(shareIntent, "Share ${file.name}"))
    }
  }.onFailure {
    onError("Saved to ${file.name}, but no app could open it.")
  }
}
