using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

public enum CachedVerdict { Allow = 1, Block = 2 }

public sealed class VerdictCache(SqliteConnection db, byte[] integrityKey, int policyVersion, TimeProvider time)
{
    public event Action<string>? TamperDetected;

    public void Put(string fileHash, CachedVerdict verdict, TimeSpan lifetime)
    {
        long expires = time.GetUtcNow().Add(lifetime).ToUnixTimeSeconds();
        using SqliteCommand command = db.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO verdicts (file_hash, policy_version, verdict, expires, mac)
            VALUES ($hash, $policy, $verdict, $expires, $mac)
            """;
        command.Parameters.AddWithValue("$hash", fileHash);
        command.Parameters.AddWithValue("$policy", policyVersion);
        command.Parameters.AddWithValue("$verdict", (int)verdict);
        command.Parameters.AddWithValue("$expires", expires);
        command.Parameters.AddWithValue("$mac", Mac(fileHash, verdict, expires));
        command.ExecuteNonQuery();
    }

    public CachedVerdict? Get(string fileHash)
    {
        using SqliteCommand command = db.CreateCommand();
        command.CommandText = "SELECT verdict, expires, mac FROM verdicts WHERE file_hash = $hash AND policy_version = $policy";
        command.Parameters.AddWithValue("$hash", fileHash);
        command.Parameters.AddWithValue("$policy", policyVersion);

        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        CachedVerdict verdict = (CachedVerdict)reader.GetInt32(0);
        long expires = reader.GetInt64(1);
        byte[] mac = (byte[])reader[2];

        // A row that fails the check was not written by this agent: ignore it and report it.
        if (!CryptographicOperations.FixedTimeEquals(mac, Mac(fileHash, verdict, expires)))
        {
            TamperDetected?.Invoke(fileHash);
            return null;
        }
        return expires > time.GetUtcNow().ToUnixTimeSeconds() ? verdict : null;
    }

    private byte[] Mac(string fileHash, CachedVerdict verdict, long expires) =>
        HMACSHA256.HashData(integrityKey, Encoding.UTF8.GetBytes($"{fileHash}|{policyVersion}|{(int)verdict}|{expires}"));
}
