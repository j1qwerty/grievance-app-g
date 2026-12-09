#!/usr/bin/env python3
"""Generate the SQL Server schema from the SQLite ``schema.sql``.

The application has one portable schema and two engines. SQLite's DDL is written by hand; this
script derives the SQL Server form so the two cannot drift by hand-editing. 49 tables and 61
indexes is too much to keep in step manually, and a column present on one engine only is a
production-only failure.

Type mapping, and why:

``TEXT``     -> ``NVARCHAR(n)``. The application compares these as strings, so character set and
               comparison semantics must match SQLite.
``INTEGER``  -> ``BIGINT``. SQLite integers are 64-bit; ``INT`` would overflow.

Column length is not a free choice. Three SQL Server rules constrain it at once:

1. A column in an index key must be bounded. ``NVARCHAR(MAX)`` cannot be indexed at all.
2. A nonclustered index key must fit 1700 bytes (2016+), shared across its columns at two bytes
   per NVARCHAR character.
3. The two sides of a foreign key must be declared with exactly the same length and scale.

Rule 3 is why identifier columns get a single fixed width. Every referenced column in this schema
is a primary key of an id-like text column whose values are short (``USR_9f3a...``, ``JUR_LUCKNOW``),
so one width for all identifiers satisfies rule 3 everywhere and leaves enough of the 1700-byte
budget for the widest composite index (six columns) to fit. The remaining columns in that index --
status codes, names, sort keys -- are given whatever budget is left, so they are not truncated to
fit an arbitrary constant.

``DEFAULT CURRENT_TIMESTAMP`` becomes ``DEFAULT SYSUTCDATETIME()``: SQLite's ``CURRENT_TIMESTAMP``
is UTC, which ``SYSUTCDATETIME`` matches. ``GETDATE()`` would silently start storing local time.

``IF NOT EXISTS`` has no T-SQL equivalent, so each object is wrapped in an ``IF OBJECT_ID(...)
IS NULL`` guard, keeping the script idempotent the way the SQLite script is.

Run from ``backend-dotnet``:  python3 scripts/generate_sqlserver_schema.py
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

MAX_INDEX_KEY_BYTES = 1700
MAX_NVARCHAR_CHARS = 450
IDENTIFIER_CHARS = 64
BIGINT_BYTES = 8

TABLE_RE = re.compile(r"CREATE TABLE IF NOT EXISTS\s+(?P<name>\w+)\s*\((?P<body>.*?)\n\);", re.DOTALL)
INDEX_RE = re.compile(
    r"CREATE\s+(?P<unique>UNIQUE\s+)?INDEX IF NOT EXISTS\s+(?P<name>\w+)\s+ON\s+(?P<table>\w+)\s*\((?P<cols>[^)]*)\)"
    r"(?:\s*WHERE\s+(?P<predicate>[^;]+?))?\s*;",
    re.DOTALL | re.IGNORECASE,
)
COLUMN_RE = re.compile(r"^\s*(?P<name>\w+)\s+(?P<type>TEXT|INTEGER|REAL|BLOB|BOOLEAN)\b(?P<rest>.*)$")
TABLE_KEY_RE = re.compile(r"^\s*(?:CONSTRAINT\s+\w+\s+)?(?:PRIMARY KEY|UNIQUE)\s*\((?P<cols>[^)]*)\)", re.IGNORECASE)
FOREIGN_KEY_RE = re.compile(
    r"^\s*FOREIGN KEY\s*\((?P<cols>[^)]*)\)\s*REFERENCES\s+(?P<table>\w+)\s*\((?P<parent>[^)]*)\)",
    re.IGNORECASE,
)


def split_columns(text: str) -> list[str]:
    """Bare column names, with any ASC/DESC direction removed. Used for length budgeting."""
    return [c.strip().split()[0] for c in text.split(",") if c.strip()]


def index_columns(text: str) -> list[str]:
    """Column names keeping any ASC/DESC direction, for the emitted CREATE INDEX."""
    parts = []
    for column in text.split(","):
        column = column.strip()
        if not column:
            continue
        bits = column.split()
        direction = f" {bits[1].upper()}" if len(bits) > 1 and bits[1].upper() in ("ASC", "DESC") else ""
        parts.append(f"[{bits[0]}]{direction}")
    return parts


class TablePlan:
    """Works out the NVARCHAR length of every constrained column in one table."""

    def __init__(self, name: str, body: str):
        self.name = name
        self.body = body
        self.indexes: list[list[str]] = []
        self.pk: set[str] = set()
        self.unique: set[str] = set()
        self.integers: set[str] = set()
        self.chars: dict[str, int] = {}

    @property
    def identifiers(self) -> set[str]:
        # Every primary key and every referencing column participates in a foreign key relationship,
        # so they all have to agree on one width.
        return self.pk | self.foreign_keys

    foreign_keys: set[str]

    def resolve(self) -> None:
        for column in self.pk:
            self.chars[column] = IDENTIFIER_CHARS
        for column in self.foreign_keys:
            self.chars[column] = IDENTIFIER_CHARS
        for columns in self.indexes:
            for column in columns:
                self.chars[column] = min(self.chars.get(column, MAX_NVARCHAR_CHARS), self._share(columns, column))
        for column in self.unique:
            self.chars.setdefault(column, MAX_NVARCHAR_CHARS)

    def _share(self, columns: list[str], column: str) -> int:
        if column in self.identifiers:
            return IDENTIFIER_CHARS
        remaining = MAX_INDEX_KEY_BYTES
        flexible: list[str] = []
        for other in columns:
            if other in self.integers:
                remaining -= BIGINT_BYTES
            elif other in self.identifiers:
                remaining -= IDENTIFIER_CHARS * 2
            else:
                flexible.append(other)
        if not flexible:
            # Every column here is a fixed-width identifier, which is sized to fit on its own.
            return IDENTIFIER_CHARS
        return max(min(remaining // 2 // len(flexible), MAX_NVARCHAR_CHARS), 16)


def build_plans(sql: str) -> dict[str, TablePlan]:
    tables = {match.group("name"): TablePlan(match.group("name"), match.group("body"))
              for match in TABLE_RE.finditer(sql)}
    for match in INDEX_RE.finditer(sql):
        tables[match.group("table")].indexes.append(split_columns(match.group("cols")))

    referenced_keys: dict[str, set[str]] = {}
    for plan in tables.values():
        plan.foreign_keys = set()
        for raw in plan.body.split("\n"):
            line = raw.rstrip().rstrip(",")
            column = COLUMN_RE.match(line)
            if column:
                if column.group("type") in ("INTEGER", "BOOLEAN"):
                    plan.integers.add(column.group("name"))
                if re.search(r"\bPRIMARY KEY\b", column.group("rest"), re.IGNORECASE):
                    plan.pk.add(column.group("name"))
            key = TABLE_KEY_RE.match(line)
            if key:
                names = split_columns(key.group("cols"))
                (plan.pk if re.match(r"PRIMARY KEY", line.strip(), re.IGNORECASE) else plan.unique).update(names)
            foreign = FOREIGN_KEY_RE.match(line)
            if foreign:
                plan.foreign_keys.update(split_columns(foreign.group("cols")))
                referenced_keys.setdefault(foreign.group("table"), set()).update(split_columns(foreign.group("parent")))

    # A referenced key may be declared in a table parsed before this one, so fold those in last.
    for table, keys in referenced_keys.items():
        if table in tables:
            tables[table].pk |= keys
    for plan in tables.values():
        plan.resolve()
    return tables


def translate_column(line: str, plan: TablePlan) -> str | None:
    line = line.rstrip().rstrip(",")
    match = COLUMN_RE.match(line)
    if not match:
        return None
    name = match.group("name")
    kind = match.group("type")
    rest = match.group("rest")

    if kind == "TEXT":
        sql_type = f"NVARCHAR({plan.chars.get(name, MAX_NVARCHAR_CHARS)})"
    elif kind in ("INTEGER", "BOOLEAN"):
        sql_type = "BIGINT"
    elif kind == "REAL":
        sql_type = "FLOAT"
    else:
        sql_type = "VARBINARY(MAX)"

    rest = re.sub(r"\bDEFAULT CURRENT_TIMESTAMP\b", "DEFAULT SYSUTCDATETIME()", rest, flags=re.IGNORECASE)
    rest = re.sub(r"\bAUTOINCREMENT\b", "", rest, flags=re.IGNORECASE)
    return f"  [{name}] {sql_type}{rest.rstrip()}"


def translate_body(plan: TablePlan) -> list[str]:
    out: list[str] = []
    for raw in plan.body.split("\n"):
        line = raw.rstrip().rstrip(",")
        if not line.strip():
            continue
        # Foreign keys are emitted separately, after every table exists. SQLite resolves them at DML
        # time, but SQL Server validates the referenced table when the constraint is created, and two
        # tables in this schema reference each other, which no ordering can satisfy.
        if FOREIGN_KEY_RE.match(line):
            continue
        if re.match(r"^(PRIMARY KEY|UNIQUE|CHECK)\b", line.strip(), re.IGNORECASE):
            out.append(f"  {line.strip()}")
            continue
        column = translate_column(line, plan)
        if column is not None:
            out.append(column)
    for index in range(len(out) - 1):
        out[index] += ","
    return out


def foreign_keys(plans: dict[str, TablePlan]) -> list[str]:
    statements: list[str] = []
    for plan in plans.values():
        for raw in plan.body.split("\n"):
            foreign = FOREIGN_KEY_RE.match(raw.rstrip().rstrip(","))
            if not foreign:
                continue
            name = f"FK_{plan.name}_{foreign.group('table')}"
            statements.append(
                f"IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'{name}')\n"
                f"ALTER TABLE [dbo].[{plan.name}] ADD CONSTRAINT [{name}] "
                f"FOREIGN KEY ({foreign.group('cols').strip()}) "
                f"REFERENCES [dbo].[{foreign.group('table')}] ({foreign.group('parent').strip()});\n"
            )
    return statements


def dependency_order(plans: dict[str, TablePlan], sql: str) -> list[TablePlan]:
    """Order tables so a referenced table is created before the table referencing it.

    SQLite resolves foreign keys at DML time and does not care about declaration order. SQL Server
    validates the referenced table when the constraint is created, so emitting tables in schema
    order failed with "references invalid table". Self-references are ignored: a table can carry a
    foreign key to itself.
    """
    depends: dict[str, set[str]] = {}
    for match in TABLE_RE.finditer(sql):
        table = match.group("name")
        references: set[str] = set()
        for raw in match.group("body").split("\n"):
            foreign = FOREIGN_KEY_RE.match(raw.rstrip().rstrip(","))
            if foreign and foreign.group("table") != table:
                references.add(foreign.group("table"))
        depends[table] = references

    ordered: list[TablePlan] = []
    emitted: set[str] = set()
    remaining = list(plans.values())
    while remaining:
        progressed = False
        deferred: list[TablePlan] = []
        for plan in remaining:
            if depends[plan.name] - emitted:
                deferred.append(plan)
                continue
            ordered.append(plan)
            emitted.add(plan.name)
            progressed = True
        if not progressed:
            # A reference cycle between two tables cannot be satisfied by ordering alone; emit the
            # remainder in schema order so the failure is a clear constraint error, not a hang.
            ordered.extend(deferred)
            break
        remaining = deferred
    return ordered


def generate(sql: str) -> str:
    plans = build_plans(sql)
    blocks = [
        "-- GENERATED FILE - do not edit by hand.",
        "-- Source: backend-dotnet/Grievance.Persistence/Database/schema.sql",
        "-- Regenerate: python3 scripts/generate_sqlserver_schema.py",
        "--",
        "-- Needs a case-sensitive database collation to match SQLite's default text comparison:",
        "--   ALTER DATABASE [grievance-v2] COLLATE SQL_Latin1_General_CP1_CS_AS",
        "",
        "-- A filtered index is only permitted while QUOTED_IDENTIFIER is ON. ADO.NET turns this on for the",
        "-- application, but sqlcmd leaves it OFF, so applying this file by hand would otherwise fail",
        "-- with 'CREATE INDEX failed because the following SET options have incorrect settings'.",
        "SET QUOTED_IDENTIFIER ON;",
        "",
    ]
    for plan in dependency_order(plans, sql):
        blocks.append(
            f"IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[{plan.name}]'))\nBEGIN\n"
            f"CREATE TABLE [dbo].[{plan.name}] (\n" + "\n".join(translate_body(plan)) + "\n);\nEND;\n"
        )
    blocks.append("-- Indexes before foreign keys so the key-width budget is fixed by the time constraints are validated.")
    for match in INDEX_RE.finditer(sql):
        unique = "UNIQUE " if match.group("unique") else ""
        name = match.group("name")
        cols = ", ".join(index_columns(match.group("cols")))
        # A SQLite partial index keeps its predicate: dropping it would turn a filtered index into a
        # global one, which on ux_transfer_request_pending_case would refuse a second transfer request
        # for a grievance that already has a resolved one.
        predicate = match.group("predicate")
        filter_clause = f" WHERE {predicate}" if predicate else ""
        blocks.append(
            f"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{name}' AND object_id = OBJECT_ID(N'[dbo].[{match.group('table')}]'))\n"
            f"CREATE {unique}NONCLUSTERED INDEX [{name}] ON [dbo].[{match.group('table')}] ({cols}){filter_clause};\n"
        )
    blocks.append("-- Foreign keys last: every table exists, and mutual references between tables are legal here.")
    blocks.extend(foreign_keys(plans))
    return "\n".join(blocks)


def main() -> int:
    root = Path(__file__).resolve().parent.parent
    source = root / "Grievance.Persistence" / "Database" / "schema.sql"
    target = root / "Grievance.Persistence" / "Database" / "schema.sqlserver.sql"
    generated = generate(source.read_text(encoding="utf-8"))
    target.write_text(generated, encoding="utf-8")
    print(f"wrote {target.name}: {generated.count('CREATE TABLE')} tables, {generated.count('NONCLUSTERED INDEX')} indexes")
    return 0


if __name__ == "__main__":
    sys.exit(main())