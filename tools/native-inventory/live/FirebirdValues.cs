using System.Data;
using System.Data.Common;
using System.Text;

// Keep all key material inside the disposable session and process. The artifact
// contains the recovered message (or the verification result), never a key.
internal static class FirebirdValues
{
    internal static async Task<List<string?>> Verify(DbConnection db, DbCommand compiled, string name)
    {
        if (name=="encrypt")
        {
            // Keep binary data in the engine. Execute the entire compiled
            // INSERT verbatim and decrypt only the block it just produced.
            if (await compiled.ExecuteNonQueryAsync()!=1)
                throw new InvalidDataException("Expected one encrypted block");
            await using var control=db.CreateCommand();
            control.CommandText="""
                SELECT DECRYPT(e.blockval USING AES MODE CBC KEY r.k IV r.nonce)
                FROM replay_encrypted e CROSS JOIN replay_keys r
                """;
            await using var row=await control.ExecuteReaderAsync();
            if (!await row.ReadAsync() || row.GetValue(0) is not byte[] message || await row.ReadAsync())
                throw new InvalidDataException("Missing recovered message");
            return [Encoding.ASCII.GetString(message)];
        }
        byte[] value;
        await using (var reader=await compiled.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync() || reader.GetValue(0) is not byte[] bytes || bytes.Length==0 ||
                await reader.ReadAsync()) throw new InvalidDataException(name);
            value=bytes;
        }
        try
        {
            // Use an explicitly typed column so the engine can consume generated
            // keys and signatures even when the SQL parameter type is unknown.
            await using var store=db.CreateCommand();
            store.CommandText="UPDATE replay_keys SET sample=@sample";
            var p=store.CreateParameter();
            p.ParameterName="sample";
            p.DbType=DbType.Binary;
            p.Size=2048;
            p.Value=value;
            store.Parameters.Add(p);
            if (await store.ExecuteNonQueryAsync()!=1) throw new InvalidDataException(name);
            await using var verify=db.CreateCommand();
            verify.CommandText="SELECT "+(name switch
            {
                "rsa_encrypt"=>"RSA_DECRYPT(sample KEY priv)",
                "rsa_public"=>"RSA_DECRYPT(RSA_ENCRYPT(msg KEY sample) KEY priv)",
                "rsa_private"=>"RSA_DECRYPT(RSA_ENCRYPT(msg KEY RSA_PUBLIC(sample)) KEY sample)",
                "rsa_sign_hash"=>"RSA_VERIFY_HASH(digest SIGNATURE sample KEY pub)",
                _=>throw new InvalidDataException(name)
            })+" FROM replay_keys";
            var result=await verify.ExecuteScalarAsync();
            return result switch
            {
                byte[] message => [Encoding.ASCII.GetString(message)],
                bool valid when name=="rsa_sign_hash" => [valid.ToString()],
                _ => throw new InvalidDataException(name)
            };
        }
        finally { Array.Clear(value); }
    }
}
