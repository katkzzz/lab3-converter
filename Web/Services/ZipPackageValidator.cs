using System.IO.Compression;

interface IPackageValidator
{
    void Validate(string path);
}

sealed class ZipPackageValidator : IPackageValidator
{
    private const int MaxEntries = 10_000;
    private const long MaxExpandedBytes = 128 * 1024 * 1024;

    public void Validate(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        if (archive.Entries.Count > MaxEntries || archive.Entries.Sum(entry => entry.Length) > MaxExpandedBytes)
            throw new InvalidDataException("Пакет слишком большой");

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            var entryPath = entry.FullName.Replace('\\', '/');
            if (entryPath.StartsWith('/') || entryPath.Contains(':') || entryPath.Split('/').Contains(".."))
                throw new InvalidDataException("Недопустимый путь в ZIP");
            if (!names.Add(entryPath))
                throw new InvalidDataException("Повторяющиеся имена файлов в ZIP");
        }
    }
}

