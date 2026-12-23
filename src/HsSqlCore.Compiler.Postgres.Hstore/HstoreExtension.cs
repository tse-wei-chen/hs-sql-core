using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Hstore;

/// <summary>Registers functions from a hstore installation.</summary>
public sealed class HstoreExtension : ISqlExtension
{
    private readonly string? schema;

    /// <summary>Creates bindings for hstore 1.8 or newer. Omit the schema to use the PostgreSQL search path.</summary>
    public HstoreExtension(string? schema = null, string? version = null)
    {
        if (schema is not null) ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        if (version is not null && (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 8)))
            throw new ArgumentException("hstore version 1.8 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version ?? ISqlExtension.UnknownVersion;
    }

    /// <inheritdoc />
    public string Name => "hstore";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_akeys", schema, "akeys", 1));
        builder.AddFunction(new SqlScalarFunction("ext_avals", schema, "avals", 1));
        builder.AddFunction(new SqlScalarFunction("ext_exist", schema, "exist", 2));
        builder.AddFunction(new SqlScalarFunction("ext_defined", schema, "defined", 2));
        builder.AddFunction(new SqlScalarFunction("ext_hstore_to_jsonb", schema, "hstore_to_jsonb", 1));
    }
}

/// <summary>Extensions for registering hstore bindings.</summary>
public static class HstoreHostExtensions
{
    /// <summary>Registers hstore with optional schema and version. Only supplied versions are checked.</summary>
    public static T UseHstore<T>(this ISqlExtensionHost<T> host, string? schema = null, string? version = null)
        => host.WithExtension(new HstoreExtension(schema, version));
}
