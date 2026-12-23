using HsSqlCore.Compiler.Abstractions;

namespace HsSqlCore.Compiler.Postgres.Cube;

/// <summary>Registers functions from a cube installation.</summary>
public sealed class CubeExtension : ISqlExtension
{
    private readonly string? schema;

    /// <summary>Creates bindings for cube 1.5 or newer. Omit the schema to use the PostgreSQL search path.</summary>
    public CubeExtension(string? schema = null, string? version = null)
    {
        if (schema is not null) ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        if (version is not null && (!System.Version.TryParse(version, out var parsed) || parsed < new System.Version(1, 5)))
            throw new ArgumentException("cube version 1.5 or newer is required.", nameof(version));
        this.schema = schema;
        Version = version ?? ISqlExtension.UnknownVersion;
    }

    /// <inheritdoc />
    public string Name => "cube";
    /// <inheritdoc />
    public string Version { get; }
    /// <inheritdoc />
    public string Provider => "Postgres";

    /// <inheritdoc />
    public void Register(ISqlExtensionBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddFunction(new SqlScalarFunction("ext_cube_dim", schema, "cube_dim", 1));
        builder.AddFunction(new SqlScalarFunction("ext_cube_distance", schema, "cube_distance", 2));
        builder.AddFunction(new SqlScalarFunction("ext_cube_ll_coord", schema, "cube_ll_coord", 2));
        builder.AddFunction(new SqlScalarFunction("ext_cube_ur_coord", schema, "cube_ur_coord", 2));
        builder.AddFunction(new SqlScalarFunction("ext_cube_is_point", schema, "cube_is_point", 1));
        builder.AddFunction(new SqlScalarFunction("ext_cube_union", schema, "cube_union", 2));
        builder.AddFunction(new SqlScalarFunction("ext_cube_inter", schema, "cube_inter", 2));
    }
}

/// <summary>Extensions for registering cube bindings.</summary>
public static class CubeHostExtensions
{
    /// <summary>Registers cube with optional schema and version. Only supplied versions are checked.</summary>
    public static T UseCube<T>(this ISqlExtensionHost<T> host, string? schema = null, string? version = null)
        => host.WithExtension(new CubeExtension(schema, version));
}
