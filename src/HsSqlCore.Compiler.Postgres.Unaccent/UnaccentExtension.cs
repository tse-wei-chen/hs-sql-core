using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Unaccent;

/// <summary>Registers functions from a unaccent installation.</summary>
public sealed class UnaccentExtension : ISqlExtension
{
    private readonly string? schema;

    /// <summary>Creates bindings for unaccent 1.1 or newer. Omit the schema to use the PostgreSQL search path.</summary>
    public UnaccentExtension(string? schema = null, string? version = null)
    {
        if (schema is not null) ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        if (version is not null && (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 1)))
            throw new ArgumentException("unaccent version 1.1 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version ?? ISqlExtension.UnknownVersion;
    }

    /// <inheritdoc />
    public string Name => "unaccent";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_unaccent", schema, "unaccent", 1));
    }
}

/// <summary>Extensions for registering unaccent bindings.</summary>
public static class UnaccentHostExtensions
{
    /// <summary>Registers unaccent with optional schema and version. Only supplied versions are checked.</summary>
    public static T UseUnaccent<T>(this ISqlExtensionHost<T> host, string? schema = null, string? version = null)
        => host.WithExtension(new UnaccentExtension(schema, version));
}
