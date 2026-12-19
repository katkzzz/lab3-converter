namespace Lab2.Infrastructure;

public interface IProblemPackage : IDisposable
{
    IReadOnlyCollection<string> Files { get; }
    Stream OpenRead(string relativePath);
    string? FindFile(Func<string, bool> predicate);
}
