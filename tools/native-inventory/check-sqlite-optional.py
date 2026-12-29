"""Run the compiler projections only on the separately built SQLite test shell."""
import json
import re
import subprocess
import sys
from pathlib import Path

directory = Path("artifacts/native-live")
cases = json.loads(Path(__file__).with_name("sqlite-optional.json").read_text())
commands = json.loads((directory / "Sqlite.optional-sql.json").read_text())
cases = {"sqlite_offset": cases["sqlite_offset"]}
if set(cases) != set(commands):
    raise ValueError("Optional SQLite command set changed")

# Fix page geometry and record layout so sqlite_offset has an exact oracle.
setup = """
.bail on
.mode json
PRAGMA page_size=4096;
CREATE TABLE samples(v INTEGER,other INTEGER,r REAL,d TEXT,j TEXT,payload TEXT,emptyval BLOB);
INSERT INTO samples VALUES(7,1,1.25,'2024-01-01','{}','fixture',NULL);
SELECT sqlite_source_id();
"""
source = "2024-05-23 13:25:27 96c92aba00c8375bc32fafcdf12429c58bd8aabfcadab6683e35bbb9cdebf19e"
observations = {}
for name, (original, expected) in cases.items():
    sql = commands[name]
    if not re.fullmatch(r'[A-Za-z_(), "]+', sql) or (
        sql.replace('"', '').replace(', ', ',').upper() != original.upper()
    ):
        raise ValueError(f"{name}: unexpected command {sql!r}")
    result = subprocess.run([sys.argv[1], ":memory:"], input=setup + sql + ";\n",
                            text=True, capture_output=True, check=True)
    version, rows = map(json.loads, result.stdout.splitlines())
    if version != [{"sqlite_source_id()": source}] or len(rows) != 1:
        raise ValueError(f"{name}: wrong version or row count")
    actual, = rows[0].values()
    if actual != expected:
        raise ValueError(f"{sql} yielded {actual!r}, expected {expected!r}")
    observations[name] = {"sql": sql, "actual": actual, "rows": len(rows)}
    print(f"SQLite 3.46.0 test build: {name} verified")

(directory / "Sqlite.optional.json").write_text(
    json.dumps({"source": source, "observations": observations}) + "\n")
