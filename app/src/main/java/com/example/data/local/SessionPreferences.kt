package com.example.data.local

import android.content.Context
import androidx.datastore.core.DataStore
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.booleanPreferencesKey
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.longPreferencesKey
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import com.example.data.model.ActorType
import com.example.data.model.JsonParsers
import com.example.data.model.ModuleFlags
import com.example.data.model.SessionState
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.map
import org.json.JSONObject

private val Context.dataStore: DataStore<Preferences> by preferencesDataStore(name = "grievance_session_prefs")

class SessionPreferences(private val context: Context) {

  companion object {
    const val DEFAULT_API_BASE_URL = "http://147.93.155.185:8093/api/v1"
    private const val LEGACY_API_BASE_URL = "http://147.93.155.185:8081/api/v1"

    private val KEY_BASE_URL = stringPreferencesKey("api_base_url")
    private val KEY_ACCESS_TOKEN = stringPreferencesKey("access_token")
    private val KEY_REFRESH_TOKEN = stringPreferencesKey("refresh_token")
    private val KEY_ACTOR_TYPE = stringPreferencesKey("actor_type")
    private val KEY_USER_JSON = stringPreferencesKey("user_json")
    private val KEY_ROLES = stringPreferencesKey("roles_csv")
    private val KEY_PERMISSIONS = stringPreferencesKey("permissions_csv")
    private val KEY_LEGAL_MODULE = booleanPreferencesKey("module_legal")
    private val KEY_COMPLIANCE_MODULE = booleanPreferencesKey("module_compliance")
    private val KEY_LAST_SYNC_MS = longPreferencesKey("last_sync_ms")
    private val KEY_THEME_MODE = stringPreferencesKey("theme_mode")

    const val THEME_LIGHT = "LIGHT"
    const val THEME_DARK = "DARK"
    const val THEME_SYSTEM = "SYSTEM"
  }

  val baseUrlFlow: Flow<String> = context.dataStore.data.map { prefs ->
    val saved = prefs[KEY_BASE_URL]
    val effective = if (saved.isNullOrBlank() || saved == LEGACY_API_BASE_URL) DEFAULT_API_BASE_URL else saved
    normalizeApiUrl(effective)
  }

  val lastSyncFlow: Flow<Long> = context.dataStore.data.map { it[KEY_LAST_SYNC_MS] ?: 0L }

  val themeModeFlow: Flow<String> = context.dataStore.data.map { it[KEY_THEME_MODE] ?: THEME_LIGHT }

  suspend fun getBaseUrl(): String = baseUrlFlow.first()

  suspend fun setBaseUrl(rawUrl: String) {
    val normalized = normalizeApiUrl(rawUrl)
    context.dataStore.edit { it[KEY_BASE_URL] = normalized }
  }

  suspend fun setThemeMode(mode: String) {
    val valid = when (mode.uppercase()) {
      THEME_DARK -> THEME_DARK
      THEME_SYSTEM -> THEME_SYSTEM
      else -> THEME_LIGHT
    }
    context.dataStore.edit { it[KEY_THEME_MODE] = valid }
  }

  suspend fun saveSession(session: SessionState) {
    context.dataStore.edit { prefs ->
      prefs[KEY_ACCESS_TOKEN] = session.accessToken
      prefs[KEY_REFRESH_TOKEN] = session.refreshToken
      prefs[KEY_ACTOR_TYPE] = session.actorType.name
      prefs[KEY_USER_JSON] = JsonParsers.userToJson(session.user).toString()
      prefs[KEY_ROLES] = session.roles.joinToString(",")
      prefs[KEY_PERMISSIONS] = session.permissions.joinToString(",")
      prefs[KEY_LEGAL_MODULE] = session.modules.legalManagement
      prefs[KEY_COMPLIANCE_MODULE] = session.modules.complianceManagement
    }
  }

  suspend fun updateTokens(accessToken: String, refreshToken: String) {
    context.dataStore.edit { prefs ->
      prefs[KEY_ACCESS_TOKEN] = accessToken
      prefs[KEY_REFRESH_TOKEN] = refreshToken
    }
  }

  suspend fun loadSession(): SessionState? {
    val prefs = context.dataStore.data.first()
    val actorRaw = prefs[KEY_ACTOR_TYPE] ?: return null
    val userJson = prefs[KEY_USER_JSON] ?: return null
    val actorType = runCatching { ActorType.valueOf(actorRaw) }.getOrNull() ?: return null
    val user = runCatching { JsonParsers.parseUser(JSONObject(userJson)) }.getOrNull() ?: return null
    val roles = (prefs[KEY_ROLES] ?: "").split(",").filter { it.isNotBlank() }
    val permissions = (prefs[KEY_PERMISSIONS] ?: "").split(",").filter { it.isNotBlank() }.toSet()
    val modules = ModuleFlags(
      legalManagement = prefs[KEY_LEGAL_MODULE] ?: false,
      complianceManagement = prefs[KEY_COMPLIANCE_MODULE] ?: false,
    )
    return SessionState(
      actorType = actorType,
      user = user,
      roles = roles,
      permissions = permissions,
      modules = modules,
      accessToken = prefs[KEY_ACCESS_TOKEN] ?: "",
      refreshToken = prefs[KEY_REFRESH_TOKEN] ?: "",
    )
  }

  suspend fun clearSession() {
    context.dataStore.edit { prefs ->
      prefs.remove(KEY_ACCESS_TOKEN)
      prefs.remove(KEY_REFRESH_TOKEN)
      prefs.remove(KEY_ACTOR_TYPE)
      prefs.remove(KEY_USER_JSON)
      prefs.remove(KEY_ROLES)
      prefs.remove(KEY_PERMISSIONS)
      prefs.remove(KEY_LEGAL_MODULE)
      prefs.remove(KEY_COMPLIANCE_MODULE)
    }
  }

  suspend fun recordSyncTimestamp(epochMs: Long = System.currentTimeMillis()) {
    context.dataStore.edit { it[KEY_LAST_SYNC_MS] = epochMs }
  }

  fun normalizeApiUrl(raw: String): String {
    val trimmed = raw.trim().trimEnd('/')
    if (trimmed.isBlank()) return DEFAULT_API_BASE_URL
    return if (trimmed.endsWith("/api/v1")) trimmed else "$trimmed/api/v1"
  }
}
