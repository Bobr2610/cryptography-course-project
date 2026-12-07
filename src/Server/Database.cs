using Microsoft.Data.Sqlite;

namespace Course.Server;

public sealed class Database
{
    private readonly string connectionString;

    public Database(IConfiguration config, IWebHostEnvironment host)
    {
        string directory = config["DataDirectory"] ?? Path.Combine(host.ContentRootPath, "data");
        Directory.CreateDirectory(directory);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory, "files.sqlite"), ForeignKeys = true
        }.ToString();
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS accounts(
                id INTEGER PRIMARY KEY, login TEXT UNIQUE NOT NULL, hash TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS sessions(
                digest BLOB PRIMARY KEY, owner INTEGER NOT NULL REFERENCES accounts, expires INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS files(
                id TEXT PRIMARY KEY, owner INTEGER NOT NULL REFERENCES accounts,
                name TEXT NOT NULL, normalized TEXT NOT NULL, body BLOB NOT NULL, UNIQUE(owner, normalized));
            """;
        command.ExecuteNonQuery();
    }
}
