using Microsoft.Data.Sqlite;

public sealed class LocalDatabaseCorruptException(string path, string? detail)
    : Exception($"The local database {path} failed its integrity check: {detail}");

public static class LocalDatabase
{
    public static SqliteConnection Open(string path)
    {
        SqliteConnection connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
        }.ToString());
        connection.Open();

        using (SqliteCommand pragmas = connection.CreateCommand())
        {
            pragmas.CommandText = """
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = FULL;
                PRAGMA foreign_keys = ON;
                PRAGMA trusted_schema = OFF;
                PRAGMA cell_size_check = ON;
                PRAGMA secure_delete = ON;
                """;
            pragmas.ExecuteNonQuery();
        }

        using (SqliteCommand check = connection.CreateCommand())
        {
            check.CommandText = "PRAGMA quick_check;";
            string? result = check.ExecuteScalar() as string;
            if (result != "ok")
                throw new LocalDatabaseCorruptException(path, result);
        }
        return connection;
    }
}
