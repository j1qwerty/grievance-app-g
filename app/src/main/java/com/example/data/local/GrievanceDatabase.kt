package com.example.data.local

import android.content.Context
import androidx.room.Database
import androidx.room.Room
import androidx.room.RoomDatabase

@Database(
  entities = [
    CachedPayloadEntity::class,
    CachedCaseEntity::class,
    CachedNotificationEntity::class,
    OfflineDraftEntity::class,
  ],
  version = 1,
  exportSchema = false,
)
abstract class GrievanceDatabase : RoomDatabase() {
  abstract fun dao(): GrievanceDao

  companion object {
    @Volatile private var instance: GrievanceDatabase? = null

    fun getInstance(context: Context): GrievanceDatabase =
      instance ?: synchronized(this) {
        instance ?: Room.databaseBuilder(
          context.applicationContext,
          GrievanceDatabase::class.java,
          "grievance_offline_cache.db",
        ).fallbackToDestructiveMigration(dropAllTables = true).build().also { instance = it }
      }
  }
}
