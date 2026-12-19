using Lab2.Infrastructure;

namespace Lab2.Conversion;

public interface IPackageConverter
{
    string SourceFormat { get; }
    string TargetFormat { get; }
    void Convert(IProblemPackage source, string outputDirectory);
}

public sealed class PackageConverterFactory(IEnumerable<IPackageConverter> converters)
{
    private readonly IReadOnlyCollection<IPackageConverter> _converters = converters.ToArray();

    public IPackageConverter Create(string sourceFormat, string targetFormat)
    {
        var converter = _converters.FirstOrDefault(candidate =>
            candidate.SourceFormat.Equals(sourceFormat, StringComparison.OrdinalIgnoreCase) &&
            candidate.TargetFormat.Equals(targetFormat, StringComparison.OrdinalIgnoreCase));

        return converter ?? throw new ArgumentException(
            $"Преобразование {sourceFormat} -> {targetFormat} не реализовано. Доступно: " +
            string.Join(", ", _converters.Select(item => $"{item.SourceFormat} -> {item.TargetFormat}")));
    }
}
