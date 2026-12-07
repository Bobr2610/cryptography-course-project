namespace Course.Server;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this WebApplication app)
    {
        app.MapPost("/api/accounts", (Credentials credentials, AccountStore accounts) =>
        {
            string login = Normalize(credentials.Login);
            if (login.Length is < 1 or > 64 || credentials.Password?.Length is null or < 8 or > 256)
                return Results.BadRequest();
            return accounts.Register(login, credentials.Password) ? Results.StatusCode(201) : Results.Conflict();
        });
        app.MapPost("/api/sessions", (Credentials credentials, AccountStore accounts) =>
        {
            if (credentials.Password?.Length is null or > 256 || credentials.Login?.Length is null or > 64)
                return Results.Unauthorized();
            var session = accounts.SignIn(Normalize(credentials.Login), credentials.Password);
            return session is null ? Results.Unauthorized() : Results.Ok(session);
        });
    }

    private static string Normalize(string? login) => (login ?? "").Trim().Normalize().ToUpperInvariant();
}
