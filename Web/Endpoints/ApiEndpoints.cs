using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

public static class ApiEndpoints
{
    public static void MapApplicationApi(this WebApplication app)
    {
        app.MapPost("/api/login", LoginAsync);
        app.MapPost("/api/logout", (Delegate)LogoutAsync);

        var authenticated = app.MapGroup("/api").RequireAuthorization();
        authenticated.MapPost("/packages/inspect", (HttpContext context, StagedPackageService packages) => packages.Inspect(context));
        authenticated.MapPost("/packages/convert", (HttpContext context, ConvertPackageRequest request, StagedPackageService packages) => packages.Convert(context, request));
        authenticated.MapGet("/me", (HttpContext context) => new
        {
            name = context.User.Identity!.Name,
            admin = context.User.IsInRole("Admin")
        });
        authenticated.MapGet("/modules", (IPluginCatalog plugins) =>
            plugins.List().Select(converter => new
            {
                id = PluginCatalog.Id(converter),
                from = converter.SourceFormat,
                to = converter.TargetFormat
            }));
        authenticated.MapPost("/upload", (HttpContext context, IPackageService packages) =>
            packages.Upload(context));
        authenticated.MapGet("/download/{token}", (HttpContext context, string token, IPackageService packages) =>
            packages.Download(context, token));

        var administration = app.MapGroup("/api").RequireAuthorization(policy => policy.RequireRole("Admin"));
        administration.MapGet("/users", (IUserService users) => users.List());
        administration.MapPost("/users", (NewUser request, IUserService users) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Name))
                errors["name"] = ["Введите логин."];
            else if (request.Name.Length > 100)
                errors["name"] = ["Логин должен быть не длиннее 100 символов."];
            if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 8)
                errors["password"] = ["Пароль минимум 8 символов."];
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            try
            {
            users.Add(request);
            }
            catch (ArgumentException)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["Логин занят."] });
            }
            return Results.Ok();
        });
        administration.MapPost("/rights", (Rights request, IUserService users, IPluginCatalog plugins) =>
        {
            ArgumentNullException.ThrowIfNull(request.Modules);
            foreach (var moduleId in request.Modules)
                plugins.Find(moduleId);
            users.Set(request);
            return Results.Ok();
        });
        administration.MapPost("/plugins", InstallPluginAsync);
    }

    private static async Task<IResult> LoginAsync(HttpContext context, Login request, IUserService users)
    {
        var user = users.Check(request.Name, request.Password);
        if (user is null)
            return Results.Unauthorized();

        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role)
        ], "Cookies");
        await context.SignInAsync("Cookies", new ClaimsPrincipal(identity));
        return Results.Ok();
    }

    private static async Task<IResult> LogoutAsync(HttpContext context)
    {
        await context.SignOutAsync();
        return Results.Ok();
    }

    private static async Task<IResult> InstallPluginAsync(HttpContext context, IPluginCatalog plugins)
    {
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var file = form.Files.GetFile("file") ?? throw new ArgumentException("Выберите DLL");
        if (!file.FileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Нужна DLL");

        var path = Path.Combine(plugins.Folder, Guid.NewGuid() + ".dll");
        try
        {
            await using (var stream = File.Create(path))
                await file.CopyToAsync(stream, context.RequestAborted);
            plugins.Load(path);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
        return Results.Ok();
    }
}

