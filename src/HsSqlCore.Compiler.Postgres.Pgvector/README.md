# HsSqlCore.Compiler.Postgres.Pgvector

Registers PostgreSQL pgvector scalar function bindings with an SQL extension host. Supply the observed installation schema and version (0.8.0 or newer):

```csharp
host.UsePgvector(schema, version);
```

The package references only the compiler abstractions and does not connect to PostgreSQL or inspect the installation.
