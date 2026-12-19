using Lab2.Infrastructure;

namespace Lab2.Conversion;

public sealed class Pcms2ToKrsuConverter : IPackageConverter
{
    public string SourceFormat => "PCMS2";
    public string TargetFormat => "KRSU";

    public void Convert(IProblemPackage source, string outputDirectory)
    {
        var problem = Pcms2Reader.Read(source);
        KrsuWriter.Write(problem, source, outputDirectory);
    }
}
