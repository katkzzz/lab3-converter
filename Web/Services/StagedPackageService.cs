using System.IO.Compression;
using System.Text.Json;
using Lab2.Conversion;
using Lab2.Infrastructure;

record CheckedPackage(string Owner, string Format, string Name);
record ConvertPackageRequest(string Token, string Module);

sealed class StagedPackageService(AppPaths paths, IPackageValidator validator, IPluginCatalog plugins, IUserService users)
{
    private bool Allowed(HttpContext context, string module) =>
        context.User.IsInRole("Admin") || users.Allowed(context.User.Identity!.Name!, module);

    public async Task<IResult> Inspect(HttpContext context)
    {
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var file = form.Files.GetFile("file") ?? throw new ArgumentException("Выберите ZIP-файл.");
        if (file.Length is 0 or > 30 * 1024 * 1024) throw new ArgumentException("ZIP должен быть непустым и не больше 30 МБ.");
        var format = form["format"].ToString();
        var modules = plugins.List().Where(module => module.SourceFormat == format && Allowed(context, PluginCatalog.Id(module))).ToArray();
        if (modules.Length == 0) return Results.Forbid();
        var token = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(paths.DataDirectory, token);
        Directory.CreateDirectory(directory);
        try
        {
            var sourcePath = Path.Combine(directory, "source.zip");
            await using (var output = File.Create(sourcePath)) await file.CopyToAsync(output, context.RequestAborted);
            validator.Validate(sourcePath);
            using var package = ProblemPackage.Open(sourcePath);
            var problem = PackageInspector.Inspect(package, format);
            File.WriteAllText(Path.Combine(directory, "checked.json"), JsonSerializer.Serialize(new CheckedPackage(context.User.Identity!.Name!, format, Path.GetFileName(file.FileName))));
            return Results.Ok(new
            {
                token, name = Path.GetFileName(file.FileName), format, tests = problem.Tests.Count,
                groups = problem.Groups.Count, timeLimitSeconds = problem.TimeLimitSeconds,
                memoryLimitBytes = problem.MemoryLimitBytes, files = package.Files.Count,
                modules = modules.Select(module => new { id = PluginCatalog.Id(module), from = module.SourceFormat, to = module.TargetFormat })
            });
        }
        catch { Directory.Delete(directory, true); throw; }
    }

    public IResult Convert(HttpContext context, ConvertPackageRequest request)
    {
        if (!Guid.TryParseExact(request.Token, "N", out _)) return Results.NotFound();
        var sourceDirectory = Path.Combine(paths.DataDirectory, request.Token);
        var metadataPath = Path.Combine(sourceDirectory, "checked.json");
        if (!File.Exists(metadataPath)) return Results.NotFound();
        var metadata = JsonSerializer.Deserialize<CheckedPackage>(File.ReadAllText(metadataPath))!;
        if (metadata.Owner != context.User.Identity!.Name || !Allowed(context, request.Module)) return Results.Forbid();
        var module = plugins.Find(request.Module);
        if (module.SourceFormat != metadata.Format) throw new ArgumentException("Исходный формат не совпадает с выбранным модулем.");
        var token = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(paths.DataDirectory, token);
        Directory.CreateDirectory(directory);
        try
        {
            using var package = ProblemPackage.Open(Path.Combine(sourceDirectory, "source.zip"));
            var output = Path.Combine(directory, "result");
            Directory.CreateDirectory(output);
            module.Convert(package, output);
            ZipFile.CreateFromDirectory(output, Path.Combine(directory, "result.zip"));
            var resultFiles = ResultArchive.GetFiles(Path.Combine(directory, "result.zip"));
            File.WriteAllText(Path.Combine(directory, "meta.json"), JsonSerializer.Serialize(new Ticket(metadata.Owner, request.Module)));
            return Results.Ok(new { token, name = metadata.Name, files = resultFiles.Length, entries = resultFiles, format = metadata.Format, target = module.TargetFormat, status = "Преобразование завершено" });
        }
        catch { Directory.Delete(directory, true); throw; }
    }
}
