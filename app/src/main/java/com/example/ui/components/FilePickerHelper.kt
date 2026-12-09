package com.example.ui.components

import android.content.Context
import android.net.Uri
import android.provider.OpenableColumns
import com.example.data.model.SelectedFile

fun readUriToSelectedFile(context: Context, uri: Uri, maxBytes: Long = 10L * 1024L * 1024L): Result<SelectedFile> {
  return runCatching {
    val resolver = context.contentResolver
    var name = "attachment"
    resolver.query(uri, arrayOf(OpenableColumns.DISPLAY_NAME), null, null, null)?.use { cursor ->
      if (cursor.moveToFirst()) {
        val idx = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME)
        if (idx >= 0) name = cursor.getString(idx) ?: name
      }
    }
    val mimeType = resolver.getType(uri) ?: "application/octet-stream"
    val bytes = resolver.openInputStream(uri)?.use { it.readBytes() }
      ?: error("Could not read selected file.")
    if (bytes.size > maxBytes) {
      error("File '$name' exceeds the 10 MB size limit.")
    }
    SelectedFile(name = name, mimeType = mimeType, bytes = bytes)
  }
}
