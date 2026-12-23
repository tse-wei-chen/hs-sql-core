# HsSqlCore.Compiler.Postgres.Ltree

Register PostgreSQL ltree 1.3 or newer after verifying the installed schema, version and function signatures. Call `policy.UseLtree(schema, version)` and use the returned policy. The package references only HsSqlCore.Compiler.Abstractions. It does not install the extension.

| Query alias | Arguments |
|---|---:|
| `ext_nlevel` | 1 |
| `ext_subpath` | 3 |
| `ext_ltree2text` | 1 |
| `ext_text2ltree` | 1 |
