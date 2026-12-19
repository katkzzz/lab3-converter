using Lab2.Conversion;
using Lab2.Infrastructure;

// A distinct menu item makes installation and permissions observable in integration tests.
public sealed class DemoConverter : IPackageConverter
{
    public string SourceFormat => "PCMS2";
    public string TargetFormat => "KRSU-DEMO";
    public void Convert(IProblemPackage source, string outputDirectory) =>
        new FormatConverter("PCMS2", "KRSU").Convert(source, outputDirectory);
}
