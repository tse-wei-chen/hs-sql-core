using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Earthdistance;

/// <summary>Registers functions from an observed earthdistance installation.</summary>
public sealed class EarthdistanceExtension : ISqlExtension
{
    private readonly string schema;

    /// <summary>Creates bindings for earthdistance 1.1 or newer in the observed schema.</summary>
    public EarthdistanceExtension(string schema, string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        if (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 1))
            throw new ArgumentException("earthdistance version 1.1 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version;
    }

    /// <inheritdoc />
    public string Name => "earthdistance";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_earth", schema, "earth", 0));
        builder.AddFunction(new SqlScalarFunction("ext_ll_to_earth", schema, "ll_to_earth", 2));
        builder.AddFunction(new SqlScalarFunction("ext_earth_distance", schema, "earth_distance", 2));
        builder.AddFunction(new SqlScalarFunction("ext_latitude", schema, "latitude", 1));
        builder.AddFunction(new SqlScalarFunction("ext_longitude", schema, "longitude", 1));
        builder.AddFunction(new SqlScalarFunction("ext_sec_to_gc", schema, "sec_to_gc", 1));
        builder.AddFunction(new SqlScalarFunction("ext_gc_to_sec", schema, "gc_to_sec", 1));
    }
}

/// <summary>Extensions for registering earthdistance bindings.</summary>
public static class EarthdistanceHostExtensions
{
    /// <summary>Registers earthdistance using its observed schema and version.</summary>
    public static T UseEarthdistance<T>(this ISqlExtensionHost<T> host, string schema, string version)
        => host.WithExtension(new EarthdistanceExtension(schema, version));
}
