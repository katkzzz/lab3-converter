using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Configuration.AddEnvironmentVariables();
var connectionString = builder.Configuration.GetConnectionString("Lab3")
    ?? throw new InvalidOperationException("Задайте ConnectionStrings:Lab3 через dotnet user-secrets. См. DATABASE.md.");
builder.Services.AddDbContext<AccountDatabase>(options => options.UseNpgsql(connectionString));
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5083");
builder.Services.AddSingleton(new AppPaths(builder.Environment.ContentRootPath));
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddSingleton<IPluginCatalog, PluginCatalog>();
builder.Services.AddScoped<IPackageService, PackageService>();
builder.Services.AddScoped<StagedPackageService>();
builder.Services.AddSingleton<IPackageValidator, ZipPackageValidator>();
builder.Services.AddAuthentication("Cookies").AddCookie(options =>
{
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 32 * 1024 * 1024);
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    DatabaseInitializer.Initialize(scope.ServiceProvider.GetRequiredService<AccountDatabase>(),
        scope.ServiceProvider.GetRequiredService<AppPaths>(), app.Configuration);
}
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapApplicationApi();
app.Run();

