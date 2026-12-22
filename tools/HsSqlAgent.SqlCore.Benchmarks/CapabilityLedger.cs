using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.Core.Compilation;
using System.Text.Json;

internal static class CapabilityLedger
{
    private const string Setup = "CREATE TABLE items(id INTEGER, site INTEGER, qty INTEGER);";
    private const string View = "CREATE TABLE app.items(id INTEGER);CREATE VIEW app.item_ids AS SELECT id FROM app.items;";
    private static readonly (string Id, string Sql)[] Scenarios =
    [
        ("dql.window", Setup + "SELECT ROW_NUMBER() OVER (ORDER BY id) FROM items;"),
        ("dql.join", Setup + "SELECT a.id FROM items a JOIN items b ON a.site = b.site;"),
        ("dml.composite", Setup + "UPDATE items SET qty = 1 WHERE id = 7 AND site = 2;"),
        ("dml.merge", Setup + "MERGE INTO items AS t USING (VALUES (7,2)) AS s (id,site) ON t.id = s.id AND t.site = s.site WHEN MATCHED THEN DELETE;"),
        ("ddl.view", View),
        ("ddl.index", Setup + "CREATE INDEX ix_items ON items(site,id);"),
        ("ddl.constraint", "CREATE TABLE pairs(id INTEGER NOT NULL, site INTEGER NOT NULL, CONSTRAINT pk_pairs PRIMARY KEY(id,site));"),
        ("ddl.dependency", View + "DROP TABLE app.items;"),
        ("script.transaction", "BEGIN;ROLLBACK;"),
        ("script.unknown", "SET TRANSACTION UNKNOWN_MODE;")
    ];

    public static void Write(string path)
    {
        var versions = new Dictionary<SqlAgentToolType, Version>
        {
            [SqlAgentToolType.Firebird] = new(5, 0),
            [SqlAgentToolType.MsSqlServer] = new(16, 0),
            [SqlAgentToolType.MySQL] = new(8, 4),
            [SqlAgentToolType.Oracle] = new(26, 0),
            [SqlAgentToolType.Postgres] = new(17, 0),
            [SqlAgentToolType.Sqlite] = new(3, 50, 3)
        };
        if (!versions.Keys.ToHashSet().SetEquals(Enum.GetValues<SqlAgentToolType>()))
            throw new InvalidOperationException("Each provider needs a version probe.");

        var rows = new List<string>();
        foreach (var (provider, version) in versions)
        {
            var baseline = SqlCapabilityMatrix.ForProvider(provider).Capabilities
                .ToDictionary(c => c.Id, StringComparer.Ordinal);
            var profiled = SqlCapabilityMatrix.ForProvider(provider,
                new SqlProviderCapabilityProfile(provider, version)).Capabilities
                .ToDictionary(c => c.Id, StringComparer.Ordinal);
            if (baseline.Count == 0 || !baseline.Keys.ToHashSet().SetEquals(profiled.Keys))
                throw new InvalidOperationException($"Incomplete profile for {provider}");
            foreach (var (id, item) in baseline.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                var probe = profiled[id];
                rows.Add(JsonSerializer.Serialize(new {
                    matrix = SqlCapabilityMatrix.Version, provider = provider.ToString(),
                    id, category = item.Category, status = item.Status.ToString(), detail = item.Detail,
                    serverVersion = version.ToString(), profiledStatus = probe.Status.ToString(),
                    profiledDetail = probe.Detail == item.Detail ? null : probe.Detail
                }));
            }
            foreach (var (id, sql) in Scenarios)
            {
                var result = SqlCoreFacade.AnalyzeScript(sql, provider, SqlCatalogState.KnownEmpty());
                rows.Add(JsonSerializer.Serialize(new {
                    matrix = SqlCapabilityMatrix.Version, provider = provider.ToString(),
                    id = "analysis." + id, sql,
                    statements = result.Statements.Select(s => new {
                        status = s.Status.ToString(), effects = s.Effects.ToString(),
                        names = s.NameBinding.ToString(), types = s.TypeBinding.ToString(),
                        match = s.SourceMatchCardinality.ToString(),
                        diagnostics = s.Diagnostics.Select(d => d.Code)
                    }),
                    closed = result.FinalCatalog.IsClosedWorld,
                    transaction = result.FinalTransaction.ToString()
                }));
            }
        }
        File.WriteAllText(path, string.Join("\n", rows) + "\n");
    }
}
