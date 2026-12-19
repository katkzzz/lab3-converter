using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Lab2.Domain;
using Lab2.Infrastructure;

namespace Lab2.Conversion;

internal static class FormatFiles
{
    public static string Find(IProblemPackage package, string name) => package.FindFile(path => Path.GetFileName(path).Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidDataException($"Не найден {name}.");
    public static string Resolve(IProblemPackage package, string descriptor, string relative)
    {
        var path = ((Path.GetDirectoryName(descriptor)?.Replace('\\', '/') ?? "") + "/" + relative).TrimStart('/');
        return package.Files.FirstOrDefault(file => file.Equals(path, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException($"Не найден файл {path}.");
    }
    public static string Text(IProblemPackage package, string path)
    {
        using var reader = new StreamReader(package.OpenRead(path));
        return reader.ReadToEnd();
    }
    public static XElement Xml(IProblemPackage package, string path)
    {
        using var stream = package.OpenRead(path);
        return XDocument.Load(stream).Root ?? throw new InvalidDataException("Пустой XML.");
    }
    public static string Pattern(string pattern, int number) => Regex.Replace(pattern, @"%0?(\d*)d|%0n|%n", match =>
    {
        var width = match.Value == "%0n" ? 2 : int.TryParse(match.Groups[1].Value, out var parsed) ? parsed : 0;
        return number.ToString(width > 0 ? new string('0', width) : "0", CultureInfo.InvariantCulture);
    });
    public static double Number(string? text, double fallback = 0) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    public static long Memory(string text)
    {
        var match = Regex.Match(text, @"^(\d+)\s*([KMG]?)$", RegexOptions.IgnoreCase);
        if (!match.Success)
            throw new InvalidDataException("Некорректный лимит памяти.");
        return checked(long.Parse(match.Groups[1].Value) * (match.Groups[2].Value.ToUpperInvariant() switch
        {
            "K" => 1024L,
            "M" => 1048576L,
            "G" => 1073741824L,
            _ => 1L
        }));
    }
    public static void Copy(IProblemPackage package, string source, string directory, string target)
    {
        var path = Path.Combine(directory, target);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var input = package.OpenRead(source);
        using var output = File.Create(path);
        input.CopyTo(output);
    }
}


