using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Ltree;

/// <summary>Registers functions from an observed ltree installation.</summary>
public sealed class LtreeExtension : ISqlExtension
{
    private readonly string schema;

    /// <summary>Creates bindings for ltree 1.3 or newer in the observed schema.</summary>
    public LtreeExtension(string schema, string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        if (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 3))
            throw new ArgumentException("ltree version 1.3 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version;
    }

    /// <inheritdoc />
    public string Name => "ltree";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_nlevel", schema, "nlevel", 1));
        builder.AddFunction(new SqlScalarFunction("ext_subpath", schema, "subpath", 3));
        builder.AddFunction(new SqlScalarFunction("ext_ltree2text", schema, "ltree2text", 1));
        builder.AddFunction(new SqlScalarFunction("ext_text2ltree", schema, "text2ltree", 1));
    }
}

/// <summary>Extensions for registering ltree bindings.</summary>
public static class LtreeHostExtensions
{
    /// <summary>Registers ltree using its observed schema and version.</summary>
    public static T UseLtree<T>(this ISqlExtensionHost<T> host, string schema, string version)
        => host.WithExtension(new LtreeExtension(schema, version));
}
