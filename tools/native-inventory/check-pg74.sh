#!/usr/bin/env bash
# Run the original SQL-callable ACL functions on an isolated backend with
# no listener. The ACL arrays are local expressions, never grants.
set -euo pipefail
out="$PWD/artifacts/native-live/Postgres.acl.json"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cd "$work"
curl --retry 3 -fsSL https://ftp.postgresql.org/pub/source/v7.4.30/postgresql-7.4.30.tar.bz2 -o pg.tar.bz2
echo '3ddc8cb87d4ae1d508a834493fe0d8aba361a2f0489ee72e1ac7d0c188bfa744  pg.tar.bz2' | sha256sum -c -
tar xjf pg.tar.bz2
cd postgresql-7.4.30
# Old bootstrap code miscompiles with modern GCC optimizations.
export CFLAGS='-O0 -fcommon -std=gnu89 -fno-strict-aliasing -fwrapv -Wno-error=implicit-function-declaration -Wno-error=incompatible-pointer-types'
{
  ./configure --prefix="$work/pg" --without-readline --without-zlib &&
  make -j4 &&
  make install
} >build.log 2>&1 || { tail -80 build.log; exit 1; }
export LD_LIBRARY_PATH="$work/pg/lib" PGDATA="$work/data" LC_ALL=C
"$work/pg/bin/initdb" --no-locale -D "$PGDATA"
python3 - "$work/pg/bin/postgres" "$out" <<'PY'
import json, re, subprocess, sys
owner = "makeaclitem(1,0,1,'SELECT',false)"
item = "makeaclitem(0,0,1,'SELECT',false)"
results = []
for name, entries, expected in [('aclinsert',owner,'t'), ('aclremove',owner+','+item,'f')]:
    sql = f"SELECT version(), ACLCONTAINS({name.upper()}(ARRAY[{entries}],{item}),{item}) AS present"
    output = subprocess.run([sys.argv[1],'template1'], input=sql+'\n', text=True,
                            capture_output=True, check=True)
    if 'ERROR:' in output.stderr or 'PostgreSQL 7.4.30 ' not in output.stdout or re.findall(r'present = "([tf])"',output.stdout) != [expected]:
        raise SystemExit(output.stdout + output.stderr)
    results.append(dict(name=name,version='7.4.30',sql=sql,present=expected=='t'))
with open(sys.argv[2],'w') as stream:
    json.dump(results,stream,indent=2)
PY
