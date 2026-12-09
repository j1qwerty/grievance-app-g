package com.example.data.local

import androidx.room.Dao
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.Query
import androidx.room.Transaction
import kotlinx.coroutines.flow.Flow

@Dao
interface GrievanceDao {

  // Key-value JSON payload cache (dashboards, lookups, details, operations)
  @Query("SELECT * FROM cached_payloads WHERE cacheKey = :key LIMIT 1")
  fun observePayload(key: String): Flow<CachedPayloadEntity?>

  @Query("SELECT * FROM cached_payloads WHERE cacheKey = :key LIMIT 1")
  suspend fun getPayload(key: String): CachedPayloadEntity?

  @Insert(onConflict = OnConflictStrategy.REPLACE)
  suspend fun upsertPayload(entity: CachedPayloadEntity)

  @Query("DELETE FROM cached_payloads WHERE cacheKey != 'lookups_public'")
  suspend fun clearPrivatePayloads()

  // Cases per queue
  @Query("SELECT * FROM cached_cases WHERE queueKey = :queueKey ORDER BY sortIndex ASC")
  fun observeCases(queueKey: String): Flow<List<CachedCaseEntity>>

  @Query("SELECT * FROM cached_cases WHERE queueKey = :queueKey ORDER BY sortIndex ASC")
  suspend fun getCases(queueKey: String): List<CachedCaseEntity>

  @Query("DELETE FROM cached_cases WHERE queueKey = :queueKey")
  suspend fun clearCasesForQueue(queueKey: String)

  @Insert(onConflict = OnConflictStrategy.REPLACE)
  suspend fun insertCases(cases: List<CachedCaseEntity>)

  @Transaction
  suspend fun replaceCasesForQueue(queueKey: String, cases: List<CachedCaseEntity>) {
    clearCasesForQueue(queueKey)
    if (cases.isNotEmpty()) insertCases(cases)
  }

  @Query("DELETE FROM cached_cases")
  suspend fun clearAllCases()

  // Notifications
  @Query("SELECT * FROM cached_notifications ORDER BY sortIndex ASC")
  fun observeNotifications(): Flow<List<CachedNotificationEntity>>

  @Query("SELECT COUNT(*) FROM cached_notifications WHERE readAt IS NULL AND deliveryStatus != 'READ'")
  fun observeUnreadNotificationCount(): Flow<Int>

  @Query("DELETE FROM cached_notifications")
  suspend fun clearNotifications()

  @Insert(onConflict = OnConflictStrategy.REPLACE)
  suspend fun insertNotifications(items: List<CachedNotificationEntity>)

  @Transaction
  suspend fun replaceNotifications(items: List<CachedNotificationEntity>) {
    clearNotifications()
    if (items.isNotEmpty()) insertNotifications(items)
  }

  @Query("UPDATE cached_notifications SET readAt = :readAt, deliveryStatus = 'READ' WHERE id = :id")
  suspend fun markNotificationRead(id: String, readAt: String)

  @Query("UPDATE cached_notifications SET readAt = :readAt, deliveryStatus = 'READ' WHERE readAt IS NULL")
  suspend fun markAllNotificationsRead(readAt: String)

  // Offline citizen drafts
  @Query("SELECT * FROM offline_drafts ORDER BY createdAt DESC")
  fun observeDrafts(): Flow<List<OfflineDraftEntity>>

  @Insert(onConflict = OnConflictStrategy.REPLACE)
  suspend fun insertDraft(draft: OfflineDraftEntity): Long

  @Query("DELETE FROM offline_drafts WHERE id = :id")
  suspend fun deleteDraft(id: Long)

  @Query("SELECT COUNT(*) FROM cached_cases")
  fun observeCachedCaseCount(): Flow<Int>

  @Query("SELECT COUNT(*) FROM cached_payloads")
  fun observeCachedPayloadCount(): Flow<Int>
}
