using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Unaccent;

/// <summary>Registers functions from an observed unaccent installation.</summary>
public sealed class UnaccentExtension : ISqlExtension
{
    private readonly string schema;

    /// <summary>Creates bindings for unaccent 1.1 or newer in the observed schema.</summary>
    public UnaccentExtension(string schema, string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        if (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 1))
            throw new ArgumentException("unaccent version 1.1 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version;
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
    /// <summary>Registers unaccent using its observed schema and version.</summary>
    public static T UseUnaccent<T>(this ISqlExtensionHost<T> host, string schema, string version)
        => host.WithExtension(new UnaccentExtension(schema, version));
}
