# HsSqlCore.Compiler.Postgres.Cube

Register PostgreSQL cube 1.5 or newer after verifying the installed schema, version and function signatures. Call `policy.UseCube(schema, version)` and use the returned policy. The package references only HsSqlCore.Compiler.Abstractions. It does not install the extension.

| Query alias | Arguments |
|---|---:|
| `ext_cube_dim` | 1 |
| `ext_cube_distance` | 2 |
| `ext_cube_ll_coord` | 2 |
| `ext_cube_ur_coord` | 2 |
| `ext_cube_is_point` | 1 |
| `ext_cube_union` | 2 |
| `ext_cube_inter` | 2 |
