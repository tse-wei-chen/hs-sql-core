using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Pgvector;

/// <summary>Registers functions from a pgvector installation.</summary>
public sealed class PgvectorExtension : ISqlExtension
{
    private readonly string? schema;

    /// <summary>Creates bindings for pgvector 0.8.0 or newer. Omit the schema to use the PostgreSQL search path.</summary>
    public PgvectorExtension(string? schema = null, string? version = null)
    {
        if (schema is not null) ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        if (version is not null && (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(0, 8, 0)))
            throw new ArgumentException("pgvector version 0.8.0 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version ?? ISqlExtension.UnknownVersion;
    }

    /// <inheritdoc />
    public string Name => "vector";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_l2_distance", schema, "l2_distance", 2));
        builder.AddFunction(new SqlScalarFunction("ext_cosine_distance", schema, "cosine_distance", 2));
        builder.AddFunction(new SqlScalarFunction("ext_inner_product", schema, "inner_product", 2));
        builder.AddFunction(new SqlScalarFunction("ext_vector_dims", schema, "vector_dims", 1));
        builder.AddFunction(new SqlScalarFunction("ext_vector_norm", schema, "vector_norm", 1));
    }
}

/// <summary>Extensions for registering pgvector bindings.</summary>
public static class PgvectorHostExtensions
{
    /// <summary>Registers pgvector with optional schema and version. Only supplied versions are checked.</summary>
    public static T UsePgvector<T>(this ISqlExtensionHost<T> host, string? schema = null, string? version = null)
        => host.WithExtension(new PgvectorExtension(schema, version));
}
