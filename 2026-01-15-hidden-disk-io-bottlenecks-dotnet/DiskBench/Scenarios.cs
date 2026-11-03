using System.Text;
using Microsoft.Data.Sqlite;

// Each scenario does the same logical work in a different way. Prepare() runs before the measurement,
// Operation(i) is timed individually, and Complete() is included in the total but not in per-operation latency.
public abstract class Scenario : IDisposable
{
    public abstract string Name { get; }
    public abstract int Operations { get; }
    public long LogicalBytes { get; protected set; }
    public virtual void Prepare(string folder) { }
    public abstract void Operation(int i);
    public virtual void Complete() { }
    public virtual void Dispose() { }

    protected static string Line(int i) =>
        $"{DateTime.UtcNow:O} INF scan completed file=C:\\Data\\Inbox\\document-{i:D6}.pdf verdict=clean ms=3\n";
}

// Durable logging, the expensive way: every line is forced to the physical disk.
public sealed class LogFlushToDiskPerLine : Scenario
{
    private FileStream? _file;
    public override string Name => "Log: flush to disk after every line";
    public override int Operations => 2_000;
    public override void Prepare(string folder) => _file = new FileStream(Path.Combine(folder, "a.log"), FileMode.Create, FileAccess.Write, FileShare.Read);
    public override void Operation(int i)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(Line(i));
        _file!.Write(bytes);
        _file.Flush(flushToDisk: true);     // FlushFileBuffers: wait until the device reports the data is stored
        LogicalBytes += bytes.Length;
    }
    public override void Dispose() => _file?.Dispose();
}

// AutoFlush hands each line to the OS immediately. Cheap for the caller, but the lazy writer
// and the file system metadata still turn many small writes into many physical writes.
public sealed class LogAutoFlushPerLine : Scenario
{
    private StreamWriter? _writer;
    public override string Name => "Log: AutoFlush after every line";
    public override int Operations => 2_000;
    public override void Prepare(string folder) => _writer = new StreamWriter(Path.Combine(folder, "b.log")) { AutoFlush = true };
    public override void Operation(int i)
    {
        string line = Line(i);
        _writer!.Write(line);
        LogicalBytes += Encoding.UTF8.GetByteCount(line);
    }
    public override void Dispose() => _writer?.Dispose();
}

// Group commit: lines are buffered and forced to disk in groups. A crash loses at most one group.
public sealed class LogGroupCommit : Scenario
{
    private const int GroupSize = 100;
    private FileStream? _file;
    private StreamWriter? _writer;
    public override string Name => $"Log: flush to disk every {GroupSize} lines";
    public override int Operations => 2_000;
    public override void Prepare(string folder)
    {
        _file = new FileStream(Path.Combine(folder, "c.log"), FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 64 * 1024);
        _writer = new StreamWriter(_file, new UTF8Encoding(false), bufferSize: 64 * 1024);
    }
    public override void Operation(int i)
    {
        string line = Line(i);
        _writer!.Write(line);
        LogicalBytes += Encoding.UTF8.GetByteCount(line);
        if ((i + 1) % GroupSize == 0)
        {
            _writer.Flush();
            _file!.Flush(flushToDisk: true);
        }
    }
    public override void Complete()
    {
        _writer!.Flush();
        _file!.Flush(flushToDisk: true);
    }
    public override void Dispose() => _writer?.Dispose();
}

public sealed class SqliteInserts(string journalMode, string synchronous, int batchSize) : Scenario
{
    private SqliteConnection? _connection;
    private SqliteCommand? _insert;
    private SqliteTransaction? _transaction;

    public override string Name => $"SQLite: {journalMode}, synchronous={synchronous}, " +
        (batchSize == 1 ? "one transaction per row" : $"{batchSize} rows per transaction");
    public override int Operations => 1_000;

    public override void Prepare(string folder)
    {
        string path = Path.Combine(folder, $"events-{journalMode}-{synchronous}-{batchSize}.db");
        _connection = new SqliteConnection($"Data Source={path};Pooling=False");
        _connection.Open();
        Execute($"PRAGMA journal_mode={journalMode}; PRAGMA synchronous={synchronous};");
        Execute("CREATE TABLE events (id INTEGER PRIMARY KEY, at TEXT NOT NULL, message TEXT NOT NULL)");
        _insert = _connection.CreateCommand();
        _insert.CommandText = "INSERT INTO events (at, message) VALUES ($at, $message)";
        _insert.Parameters.Add("$at", SqliteType.Text);
        _insert.Parameters.Add("$message", SqliteType.Text);
    }

    public override void Operation(int i)
    {
        if (batchSize > 1 && i % batchSize == 0)
            _transaction = _connection!.BeginTransaction();

        string message = Line(i);
        _insert!.Transaction = _transaction;
        _insert.Parameters["$at"].Value = DateTime.UtcNow.ToString("O");
        _insert.Parameters["$message"].Value = message;
        _insert.ExecuteNonQuery();
        LogicalBytes += Encoding.UTF8.GetByteCount(message);

        if (batchSize > 1 && (i + 1) % batchSize == 0)
        {
            _transaction!.Commit();
            _transaction.Dispose();
            _transaction = null;
        }
    }

    public override void Dispose()
    {
        _insert?.Dispose();
        _connection?.Dispose();
    }

    private void Execute(string sql)
    {
        using SqliteCommand command = _connection!.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
