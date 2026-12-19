using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Lab2.Domain;
using Lab2.Infrastructure;

namespace Lab2.Conversion;

public static class BuiltInConverters
{
    public static IEnumerable<IPackageConverter> Create()
    {
        string[] formats = ["PCMS2", "KRSU", "CATS", "EJUDGE"];
        foreach (var source in formats)
            foreach (var target in formats)
                if (source != target)
                    yield return new FormatConverter(source, target);
    }
}

public sealed class FormatConverter(string sourceFormat, string targetFormat) : IPackageConverter
{
    public string SourceFormat => sourceFormat;
    public string TargetFormat => targetFormat;

    public void Convert(IProblemPackage source, string outputDirectory)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var problem = sourceFormat switch
        {
            "PCMS2" => Pcms2Reader.Read(source),
            "KRSU" => AdditionalReaders.ReadKrsu(source),
            "CATS" => AdditionalReaders.ReadCats(source),
            "EJUDGE" => AdditionalReaders.ReadEjudge(source),
            _ => throw new InvalidDataException("Неизвестный исходный формат.")
        };
        if (problem.Tests.Count == 0)
            throw new InvalidDataException("Нет тестов.");
        if (problem.Groups.Count > 0 && targetFormat == "CATS")
            throw new InvalidDataException("Это направление пока поддерживает только пакеты без групп: оценка по группам не будет молча потеряна.");
        if (problem.InteractorPath is not null && targetFormat is "CATS" or "EJUDGE")
            throw new InvalidDataException("Интерактивные задачи в этом направлении пока не поддерживаются.");
        if (targetFormat == "CATS" && problem.CheckerPath is not null && Path.GetExtension(problem.CheckerPath).ToLowerInvariant() is not (".cpp" or ".c" or ".pas" or ".dpr" or ".java" or ".cs" or ".py"))
            throw new InvalidDataException("CATS требует исходный код checker, а в пакете доступен только бинарный файл.");
        Directory.CreateDirectory(outputDirectory);
        if (targetFormat == "KRSU")
            KrsuWriter.Write(problem, source, outputDirectory);
        else
            AdditionalWriters.Write(problem, source, outputDirectory, targetFormat);
    }
}


