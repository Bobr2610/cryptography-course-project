using Course.Server;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<AccountStore>();
builder.Services.AddSingleton<FileStore>();
builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = FilePolicy.MaxEnvelope);
var app = builder.Build();
app.Services.GetRequiredService<Database>().Initialize();
app.UseDefaultFiles();
var contentTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
contentTypes.Mappings[".pdb"] = "application/octet-stream";
contentTypes.Mappings[".dat"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = contentTypes });
app.MapGet("/api/settings", () => new { maxBytes = FilePolicy.MaxPlaintext });
app.MapAccountEndpoints();
app.MapFileEndpoints();
app.Run();

