#!/usr/bin/env python3
"""Create and verify coordinated SQLite + upload-storage backup snapshots.

Uses Python's standard library only. Database snapshots use SQLite's online backup
API so committed WAL transactions are included; the storage tree is copied separately.
For a consistent database/storage pair, quiesce uploads and file-changing operations
for the duration of the backup.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
import shutil
import sqlite3
import sys
import tempfile
from datetime import datetime, timezone
from pathlib import Path, PurePosixPath
from typing import Any

FORMAT_VERSION = 1
DATABASE_NAME = "database.sqlite"
STORAGE_NAME = "storage"
MANIFEST_NAME = "manifest.json"
RESTORED_MANIFEST_NAME = "backup-manifest.json"


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def _sqlite_uri(path: Path) -> str:
    return path.resolve().as_uri() + "?mode=ro"


def _check_database(path: Path) -> None:
    if not path.is_file():
        raise ValueError(f"SQLite database file is missing: {path}")
    connection = None
    try:
        connection = sqlite3.connect(_sqlite_uri(path), uri=True, timeout=30)
        rows = connection.execute("PRAGMA integrity_check").fetchall()
        if rows != [("ok",)]:
            detail = "; ".join(str(row[0]) for row in rows[:10])
            raise ValueError(f"SQLite integrity_check failed for {path}: {detail}")
    except sqlite3.Error as error:
        raise ValueError(f"Could not verify SQLite database {path}: {error}") from error
    finally:
        if connection is not None:
            connection.close()


def _storage_inventory(root: Path) -> dict[str, dict[str, Any]]:
    if root.is_symlink() or not root.is_dir():
        raise ValueError(f"Storage path must be a real directory: {root}")
    inventory: dict[str, dict[str, Any]] = {}
    for path in sorted(root.rglob("*")):
        if path.is_symlink():
            raise ValueError(f"Symbolic links are not supported in backup storage: {path}")
        if path.is_dir():
            continue
        if not path.is_file():
            raise ValueError(f"Unsupported non-regular storage entry: {path}")
        relative = path.relative_to(root).as_posix()
        inventory[relative] = {"size": path.stat().st_size, "sha256": sha256_file(path)}
    return inventory


def _validate_relative_path(value: str) -> None:
    path = PurePosixPath(value)
    if not value or path.is_absolute() or value in (".", "..") or ".." in path.parts:
        raise ValueError(f"Unsafe relative storage path in manifest: {value!r}")


def _read_manifest(backup_dir: Path) -> dict[str, Any]:
    manifest_path = backup_dir / MANIFEST_NAME
    if not manifest_path.is_file():
        raise ValueError(f"Backup manifest is missing: {manifest_path}")
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        raise ValueError(f"Backup manifest cannot be read: {error}") from error
    if not isinstance(manifest, dict) or manifest.get("formatVersion") != FORMAT_VERSION:
        raise ValueError("Unsupported or invalid backup manifest format")
    database = manifest.get("database")
    storage = manifest.get("storage")
    if not isinstance(database, dict) or database.get("file") != DATABASE_NAME:
        raise ValueError("Backup manifest has an invalid database entry")
    if not isinstance(database.get("sha256"), str) or len(database["sha256"]) != 64:
        raise ValueError("Backup manifest has an invalid database checksum")
    if not isinstance(storage, dict) or storage.get("directory") != STORAGE_NAME:
        raise ValueError("Backup manifest has an invalid storage entry")
    files = storage.get("files")
    if not isinstance(files, dict):
        raise ValueError("Backup manifest has an invalid storage inventory")
    for relative, details in files.items():
        if not isinstance(relative, str):
            raise ValueError("Backup manifest storage paths must be strings")
        _validate_relative_path(relative)
        if (
            not isinstance(details, dict)
            or not isinstance(details.get("size"), int)
            or isinstance(details.get("size"), bool)
            or details["size"] < 0
            or not isinstance(details.get("sha256"), str)
            or len(details["sha256"]) != 64
        ):
            raise ValueError(f"Backup manifest has invalid metadata for {relative!r}")
    return manifest


def _verify_data_tree(root: Path, manifest: dict[str, Any]) -> None:
    database = root / DATABASE_NAME
    expected_hash = manifest["database"]["sha256"]
    if not database.is_file() or sha256_file(database) != expected_hash:
        raise ValueError("Restored database checksum does not match the backup manifest")
    _check_database(database)

    storage = root / STORAGE_NAME
    actual_files = _storage_inventory(storage)
    expected_files = manifest["storage"]["files"]
    if actual_files != expected_files:
        missing = sorted(set(expected_files) - set(actual_files))
        extra = sorted(set(actual_files) - set(expected_files))
        changed = sorted(
            key for key in set(actual_files) & set(expected_files)
            if actual_files[key] != expected_files[key]
        )
        details = []
        if missing:
            details.append(f"missing files: {missing[:10]}")
        if extra:
            details.append(f"unexpected files: {extra[:10]}")
        if changed:
            details.append(f"changed files: {changed[:10]}")
        raise ValueError("Storage does not match the backup manifest (" + "; ".join(details) + ")")


def verify_backup(backup_dir: str | Path) -> dict[str, Any]:
    backup = Path(backup_dir).expanduser().resolve()
    if not backup.is_dir():
        raise ValueError(f"Backup directory does not exist: {backup}")
    manifest = _read_manifest(backup)
    _verify_data_tree(backup, manifest)
    return {
        "valid": True,
        "createdAtUtc": manifest.get("createdAtUtc"),
        "storageFiles": len(manifest["storage"]["files"]),
        "databaseSha256": manifest["database"]["sha256"],
    }


def create_backup(database_path: str | Path, storage_path: str | Path, output_dir: str | Path) -> dict[str, Any]:
    database = Path(database_path).expanduser().resolve()
    storage_arg = Path(storage_path).expanduser()
    if storage_arg.is_symlink():
        raise ValueError(f"Storage path must not be a symbolic link: {storage_arg}")
    storage = storage_arg.resolve()
    output_arg = Path(output_dir).expanduser()
    output = output_arg.parent.resolve() / output_arg.name

    if not database.is_file():
        raise ValueError(f"SQLite database file does not exist: {database}")
    _storage_inventory(storage)
    if output.exists():
        raise ValueError(f"Backup output already exists; refusing to overwrite it: {output}")
    if output == storage or storage in output.parents:
        raise ValueError("Backup output must be outside the live storage directory")

    output.parent.mkdir(parents=True, exist_ok=True)
    temporary = Path(tempfile.mkdtemp(prefix=f".{output.name}.tmp-", dir=output.parent))
    try:
        database_copy = temporary / DATABASE_NAME
        source_connection = None
        target_connection = None
        try:
            source_connection = sqlite3.connect(_sqlite_uri(database), uri=True, timeout=30)
            target_connection = sqlite3.connect(str(database_copy), timeout=30)
            source_connection.backup(target_connection)
            target_connection.commit()
        except sqlite3.Error as error:
            raise ValueError(f"SQLite online backup failed: {error}") from error
        finally:
            if target_connection is not None:
                target_connection.close()
            if source_connection is not None:
                source_connection.close()

        _check_database(database_copy)
        shutil.copytree(storage, temporary / STORAGE_NAME, copy_function=shutil.copy2, symlinks=True)
        files = _storage_inventory(temporary / STORAGE_NAME)
        manifest = {
            "formatVersion": FORMAT_VERSION,
            "createdAtUtc": datetime.now(timezone.utc).isoformat(),
            "database": {"file": DATABASE_NAME, "sha256": sha256_file(database_copy)},
            "storage": {"directory": STORAGE_NAME, "files": files},
        }
        (temporary / MANIFEST_NAME).write_text(
            json.dumps(manifest, indent=2, sort_keys=True) + "\n", encoding="utf-8"
        )
        _verify_data_tree(temporary, manifest)
        os.rename(temporary, output)
    except Exception:
        shutil.rmtree(temporary, ignore_errors=True)
        raise
    return verify_backup(output)


def restore_backup(backup_dir: str | Path, destination_dir: str | Path) -> dict[str, Any]:
    backup = Path(backup_dir).expanduser().resolve()
    destination_arg = Path(destination_dir).expanduser()
    destination = destination_arg.parent.resolve() / destination_arg.name
    if destination.exists():
        raise ValueError(f"Restore destination already exists; refusing to overwrite it: {destination}")
    if destination == backup or destination in backup.parents or backup in destination.parents:
        raise ValueError("Restore destination and backup directory must not contain one another")

    verify_backup(backup)
    manifest = _read_manifest(backup)
    destination.parent.mkdir(parents=True, exist_ok=True)
    temporary = Path(tempfile.mkdtemp(prefix=f".{destination.name}.restore-tmp-", dir=destination.parent))
    try:
        shutil.copy2(backup / DATABASE_NAME, temporary / DATABASE_NAME)
        shutil.copytree(backup / STORAGE_NAME, temporary / STORAGE_NAME, copy_function=shutil.copy2)
        shutil.copy2(backup / MANIFEST_NAME, temporary / RESTORED_MANIFEST_NAME)
        _verify_data_tree(temporary, manifest)
        os.rename(temporary, destination)
    except Exception:
        shutil.rmtree(temporary, ignore_errors=True)
        raise
    _verify_data_tree(destination, manifest)
    return {
        "restored": True,
        "destination": str(destination),
        "databasePath": str(destination / DATABASE_NAME),
        "storagePath": str(destination / STORAGE_NAME),
        "storageFiles": len(manifest["storage"]["files"]),
    }


def verify_restore(backup_dir: str | Path) -> dict[str, Any]:
    backup = Path(backup_dir).expanduser().resolve()
    with tempfile.TemporaryDirectory(prefix="grievance-restore-check-") as parent:
        result = restore_backup(backup, Path(parent) / "restored")
        result["verificationRestore"] = True
        return result


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    create = commands.add_parser("create", help="create a new SQLite + storage backup directory")
    create.add_argument("--database", required=True, help="live SQLite DATABASE_PATH")
    create.add_argument("--storage", required=True, help="live STORAGE_PATH directory")
    create.add_argument("--output", required=True, help="new backup directory; must not already exist")
    verify = commands.add_parser("verify", help="verify a backup and perform an isolated restore drill")
    verify.add_argument("--backup-dir", required=True)
    restore = commands.add_parser("restore", help="restore a backup into a new, non-existing directory")
    restore.add_argument("--backup-dir", required=True)
    restore.add_argument("--destination", required=True, help="new restore directory; never overwrites existing paths")
    args = parser.parse_args(argv)
    try:
        if args.command == "create":
            result = create_backup(args.database, args.storage, args.output)
        elif args.command == "verify":
            result = verify_restore(args.backup_dir)
        else:
            result = restore_backup(args.backup_dir, args.destination)
        print(json.dumps(result, indent=2, sort_keys=True))
        return 0
    except (OSError, ValueError, sqlite3.Error) as error:
        print(f"Backup/restore error: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
