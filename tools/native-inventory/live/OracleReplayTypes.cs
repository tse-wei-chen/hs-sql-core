using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

// The isolated inventory owns these two SQL types. Map their contents so the
// driver cannot silently replace a returned object or a collection by its name.
[OracleCustomTypeMapping("SYSTEM.REPLAY_ITEM")]
public sealed class ReplayItemFactory : IOracleCustomTypeFactory
{
    public IOracleCustomType CreateObject() => new ReplayItem();
}

public sealed class ReplayItem : IOracleCustomType, INullable
{
    [OracleObjectMapping("ITEM_ID")]
    public decimal? Id { get; set; }
    public bool IsNull => !Id.HasValue;
    public static ReplayItem Null => new();

    public void ToCustomObject(OracleConnection connection, object value)
    {
        if (!OracleUdt.IsDBNull(connection,value,0))
            Id = Convert.ToDecimal(OracleUdt.GetValue(connection,value,0));
    }

    public void FromCustomObject(OracleConnection connection, object value)
    {
        if (Id.HasValue) OracleUdt.SetValue(connection,value,0,Id.Value);
    }
}

[OracleCustomTypeMapping("SYSTEM.REPLAY_NUMBERS")]
public sealed class ReplayNumbersFactory : IOracleArrayTypeFactory
{
    public Array CreateArray(int length) => new decimal[length];
    public Array CreateStatusArray(int length) => new OracleUdtStatus[length];
}
