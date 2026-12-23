# HsSqlCore.Compiler.Postgres.Earthdistance

Register PostgreSQL earthdistance 1.1 or newer after verifying the installed schema, version and function signatures. Call `policy.UseEarthdistance(schema, version)` and use the returned policy. The package references only HsSqlCore.Compiler.Abstractions. It does not install the extension.

Install cube and earthdistance together in a trusted schema and ensure the database can resolve cube dependencies. Register the Cube package separately to expose its aliases.

| Query alias | Arguments |
|---|---:|
| `ext_earth` | 0 |
| `ext_ll_to_earth` | 2 |
| `ext_earth_distance` | 2 |
| `ext_latitude` | 1 |
| `ext_longitude` | 1 |
| `ext_sec_to_gc` | 1 |
| `ext_gc_to_sec` | 1 |
