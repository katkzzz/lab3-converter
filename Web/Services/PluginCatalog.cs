using Lab2.Conversion;

sealed class PluginCatalog : IPluginCatalog
{
    public string Folder
    {
        get;
    }
    readonly List<IPackageConverter> _converters = BuiltInConverters.Create().ToList();
    private readonly HashSet<string> _loadedPaths = [];
    private readonly object _sync = new();
    public PluginCatalog(AppPaths paths)
    {
        Folder = paths.PluginsDirectory;
        Directory.CreateDirectory(Folder);
    }
    public static string Id(IPackageConverter converter) => converter.SourceFormat + "->" + converter.TargetFormat;
    public IPackageConverter[] List()
    {
        lock (_sync)
        {
            foreach (var assemblyPath in Directory.GetFiles(Folder, "*.dll"))
                if (!_loadedPaths.Contains(assemblyPath))
                    try
                    {
                        Load(assemblyPath);
                    }
                    catch (Exception exception) { Console.Error.WriteLine(exception.Message); }
            return _converters.ToArray();
        }
    }
    public IPackageConverter Find(string id) => List().FirstOrDefault(converter => Id(converter) == id) ?? throw new ArgumentException("Модуль не найден");
    public void Load(string assemblyPath)
    {
        lock (_sync)
        {
            var assembly = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(assemblyPath));
            var found = assembly.GetTypes().Where(type => !type.IsAbstract && typeof(IPackageConverter).IsAssignableFrom(type)).Select(type => (IPackageConverter)Activator.CreateInstance(type)!).ToArray();
            if (found.Length == 0)
                throw new ArgumentException("DLL не содержит IPackageConverter");
            foreach (var converter in found)
                if (!_converters.Any(existing => Id(existing) == Id(converter)))
                    _converters.Add(converter);
            _loadedPaths.Add(assemblyPath);
        }
    }
}




