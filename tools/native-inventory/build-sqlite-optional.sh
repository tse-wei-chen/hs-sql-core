#!/usr/bin/env bash
# Build a test-only shell from the same 3.46.0 source tag as the inventory.
set -euo pipefail
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
git clone -q --depth=1 --branch version-3.46.0 https://github.com/sqlite/sqlite.git "$work"
test "$(git -C "$work" rev-parse HEAD)" = bebe2d8be8acfd02592c4972f4ba32c3b4e4a33f
(
  cd "$work"
  ./configure --disable-shared
  make -j2 sqlite3.c shell.c
  cc -DSQLITE_ENABLE_OFFSET_SQL_FUNC -o replay shell.c sqlite3.c -lm -ldl -lpthread
)
python3 tools/native-inventory/check-sqlite-optional.py "$work/replay"

# Also run the real .NET client against the same source ID as the bundled
# library. Only the copy under the temporary directory uses this build.
git clone -q --depth=1 --branch version-3.50.3 https://github.com/sqlite/sqlite.git "$work/profile"
test "$(git -C "$work/profile" rev-parse HEAD)" = a4643b451a2941f5e6965ab095d3057bc7cb2222
cp -a tools/native-inventory/live/bin/Debug/net10.0 "$work/client"
(
  cd "$work/profile"
  ./configure --disable-shared
  make -j2 sqlite3.c
  cc -shared -fPIC -DSQLITE_SOUNDEX -DSQLITE_ENABLE_OFFSET_SQL_FUNC \
    -o "$work/client/runtimes/linux-x64/native/libe_sqlite3.so" sqlite3.c -lm -ldl -lpthread
)
dotnet "$work/client/Live.dll" --sqlite-build-values
