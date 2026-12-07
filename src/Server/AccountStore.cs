using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;

namespace Course.Server;

public sealed record Credentials(string? Login, string? Password);

public sealed class AccountStore(Database db)
{
    private readonly PasswordHasher<string> hasher = new();
    private const int SessionHours = 1;

    public bool Register(string login, string password)
    {
        using var connection = db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO accounts(login, hash) VALUES($login, $hash) ON CONFLICT(login) DO NOTHING";
        command.Parameters.AddWithValue("$login", login);
        command.Parameters.AddWithValue("$hash", hasher.HashPassword(login, password));
        return command.ExecuteNonQuery() == 1;
    }

    public object? SignIn(string login, string password)
    {
        using var connection = db.Open();
        using var query = connection.CreateCommand();
        query.CommandText = "SELECT id, hash FROM accounts WHERE login=$login";
        query.Parameters.AddWithValue("$login", login);
        using var reader = query.ExecuteReader();
        if (!reader.Read() || hasher.VerifyHashedPassword(login, reader.GetString(1), password)
            == PasswordVerificationResult.Failed) return null;
        long owner = reader.GetInt64(0);
        reader.Close();
        var token = RandomNumberGenerator.GetBytes(32);
        var expires = DateTimeOffset.UtcNow.AddHours(SessionHours);
        using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO sessions VALUES($digest,$owner,$expires)";
        insert.Parameters.AddWithValue("$digest", SHA256.HashData(token));
        insert.Parameters.AddWithValue("$owner", owner);
        insert.Parameters.AddWithValue("$expires", expires.ToUnixTimeSeconds());
        insert.ExecuteNonQuery();
        return new { token = Convert.ToHexString(token), expires };
    }

    public long? Owner(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) || header.Length != 71)
            return null;
        Span<byte> token = stackalloc byte[32];
        if (Convert.FromHexString(header.AsSpan(7), token, out _, out _) != System.Buffers.OperationStatus.Done)
            return null;
        using var connection = db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT owner FROM sessions WHERE digest=$digest AND expires>$now";
        command.Parameters.AddWithValue("$digest", SHA256.HashData(token));
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        return command.ExecuteScalar() as long?;
    }
}
