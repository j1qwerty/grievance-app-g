package com.example.data.local

import androidx.room.Entity
import androidx.room.PrimaryKey

@Entity(tableName = "cached_payloads")
data class CachedPayloadEntity(
  @PrimaryKey val cacheKey: String,
  val payloadJson: String,
  val updatedAt: Long = System.currentTimeMillis(),
)

@Entity(tableName = "cached_cases", primaryKeys = ["queueKey", "id"])
data class CachedCaseEntity(
  val queueKey: String,
  val id: String,
  val referenceNo: String,
  val title: String,
  val status: String,
  val requesterName: String?,
  val requesterMobile: String?,
  val jurisdictionName: String,
  val categoryName: String,
  val priorityName: String,
  val assigneeName: String?,
  val designationName: String?,
  val slaDueAt: String?,
  val slaBreachedAt: String?,
  val escalationLevel: Int,
  val hasUnreadCitizenUpdate: Boolean,
  val hasPendingTransferRequest: Boolean,
  val createdAt: String?,
  val sortIndex: Int,
  val cachedAt: Long = System.currentTimeMillis(),
)

@Entity(tableName = "cached_notifications")
data class CachedNotificationEntity(
  @PrimaryKey val id: String,
  val eventCode: String,
  val title: String,
  val message: String,
  val channel: String,
  val deliveryStatus: String,
  val readAt: String?,
  val createdAt: String?,
  val grievanceId: String?,
  val sortIndex: Int,
  val cachedAt: Long = System.currentTimeMillis(),
)

@Entity(tableName = "offline_drafts")
data class OfflineDraftEntity(
  @PrimaryKey(autoGenerate = true) val id: Long = 0,
  val requesterName: String,
  val requesterMobile: String,
  val requesterEmail: String,
  val requesterAddress: String,
  val jurisdictionId: String,
  val jurisdictionName: String,
  val categoryId: String,
  val categoryName: String,
  val priorityId: String,
  val priorityName: String,
  val title: String,
  val description: String,
  val incidentDate: String,
  val location: String,
  val createdAt: Long = System.currentTimeMillis(),
)
