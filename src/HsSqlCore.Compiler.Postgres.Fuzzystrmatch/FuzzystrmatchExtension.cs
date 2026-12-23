using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Fuzzystrmatch;

/// <summary>Registers functions from an observed fuzzystrmatch installation.</summary>
public sealed class FuzzystrmatchExtension : ISqlExtension
{
    private readonly string schema;

    /// <summary>Creates bindings for fuzzystrmatch 1.2 or newer in the observed schema.</summary>
    public FuzzystrmatchExtension(string schema, string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        if (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 2))
            throw new ArgumentException("fuzzystrmatch version 1.2 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version;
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
    /// <summary>Registers fuzzystrmatch using its observed schema and version.</summary>
    public static T UseFuzzystrmatch<T>(this ISqlExtensionHost<T> host, string schema, string version)
        => host.WithExtension(new FuzzystrmatchExtension(schema, version));
}
