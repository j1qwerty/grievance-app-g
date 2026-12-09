import shutil
import sqlite3
import tempfile
import unittest
from contextlib import closing
from pathlib import Path

from backup_restore import create_backup, restore_backup, verify_backup, verify_restore


def _references(database: Path) -> list[str]:
    with closing(sqlite3.connect(database)) as connection:
        return [row[0] for row in connection.execute("SELECT reference FROM grievances ORDER BY id")]


class BackupRestoreTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="grievance-backup-tests-")
        self.root = Path(self.temporary.name)
        self.source_database = self.root / "live" / "grievance.sqlite"
        self.source_database.parent.mkdir(parents=True)
        self.source_storage = self.root / "live" / "storage"
        self.source_storage.mkdir()
        self.writer = sqlite3.connect(self.source_database)
        self.writer.execute("PRAGMA journal_mode=WAL")
        self.writer.execute("CREATE TABLE grievances (id INTEGER PRIMARY KEY, reference TEXT NOT NULL)")
        self.writer.execute("INSERT INTO grievances(reference) VALUES ('GRV-001')")
        self.writer.commit()
        (self.source_storage / "document.txt").write_text("original upload contents\n", encoding="utf-8")
        self.backup_directory = self.root / "backups" / "snapshot-1"

    def tearDown(self):
        self.writer.close()
        self.temporary.cleanup()

    def test_backup_includes_committed_wal_and_restores_database_and_uploads(self):
        # The writer remains open in WAL mode while the backup is taken.
        result = create_backup(self.source_database, self.source_storage, self.backup_directory)
        self.assertTrue(result["valid"])

        # Changes committed after the backup must not leak into the earlier snapshot.
        self.writer.execute("INSERT INTO grievances(reference) VALUES ('GRV-002')")
        self.writer.commit()

        restored = self.root / "restore" / "drill"
        result = restore_backup(self.backup_directory, restored)
        self.assertTrue(result["restored"])
        self.assertEqual("original upload contents\n", (restored / "storage" / "document.txt").read_text(encoding="utf-8"))
        with closing(sqlite3.connect(restored / "database.sqlite")) as connection:
            references = [row[0] for row in connection.execute("SELECT reference FROM grievances ORDER BY id")]
        self.assertEqual(["GRV-001"], references)
        self.assertEqual(1, verify_backup(self.backup_directory)["storageFiles"])

    def test_verification_rejects_changed_upload(self):
        create_backup(self.source_database, self.source_storage, self.backup_directory)
        (self.backup_directory / "storage" / "document.txt").write_text("tampered\n", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Storage does not match"):
            verify_backup(self.backup_directory)

    def test_restore_refuses_to_overwrite_existing_destination(self):
        create_backup(self.source_database, self.source_storage, self.backup_directory)
        destination = self.root / "restore" / "existing"
        destination.mkdir(parents=True)
        marker = destination / "keep.txt"
        marker.write_text("keep", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "already exists"):
            restore_backup(self.backup_directory, destination)
        self.assertEqual("keep", marker.read_text(encoding="utf-8"))

    def test_verification_drill_restores_without_touching_the_backup(self):
        # `verify` is the command an operator runs. It restores into a throwaway directory and must
        # leave nothing behind and leave the snapshot itself untouched.
        create_backup(self.source_database, self.source_storage, self.backup_directory)
        before = verify_backup(self.backup_directory)

        result = verify_restore(self.backup_directory)

        self.assertTrue(result["restored"])
        self.assertTrue(result["verificationRestore"])
        self.assertEqual(before["storageFiles"], result["storageFiles"])
        self.assertEqual(before, verify_backup(self.backup_directory))
        # The drill must not leave the restored copy on the operator's disk.
        self.assertFalse(Path(result["destination"]).exists())

    def test_backup_refuses_to_overwrite_an_existing_output_directory(self):
        create_backup(self.source_database, self.source_storage, self.backup_directory)
        marker = self.backup_directory / "storage" / "document.txt"
        original = marker.read_text(encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "already exists"):
            create_backup(self.source_database, self.source_storage, self.backup_directory)
        self.assertEqual(original, marker.read_text(encoding="utf-8"))

    def test_closing_connections_release_the_restored_database(self):
        # `with sqlite3.connect(...)` ends the transaction but never closes the handle. The leak is
        # invisible on Linux, where an open file may still be unlinked, but it fails
        # TemporaryDirectory.cleanup on Windows and would mask the real assertion behind it.
        restored = self.root / "restore" / "drill"
        create_backup(self.source_database, self.source_storage, self.backup_directory)
        restore_backup(self.backup_directory, restored)
        self.assertEqual(["GRV-001"], _references(restored / "database.sqlite"))
        (restored / "database.sqlite").rename(restored / "renamed.sqlite")
        self.assertTrue((restored / "renamed.sqlite").is_file())

    def test_verification_rejects_a_tampered_database(self):
        # Storage tampering is covered above; the database checksum must catch its own equivalent,
        # otherwise a restore could silently pair one tenant's rows with another tenant's uploads.
        create_backup(self.source_database, self.source_storage, self.backup_directory)
        with closing(sqlite3.connect(self.backup_directory / "database.sqlite")) as connection:
            connection.execute("UPDATE grievances SET reference='GRV-999' WHERE id=1")
            connection.commit()
        with self.assertRaisesRegex(ValueError, "checksum"):
            verify_backup(self.backup_directory)

    def test_backup_refuses_symbolic_links_in_upload_storage(self):
        target = self.root / "outside.txt"
        target.write_text("outside", encoding="utf-8")
        link = self.source_storage / "linked.txt"
        try:
            link.symlink_to(target)
        except (OSError, NotImplementedError):
            self.skipTest("symbolic links are not supported in this environment")
        with self.assertRaisesRegex(ValueError, "Symbolic links"):
            create_backup(self.source_database, self.source_storage, self.backup_directory)


if __name__ == "__main__":
    unittest.main()
