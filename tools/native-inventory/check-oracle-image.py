"""Execute the one SYS-only projection inside the disposable Oracle container."""
import json
import subprocess
from pathlib import Path

# Fixed SQL only. Never forward inventory input or a connection string to SYS.
sql = "SELECT DBMS_LOB.GETLENGTH(SYS_ET_IMAGE_TO_BLOB(SYS.ANYDATA.ConvertNumber(7))) FROM dual"
script = f"""whenever oserror exit failure
whenever sqlerror exit failure
set pagesize 0 heading off feedback off verify off linesize 200 trimout on
alter session set container=FREEPDB1;
SELECT USER || '|' || VERSION_FULL FROM V$INSTANCE;
{sql};
exit success
"""
run = subprocess.run(
    ["docker", "exec", "-i", "inventory", "bash", "-c",
     'exec "$ORACLE_HOME/bin/sqlplus" -s / as sysdba'],
    input=script, text=True, stdout=subprocess.PIPE, timeout=45,
)
lines = [line.strip() for line in run.stdout.splitlines() if line.strip()]
if run.returncode or len(lines) != 2 or not lines[0].startswith("SYS|"):
    raise SystemExit(f"Unexpected SYS projection output {lines!r}")
user, version = lines[0].split("|")
result = dict(name="sys_et_image_to_blob", version=version, user=user, sql=sql,
              count=len(lines[1:]), value=lines[1], error=None)
with Path("artifacts/native-live/Oracle.execution.jsonl").open("a") as out:
    out.write(json.dumps(result) + "\n")
print(f"NATIVE {result['name']} {result['count']} {result['value']} as {user}")
