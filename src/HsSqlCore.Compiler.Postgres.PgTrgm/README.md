# HsSqlCore.Compiler.Postgres.PgTrgm

Register PostgreSQL pg_trgm 1.6 or newer after verifying the installed schema, version and function signatures. Call `policy.UsePgTrgm(schema, version)` and use the returned policy. The package references only HsSqlCore.Compiler.Abstractions. It does not install the extension.

| Query alias | Arguments |
|---|---:|
| `ext_similarity` | 2 |
| `ext_word_similarity` | 2 |
| `ext_strict_word_similarity` | 2 |
| `ext_show_trgm` | 1 |
