using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Fuzzystrmatch;

/// <summary>Registers functions from a fuzzystrmatch installation.</summary>
public sealed class FuzzystrmatchExtension : ISqlExtension
{
    private readonly string? schema;

    /// <summary>Creates bindings for fuzzystrmatch 1.2 or newer. Omit the schema to use the PostgreSQL search path.</summary>
    public FuzzystrmatchExtension(string? schema = null, string? version = null)
    {
        if (schema is not null) ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        if (version is not null && (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 2)))
            throw new ArgumentException("fuzzystrmatch version 1.2 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version ?? ISqlExtension.UnknownVersion;
    }

    /// <inheritdoc />
    public string Name => "fuzzystrmatch";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_levenshtein", schema, "levenshtein", 2));
        builder.AddFunction(new SqlScalarFunction("ext_levenshtein_less_equal", schema, "levenshtein_less_equal", 3));
        builder.AddFunction(new SqlScalarFunction("ext_soundex", schema, "soundex", 1));
        builder.AddFunction(new SqlScalarFunction("ext_difference", schema, "difference", 2));
        builder.AddFunction(new SqlScalarFunction("ext_metaphone", schema, "metaphone", 2));
        builder.AddFunction(new SqlScalarFunction("ext_dmetaphone", schema, "dmetaphone", 1));
        builder.AddFunction(new SqlScalarFunction("ext_dmetaphone_alt", schema, "dmetaphone_alt", 1));
    }
}

/// <summary>Extensions for registering fuzzystrmatch bindings.</summary>
public static class FuzzystrmatchHostExtensions
{
    /// <summary>Registers fuzzystrmatch with optional schema and version. Only supplied versions are checked.</summary>
    public static T UseFuzzystrmatch<T>(this ISqlExtensionHost<T> host, string? schema = null, string? version = null)
        => host.WithExtension(new FuzzystrmatchExtension(schema, version));
}
