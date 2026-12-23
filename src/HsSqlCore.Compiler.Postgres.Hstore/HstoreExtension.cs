using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Hstore;

/// <summary>Registers functions from an observed hstore installation.</summary>
public sealed class HstoreExtension : ISqlExtension
{
    private readonly string schema;

    /// <summary>Creates bindings for hstore 1.8 or newer in the observed schema.</summary>
    public HstoreExtension(string schema, string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        if (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 8))
            throw new ArgumentException("hstore version 1.8 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version;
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
    /// <summary>Registers hstore using its observed schema and version.</summary>
    public static T UseHstore<T>(this ISqlExtensionHost<T> host, string schema, string version)
        => host.WithExtension(new HstoreExtension(schema, version));
}
