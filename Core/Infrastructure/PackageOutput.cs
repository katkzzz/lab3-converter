using System.IO.Compression;

namespace Lab2.Infrastructure;

public static class PackageOutput
{
    public static void Create(string outputPath, Action<string> writeContent)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("Путь к результирующему пакету не задан.", nameof(outputPath));

        var fullOutput = Path.GetFullPath(outputPath);
        if (File.Exists(fullOutput) || Directory.Exists(fullOutput))
            throw new IOException($"Результат уже существует: {fullOutput}");

        var parent = Path.GetDirectoryName(fullOutput) ?? Directory.GetCurrentDirectory();
        Directory.CreateDirectory(parent);

        var temporary = Path.Combine(parent, $".lab2-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporary);

        try
        {
            writeContent(temporary);
            if (Path.GetExtension(fullOutput).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                ZipFile.CreateFromDirectory(temporary, fullOutput, CompressionLevel.Optimal, false);
            else
                Directory.Move(temporary, fullOutput);
        }
        finally
        {
            if (Directory.Exists(temporary)) Directory.Delete(temporary, true);
        }
    }
}
