"""Invariants of the generated SQL Server schema.

These assertions exist because a broken generator fails silently: it still writes a file, and the
damage only shows up when SQL Server refuses to create a table or index. Each case below was a real
failure during the initial generation.

Run from ``backend-dotnet``:  python3 -m unittest discover -s scripts -p 'test_*.py'
"""

from __future__ import annotations

import re
import unittest
from pathlib import Path

from generate_sqlserver_schema import generate

ROOT = Path(__file__).resolve().parent.parent
SQLITE_SCHEMA = ROOT / "Grievance.Persistence" / "Database" / "schema.sql"
GENERATED_SCHEMA = ROOT / "Grievance.Persistence" / "Database" / "schema.sqlserver.sql"


class GeneratedSchemaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.sqlite = SQLITE_SCHEMA.read_text(encoding="utf-8")
        cls.generated = generate(cls.sqlite)

    def test_regenerating_matches_the_committed_file(self) -> None:
        # The committed artefact must be what the generator produces, or the two drift silently.
        self.assertEqual(
            GENERATED_SCHEMA.read_text(encoding="utf-8"),
            self.generated,
            "schema.sqlserver.sql is stale; re-run scripts/generate_sqlserver_schema.py",
        )

    def test_every_table_and_index_is_emitted(self) -> None:
        source_tables = re.findall(r"CREATE TABLE IF NOT EXISTS (\w+)", self.sqlite)
        source_indexes = re.findall(r"CREATE (?:UNIQUE )?INDEX IF NOT EXISTS (\w+)", self.sqlite)
        for table in source_tables:
            self.assertIn(f"CREATE TABLE [dbo].[{table}]", self.generated, f"missing table {table}")
        for index in source_indexes:
            self.assertIn(f"NONCLUSTERED INDEX [{index}]", self.generated, f"missing index {index}")

    def test_foreign_keys_are_added_after_the_tables(self) -> None:
        # A referenced table must exist before its constraint, and two tables here reference each
        # other, so no ordering of inline constraints can work.
        last_table = self.generated.rindex("CREATE TABLE [dbo].")
        first_key = self.generated.index("ADD CONSTRAINT")
        self.assertGreater(first_key, last_table, "foreign keys must be emitted after all tables")
        # And not inline in any CREATE TABLE.
        for block in re.findall(r"CREATE TABLE \[dbo\]\.\[\w+\] \((.*?)\n\);", self.generated, re.DOTALL):
            self.assertNotIn("FOREIGN KEY", block)

    def test_filtered_index_keeps_its_predicate(self) -> None:
        # Dropping WHERE turns a filtered index into a global one, which would refuse a second
        # transfer request for a grievance that already has a resolved one.
        self.assertIn("[grievance_id]) WHERE status='PENDING'", self.generated)
        source_predicates = re.findall(r"CREATE (?:UNIQUE )?INDEX IF NOT EXISTS \w+ ON \w+\([^)]*\)\s*WHERE", self.sqlite)
        generated_predicates = re.findall(r"NONCLUSTERED INDEX \[\w+\] ON \[dbo\]\.\[\w+\] \([^)]*\)\s*WHERE", self.generated)
        self.assertEqual(len(source_predicates), len(generated_predicates))

    def test_indexed_and_keyed_columns_are_bounded(self) -> None:
        # NVARCHAR(MAX) cannot be indexed at all, and a foreign key needs both sides the same length.
        blocks = {
            name: body
            for name, body in re.findall(r"CREATE TABLE \[dbo\]\.\[(\w+)\] \((.*?)\n\);", self.generated, re.DOTALL)
        }
        lengths: dict[str, dict[str, int]] = {}
        for name, body in blocks.items():
            lengths[name] = {
                column: int(size)
                for column, size in re.findall(r"\[(\w+)\] NVARCHAR\((\d+)\)", body)
            }
        for table, cols in re.findall(r"CREATE (?:UNIQUE )?INDEX IF NOT EXISTS \w+ ON (\w+)\(([^)]*)\)", self.sqlite):
            for column in [c.strip().split()[0] for c in cols.split(",")]:
                # Only text columns carry a length; integer columns become BIGINT, which is a fixed
                # 8 bytes and is always indexable.
                if column not in lengths[table]:
                    self.assertIn(
                        f"[{column}] BIGINT", re.findall(rf"CREATE TABLE \[dbo\]\.\[{table}\] \((.*?)\n\);", self.generated, re.DOTALL)[0],
                        f"{table}.{column} is neither a bounded text column nor a BIGINT",
                    )
                    continue
                self.assertLessEqual(
                    lengths[table][column], 450, f"{table}.{column} is too wide to carry an index"
                )

    def test_foreign_key_pairs_share_a_length(self) -> None:
        lengths = {
            name: {column: int(size) for column, size in re.findall(r"\[(\w+)\] NVARCHAR\((\d+)\)", body)}
            for name, body in re.findall(r"CREATE TABLE \[dbo\]\.\[(\w+)\] \((.*?)\n\);", self.generated, re.DOTALL)
        }
        for table, body in re.findall(r"CREATE TABLE IF NOT EXISTS (\w+)\s*\((.*?)\n\);", self.sqlite, re.DOTALL):
            for line in body.split("\n"):
                match = re.match(
                    r"\s*FOREIGN KEY\s*\(([^)]*)\)\s*REFERENCES\s+(\w+)\s*\(([^)]*)\)", line.strip().rstrip(","),
                    re.IGNORECASE,
                )
                if not match:
                    continue
                for child, parent in zip(
                    [c.strip() for c in match.group(1).split(",")],
                    [c.strip() for c in match.group(3).split(",")],
                ):
                    self.assertEqual(
                        lengths[table][child], lengths[match.group(2)][parent],
                        f"{table}.{child} and {match.group(2)}.{parent} must share a length",
                    )

    def test_guards_are_scoped_and_idempotent(self) -> None:
        # OBJECT_ID('[dbo].[index]', 'IX') is the wrong form and silently returns NULL, so the
        # guard never held and re-applying the script failed on existing indexes.
        self.assertNotIn("OBJECT_ID(N'[dbo].[ix_", self.generated)
        self.assertNotIn("OBJECT_ID(N'[dbo].[ux_", self.generated)
        self.assertEqual(
            len(re.findall(r"IF NOT EXISTS \(SELECT 1 FROM sys\.indexes", self.generated)),
            len(re.findall(r"NONCLUSTERED INDEX \[", self.generated)),
        )

    def test_filtered_index_requires_quoted_identifier(self) -> None:
        # sqlcmd leaves QUOTED_IDENTIFIER OFF, and a filtered index is rejected without it.
        self.assertIn("SET QUOTED_IDENTIFIER ON;", self.generated)


if __name__ == "__main__":
    unittest.main()