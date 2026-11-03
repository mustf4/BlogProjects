using Microsoft.Data.Sqlite;

ImageLoadPolicy.Apply();
Console.WriteLine($"image load policy: 0x{ImageLoadPolicy.Current():X}");

// Touch SQLite so that its native library is loaded.
using (SqliteConnection connection = new SqliteConnection("Data Source=:memory:"))
{
    connection.Open();
    using SqliteCommand command = connection.CreateCommand();
    command.CommandText = "select sqlite_version()";
    Console.WriteLine($"sqlite {command.ExecuteScalar()}");
}

IReadOnlyList<(string Path, string Reason)> unexpected = ModuleInventory.Unexpected();
Console.WriteLine($"modules outside the trusted folders: {unexpected.Count}");
foreach ((string path, string _) in unexpected)
    Console.WriteLine($"  {path}");
