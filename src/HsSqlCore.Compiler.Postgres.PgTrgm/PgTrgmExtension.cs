using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.PgTrgm;

/// <summary>Registers functions from a pg_trgm installation.</summary>
public sealed class PgTrgmExtension : ISqlExtension
{
    private readonly string? schema;

    /// <summary>Creates bindings for pg_trgm 1.6 or newer. Omit the schema to use the PostgreSQL search path.</summary>
    public PgTrgmExtension(string? schema = null, string? version = null)
    {
        if (schema is not null) ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        if (version is not null && (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 6)))
            throw new ArgumentException("pg_trgm version 1.6 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version ?? ISqlExtension.UnknownVersion;
    }

    /// <inheritdoc />
    public string Name => "pg_trgm";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_similarity", schema, "similarity", 2));
        builder.AddFunction(new SqlScalarFunction("ext_word_similarity", schema, "word_similarity", 2));
        builder.AddFunction(new SqlScalarFunction("ext_strict_word_similarity", schema, "strict_word_similarity", 2));
        builder.AddFunction(new SqlScalarFunction("ext_show_trgm", schema, "show_trgm", 1));
    }
}

/// <summary>Extensions for registering pg_trgm bindings.</summary>
public static class PgTrgmHostExtensions
{
    /// <summary>Registers pg_trgm with optional schema and version. Only supplied versions are checked.</summary>
    public static T UsePgTrgm<T>(this ISqlExtensionHost<T> host, string? schema = null, string? version = null)
        => host.WithExtension(new PgTrgmExtension(schema, version));
}
