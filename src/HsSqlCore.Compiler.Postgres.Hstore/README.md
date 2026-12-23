# HsSqlCore.Compiler.Postgres.Hstore

Register PostgreSQL hstore 1.8 or newer after verifying the installed schema, version and function signatures. Call `policy.UseHstore(schema, version)` and use the returned policy. The package references only HsSqlCore.Compiler.Abstractions. It does not install the extension.

| Query alias | Arguments |
|---|---:|
| `ext_akeys` | 1 |
| `ext_avals` | 1 |
| `ext_exist` | 2 |
| `ext_defined` | 2 |
| `ext_hstore_to_jsonb` | 1 |
