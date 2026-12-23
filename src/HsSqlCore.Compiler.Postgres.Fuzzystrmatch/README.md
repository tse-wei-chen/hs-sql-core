# HsSqlCore.Compiler.Postgres.Fuzzystrmatch

Register PostgreSQL fuzzystrmatch 1.2 or newer after verifying the installed schema, version and function signatures. Call `policy.UseFuzzystrmatch(schema, version)` and use the returned policy. The package references only HsSqlCore.Compiler.Abstractions. It does not install the extension.

| Query alias | Arguments |
|---|---:|
| `ext_levenshtein` | 2 |
| `ext_levenshtein_less_equal` | 3 |
| `ext_soundex` | 1 |
| `ext_difference` | 2 |
| `ext_metaphone` | 2 |
| `ext_dmetaphone` | 1 |
| `ext_dmetaphone_alt` | 1 |
