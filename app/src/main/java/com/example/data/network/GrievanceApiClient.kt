package com.example.data.network

import android.content.Context
import com.example.data.local.SessionPreferences
import com.example.data.model.SelectedFile
import java.io.File
import java.io.IOException
import java.net.URLEncoder
import java.util.concurrent.TimeUnit
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.MultipartBody
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import org.json.JSONArray
import org.json.JSONObject

class ApiException(
  override val message: String,
  val statusCode: Int = 0,
  val isNetworkError: Boolean = false,
) : IOException(message)

data class ApiRawResponse(
  val data: Any?,
  val message: String,
)

class GrievanceApiClient(
  private val context: Context,
  private val prefs: SessionPreferences,
) {
  private val jsonMediaType = "application/json; charset=utf-8".toMediaType()
  private val refreshMutex = Mutex()

  @Volatile var accessToken: String = ""
  @Volatile var refreshToken: String = ""
  @Volatile var baseUrl: String = SessionPreferences.DEFAULT_API_BASE_URL

  private val client = OkHttpClient.Builder()
    .connectTimeout(15, TimeUnit.SECONDS)
    .readTimeout(30, TimeUnit.SECONDS)
    .writeTimeout(45, TimeUnit.SECONDS)
    .build()

  suspend fun initFromPrefs() {
    baseUrl = prefs.getBaseUrl()
    prefs.loadSession()?.let {
      accessToken = it.accessToken
      refreshToken = it.refreshToken
    }
  }

  fun setTokens(access: String, refresh: String) {
    accessToken = access
    refreshToken = refresh
  }

  fun clearTokens() {
    accessToken = ""
    refreshToken = ""
  }

  private fun encode(v: String): String = URLEncoder.encode(v, "UTF-8")

  private fun buildUrl(path: String): String {
    val cleanBase = baseUrl.trimEnd('/')
    val cleanPath = if (path.startsWith("/")) path else "/$path"
    return "$cleanBase$cleanPath"
  }

  suspend fun getObject(path: String): JSONObject =
    (request("GET", path).data as? JSONObject) ?: JSONObject()

  suspend fun getArray(path: String): JSONArray =
    (request("GET", path).data as? JSONArray) ?: JSONArray()

  suspend fun postObject(path: String, body: JSONObject? = null): ApiRawResponse =
    request("POST", path, body)

  suspend fun patchObject(path: String, body: JSONObject? = null): ApiRawResponse =
    request("PATCH", path, body)

  suspend fun putObject(path: String, body: JSONObject? = null): ApiRawResponse =
    request("PUT", path, body)

  suspend fun uploadMultipart(
    path: String,
    fields: Map<String, String>,
    file: SelectedFile,
  ): ApiRawResponse = withContext(Dispatchers.IO) {
    val multipartBuilder = MultipartBody.Builder().setType(MultipartBody.FORM)
    fields.forEach { (k, v) -> if (v.isNotBlank()) multipartBuilder.addFormDataPart(k, v) }
    val mediaType = runCatching { file.mimeType.toMediaType() }.getOrElse { "application/octet-stream".toMediaType() }
    multipartBuilder.addFormDataPart("file", file.name, file.bytes.toRequestBody(mediaType))
    executeWithRetry(path) {
      Request.Builder()
        .url(buildUrl(path))
        .post(multipartBuilder.build())
        .applyCommonHeaders()
        .build()
    }
  }

  suspend fun downloadFile(path: String, fallbackFileName: String): File = withContext(Dispatchers.IO) {
    val url = buildUrl(path)
    var response = executeRawRequest(
      Request.Builder().url(url).get().applyCommonHeaders().build()
    )
    if (response.code == 401 && refreshToken.isNotBlank()) {
      response.close()
      if (tryRefreshToken()) {
        response = executeRawRequest(
          Request.Builder().url(url).get().applyCommonHeaders().build()
        )
      }
    }
    response.use { res ->
      if (!res.isSuccessful) {
        val errBody = res.body?.string().orEmpty()
        val msg = runCatching { JSONObject(errBody).optString("message") }.getOrNull()
          ?.ifBlank { null } ?: "Download failed (${res.code})"
        throw ApiException(msg, res.code)
      }
      val bytes = res.body?.bytes() ?: throw ApiException("Empty file received.", res.code)
      val disposition = res.header("Content-Disposition").orEmpty()
      val headerName = Regex("filename=\"?([^\";]+)\"?").find(disposition)?.groupValues?.getOrNull(1)
      val safeName = (headerName ?: fallbackFileName).replace(Regex("[^a-zA-Z0-9._-]"), "_")
      val dir = File(context.cacheDir, "downloads").apply { mkdirs() }
      val target = File(dir, safeName)
      target.writeBytes(bytes)
      target
    }
  }

  private suspend fun request(method: String, path: String, body: JSONObject? = null): ApiRawResponse =
    withContext(Dispatchers.IO) {
      executeWithRetry(path) {
        val builder = Request.Builder().url(buildUrl(path)).applyCommonHeaders()
        val reqBody = (body?.toString() ?: "{}").toRequestBody(jsonMediaType)
        when (method) {
          "GET" -> builder.get()
          "POST" -> builder.post(if (body == null) "".toRequestBody(jsonMediaType) else reqBody)
          "PATCH" -> builder.patch(reqBody)
          "PUT" -> builder.put(reqBody)
          else -> builder.method(method, reqBody)
        }.build()
      }
    }

  private fun Request.Builder.applyCommonHeaders(): Request.Builder {
    header("Accept", "application/json")
    header("X-Client-Platform", "mobile")
    if (accessToken.isNotBlank()) {
      header("Authorization", "Bearer $accessToken")
    }
    return this
  }

  private fun executeRawRequest(req: Request) = try {
    client.newCall(req).execute()
  } catch (e: IOException) {
    throw ApiException(
      message = "Unable to reach the Grievance server. Showing offline data when available.",
      isNetworkError = true,
    )
  }

  private suspend fun executeWithRetry(path: String, buildReq: () -> Request): ApiRawResponse {
    var response = executeRawRequest(buildReq())
    if (response.code == 401 && refreshToken.isNotBlank() && path != "/auth/refresh") {
      response.close()
      if (tryRefreshToken()) {
        response = executeRawRequest(buildReq())
      }
    }
    return response.use { res ->
      val text = res.body?.string().orEmpty()
      val json = runCatching { JSONObject(text) }.getOrNull()
      if (!res.isSuccessful) {
        val serverMsg = json?.optString("message")?.ifBlank { null }
          ?: extractValidationError(json)
          ?: "Request failed (${res.code})"
        throw ApiException(serverMsg, res.code)
      }
      val data = json?.opt("data")?.takeUnless { it == JSONObject.NULL }
      val message = json?.optString("message").orEmpty()
      ApiRawResponse(data = data, message = message)
    }
  }

  private fun extractValidationError(json: JSONObject?): String? {
    val errors = json?.optJSONObject("errors") ?: return null
    val keys = errors.keys()
    while (keys.hasNext()) {
      val k = keys.next()
      val arr = errors.optJSONArray(k)
      if (arr != null && arr.length() > 0) return "$k: ${arr.optString(0)}"
    }
    return null
  }

  private suspend fun tryRefreshToken(): Boolean = refreshMutex.withLock {
    if (refreshToken.isBlank()) return false
    return try {
      val req = Request.Builder()
        .url(buildUrl("/auth/refresh"))
        .header("Accept", "application/json")
        .header("X-Client-Platform", "mobile")
        .post(JSONObject().put("refreshToken", refreshToken).toString().toRequestBody(jsonMediaType))
        .build()
      client.newCall(req).execute().use { res ->
        if (!res.isSuccessful) return false
        val root = JSONObject(res.body?.string().orEmpty())
        val session = root.optJSONObject("data")?.optJSONObject("session") ?: return false
        val newAccess = session.optString("accessToken")
        val newRefresh = session.optString("refreshToken")
        if (newAccess.isBlank() || newRefresh.isBlank()) return false
        accessToken = newAccess
        refreshToken = newRefresh
        prefs.updateTokens(newAccess, newRefresh)
        true
      }
    } catch (_: Exception) {
      false
    }
  }

  // Helper query string builder
  fun pathWithQuery(basePath: String, params: Map<String, String?>): String {
    val entries = params.entries.filter { !it.value.isNullOrBlank() }
    if (entries.isEmpty()) return basePath
    val qs = entries.joinToString("&") { "${encode(it.key)}=${encode(it.value!!)}" }
    return "$basePath?$qs"
  }
}
