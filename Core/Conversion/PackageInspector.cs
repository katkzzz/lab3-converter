using System.Text;
using Lab2.Domain;
using Lab2.Infrastructure;

namespace Lab2.Conversion;

public static class PackageInspector
{
    public static ProblemDefinition Inspect(IProblemPackage package, string format)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var problem = format switch
        {
            "PCMS2" => Pcms2Reader.Read(package),
            "KRSU" => AdditionalReaders.ReadKrsu(package),
            "CATS" => AdditionalReaders.ReadCats(package),
            "EJUDGE" => AdditionalReaders.ReadEjudge(package),
            _ => throw new InvalidDataException("Проверка этого исходного формата пока не поддерживается.")
        };
        if (problem.Tests.Count == 0) throw new InvalidDataException("Пакет не содержит тестов.");
        return problem;
    }
}
