namespace HsSqlCore.Compiler.Abstractions;

/// <summary>A set of scalar function bindings for one host-verified installation.</summary>
public interface ISqlExtension
{
    /// <summary>No installation version was supplied. This value is part of the policy fingerprint.</summary>
    public const string UnknownVersion = "unknown";

    /// <summary>Extension name as recorded in the installation inventory.</summary>
    string Name { get; }
    /// <summary>Observed extension version or UnknownVersion. Changes affect plan fingerprints.</summary>
    string Version { get; }
    /// <summary>Canonical provider key, such as Postgres, MySQL or MsSqlServer.</summary>
    string Provider { get; }
    /// <summary>Synchronously describe the functions to install in this policy.</summary>
    void Register(ISqlExtensionBuilder builder);
}

/// <summary>Receives declarations during an extension's registration.</summary>
public interface ISqlExtensionBuilder
{
    /// <summary>Add one alias. Duplicate aliases within a policy are invalid.</summary>
    void AddFunction(SqlScalarFunction function);
}

/// <summary>Lets extension packages add fluent methods without referencing a concrete policy.</summary>
public interface ISqlExtensionHost<out T>
{
    /// <summary>Return a new host with the extension added to the current bindings.</summary>
    T WithExtension(ISqlExtension extension);
}

/// <summary>A fixed-arity function mapped to one SQL function.</summary>
public sealed class SqlScalarFunction
{
    /// <summary>Resolve a PostgreSQL function through the database search path.</summary>
    public SqlScalarFunction(string alias, string functionName, int arity)
        : this(alias, null, functionName, arity) { }

    /// <summary>Construct a binding from identifiers. A null schema selects the PostgreSQL search path.</summary>
    public SqlScalarFunction(string alias, string? schema, string functionName, int arity)
    {
        ValidateIdentifier(alias, nameof(alias));
        if (schema is not null) ValidateIdentifier(schema, nameof(schema));
        ValidateIdentifier(functionName, nameof(functionName));
        if (!alias.StartsWith("ext_", StringComparison.OrdinalIgnoreCase) || alias.Length == 4)
            throw new ArgumentException("Extension aliases must start with ext_ and include a name.", nameof(alias));
        ArgumentOutOfRangeException.ThrowIfNegative(arity);
        Alias = alias.ToUpperInvariant();
        Schema = schema;
        FunctionName = functionName;
        Arity = arity;
    }

    private static void ValidateIdentifier(string value, string parameter)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 63 ||
            !(char.IsAsciiLetter(value[0]) || value[0] == '_') ||
            value.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '_')))
            throw new ArgumentException("Expected a single ASCII SQL identifier of up to 63 characters.", parameter);
    }

    /// <summary>Uppercase query alias starting with EXT_.</summary>
    public string Alias { get; }
    /// <summary>Schema containing the function, or null for the PostgreSQL search path.</summary>
    public string? Schema { get; }
    /// <summary>Unqualified name of the installed function.</summary>
    public string FunctionName { get; }
    /// <summary>Required number of arguments.</summary>
    public int Arity { get; }
}
