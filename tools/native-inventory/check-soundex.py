"""Exercise the compiler's actual SOUNDEX command on Ubuntu's SQLite build."""
import json
import sqlite3
from pathlib import Path

directory = Path("artifacts/native-live")
rows = map(json.loads, (directory / "Sqlite.replay.jsonl").read_text(encoding="utf-8").splitlines())
probe, = (row for row in rows if row["name"] == "soundex")
sql = probe["sql"]
if sql != "SELECT SOUNDEX(@p0)":
    raise ValueError(f"Unexpected compiled SOUNDEX command: {sql!r}")

db = sqlite3.connect(":memory:")
results = []
for value, expected in [("Robert", "R163"), ("Rupert", "R163"), ("Ashcraft", "A226"), ("", "?000")]:
    actual = db.execute(sql, {"p0": value}).fetchall()
    if actual != [(expected,)]:
        raise ValueError(f"SOUNDEX({value!r}) yielded {actual!r}, expected {expected!r}")
    results.append({"input": value, "value": expected})
db.close()
evidence = {"version": sqlite3.sqlite_version, "sql": sql, "results": results}
(directory / "Sqlite.soundex.json").write_text(json.dumps(evidence) + "\n", encoding="utf-8")
print(evidence)
