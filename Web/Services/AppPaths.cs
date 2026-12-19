sealed class AppPaths
{
    public string DataDirectory
    {
        get;
    }
    public string PluginsDirectory
    {
        get;
    }
    public string UsersFile => Path.Combine(DataDirectory, "users.json");

    public AppPaths(string contentRoot)
    {
        DataDirectory = Path.Combine(contentRoot, "data");
        PluginsDirectory = Path.Combine(contentRoot, "plugins");
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(PluginsDirectory);
    }
}

