using System.IO.Compression;

namespace Lab2.Infrastructure;

public static class ProblemPackage
{
    public static IProblemPackage Open(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Путь к исходному пакету не задан.", nameof(path));
        if (Directory.Exists(path)) return new DirectoryProblemPackage(path);
        if (!File.Exists(path)) throw new FileNotFoundException("Исходный пакет не найден.", path);
        if (!Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Исходный пакет должен быть ZIP-файлом или каталогом.");
        return new ZipProblemPackage(path);
    }
}

internal sealed class DirectoryProblemPackage : IProblemPackage
{
    private readonly string _root;

    public DirectoryProblemPackage(string root)
    {
        _root = Path.GetFullPath(root);
        Files = Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)
            .Select(file => Normalize(Path.GetRelativePath(_root, file))).ToArray();
    }

    public IReadOnlyCollection<string> Files { get; }
    public Stream OpenRead(string relativePath) => File.OpenRead(Resolve(relativePath));
    public string? FindFile(Func<string, bool> predicate) => Files.FirstOrDefault(predicate);
    public void Dispose() { }

    private string Resolve(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(_root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        var prefix = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Путь выходит за пределы пакета.");
        return full;
    }

    private static string Normalize(string path) => path.Replace('\\', '/');
}

internal sealed class ZipProblemPackage : IProblemPackage
{
    private readonly ZipArchive _archive;
    private readonly Dictionary<string, ZipArchiveEntry> _entries;

    public ZipProblemPackage(string path)
    {
        _archive = ZipFile.OpenRead(path);
        _entries = _archive.Entries.Where(entry => !string.IsNullOrEmpty(entry.Name))
            .GroupBy(entry => Normalize(entry.FullName), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        Files = _entries.Keys.ToArray();
    }

    public IReadOnlyCollection<string> Files { get; }

    public Stream OpenRead(string relativePath)
    {
        if (!_entries.TryGetValue(Normalize(relativePath), out var entry))
            throw new FileNotFoundException("Файл не найден внутри пакета.", relativePath);
        return entry.Open();
    }

    public string? FindFile(Func<string, bool> predicate) => Files.FirstOrDefault(predicate);
    public void Dispose() => _archive.Dispose();
    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');
}
