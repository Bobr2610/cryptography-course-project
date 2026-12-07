namespace Course.Server;

public static class FileEndpoints
{
    public static void MapFileEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/files");
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            long? owner = http.RequestServices.GetRequiredService<AccountStore>().Owner(http.Request);
            if (owner is null) return Results.Unauthorized();
            http.Items["owner"] = owner.Value;
            return await next(context);
        });
        group.MapGet("", (HttpContext http, FileStore files) => files.List(Owner(http)));
        group.MapPost("", Upload);
        group.MapGet("/{id}", (HttpContext http, string id, FileStore files) =>
            files.Read(Owner(http), id) is byte[] body ? Results.Bytes(body) : Results.NotFound());
        group.MapDelete("/{id}", (HttpContext http, string id, FileStore files) =>
            files.Delete(Owner(http), id) ? Results.NoContent() : Results.NotFound());
    }

    private static long Owner(HttpContext http) => (long)http.Items["owner"]!;

    private static async Task<IResult> Upload(HttpContext http, string name, FileStore files)
    {
        if (!FilePolicy.ValidName(name)) return Results.BadRequest();
        using var buffer = new MemoryStream();
        var chunk = new byte[65536];
        int count;
        while ((count = await http.Request.Body.ReadAsync(chunk, http.RequestAborted)) > 0)
        {
            if (buffer.Length + count > FilePolicy.MaxEnvelope) return Results.StatusCode(413);
            buffer.Write(chunk, 0, count);
        }
        http.RequestAborted.ThrowIfCancellationRequested();
        var entry = files.Add(Owner(http), name, buffer.ToArray());
        return entry is null ? Results.Conflict() : Results.Created("/api/files/" + entry.Id, entry);
    }
}
