namespace Course.Server;

public sealed record FileEntry(string Id, string Path, long Size);

public sealed class FileStore(Database db)
{
    public List<FileEntry> List(long owner)
    {
        using var connection = db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id,name,length(body) FROM files WHERE owner=$owner ORDER BY normalized";
        command.Parameters.AddWithValue("$owner", owner);
        using var rows = command.ExecuteReader();
        List<FileEntry> files = [];
        while (rows.Read()) files.Add(new(rows.GetString(0), "/" + rows.GetString(1), rows.GetInt64(2)));
        return files;
    }

    public FileEntry? Add(long owner, string name, byte[] body)
    {
        var id = Guid.NewGuid().ToString("N");
        using var connection = db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO files VALUES($id,$owner,$name,$normalized,$body)
            ON CONFLICT(owner,normalized) DO NOTHING
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$owner", owner);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$normalized", name.Normalize().ToUpperInvariant());
        command.Parameters.AddWithValue("$body", body);
        return command.ExecuteNonQuery() == 1 ? new(id, "/" + name, body.Length) : null;
    }

    public byte[]? Read(long owner, string id)
    {
        using var connection = db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT body FROM files WHERE owner=$owner AND id=$id";
        command.Parameters.AddWithValue("$owner", owner);
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteScalar() as byte[];
    }

    public bool Delete(long owner, string id)
    {
        using var connection = db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM files WHERE owner=$owner AND id=$id";
        command.Parameters.AddWithValue("$owner", owner);
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }
}
