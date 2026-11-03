using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

public sealed class PolicyStore(SqliteConnection db, ECDsa policyKey)
{
    // Returns the policy only if it is exactly what the server signed.
    public byte[]? LoadVerified()
    {
        using SqliteCommand command = db.CreateCommand();
        command.CommandText = "SELECT body, signature FROM policy WHERE id = 1";
        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        byte[] body = (byte[])reader["body"];
        byte[] signature = (byte[])reader["signature"];
        return policyKey.VerifyData(body, signature, HashAlgorithmName.SHA256) ? body : null;
    }
}
