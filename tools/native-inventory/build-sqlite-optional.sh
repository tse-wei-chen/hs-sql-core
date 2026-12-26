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
  cat sqlite3.c ext/userauth/userauth.c > replay.c
  cc -DSQLITE_DEBUG -DSQLITE_ENABLE_OFFSET_SQL_FUNC -DSQLITE_ENABLE_UNKNOWN_SQL_FUNCTION \
    -DSQLITE_USER_AUTHENTICATION -Iext/userauth -o replay shell.c replay.c -lm -ldl -lpthread
)
python3 tools/native-inventory/check-sqlite-optional.py "$work/replay"
