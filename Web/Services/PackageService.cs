using System.Text.Json;
using System.IO.Compression;
using Lab2.Infrastructure;

sealed class PackageService(IUserService users, IPluginCatalog plugins, AppPaths paths, IPackageValidator validator) : IPackageService
{
    private string DataDirectory => paths.DataDirectory;

    private bool Allowed(HttpContext context, string moduleId) =>
        context.User.IsInRole("Admin") || users.Allowed(context.User.Identity!.Name!, moduleId);

    public async Task<IResult> Upload(HttpContext context)
    {
        var form = await context.Request.ReadFormAsync();
        var file = form.Files.GetFile("file") ?? throw new ArgumentException("Выберите ZIP-файл");
        var moduleId = form["module"].ToString();
        if (!Allowed(context, moduleId))
            return Results.Forbid();
        var module = plugins.Find(moduleId);
        var token = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(DataDirectory, token);
        Directory.CreateDirectory(directory);
        try
        {
            var sourcePath = Path.Combine(directory, "source.zip");
            await using (var stream = File.Create(sourcePath))
                await file.CopyToAsync(stream);
            validator.Validate(sourcePath);
            using var package = ProblemPackage.Open(sourcePath);
            var output = Path.Combine(directory, "result");
            Directory.CreateDirectory(output);
            module.Convert(package, output);
            ZipFile.CreateFromDirectory(output, Path.Combine(directory, "result.zip"));
            var resultFiles = ResultArchive.GetFiles(Path.Combine(directory, "result.zip"));
            File.WriteAllText(Path.Combine(directory, "meta.json"), JsonSerializer.Serialize(new Ticket(context.User.Identity!.Name!, moduleId)));
            return Results.Ok(new
            {
                token,
                name = Path.GetFileName(file.FileName),
                files = resultFiles.Length,
                entries = resultFiles,
                format = module.SourceFormat,
                target = module.TargetFormat,
                status = "Проверен и преобразован"
            });
        }
        catch { Directory.Delete(directory, true); throw; }
    }
    public IResult Download(HttpContext context, string token)
    {
        if (!Guid.TryParseExact(token, "N", out _))
            return Results.NotFound();
        var directory = Path.Combine(DataDirectory, token);
        if (!File.Exists(Path.Combine(directory, "meta.json")))
            return Results.NotFound();
        var ticket = JsonSerializer.Deserialize<Ticket>(File.ReadAllText(Path.Combine(directory, "meta.json")))!;
        if (ticket.Owner != context.User.Identity!.Name || !Allowed(context, ticket.Module))
            return Results.Forbid();
        return Results.File(Path.Combine(directory, "result.zip"), "application/zip", "converted.zip");
    }
}



