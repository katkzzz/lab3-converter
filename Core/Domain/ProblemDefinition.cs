namespace Lab2.Domain;

public sealed record ProblemDefinition
{
    public string? Id { get; init; }
    public double? TimeLimitSeconds { get; init; }
    public long? MemoryLimitBytes { get; init; }
    public string? InputFile { get; init; }
    public string? OutputFile { get; init; }
    public string? CheckerPath { get; init; }
    public string? InteractorPath { get; init; }
    public IReadOnlyList<ProblemTest> Tests { get; init; } = [];
    public IReadOnlyList<TestGroup> Groups { get; init; } = [];
}

public sealed record ProblemTest(string InputPath, string AnswerPath, string? GroupId, int Points);

public sealed record TestGroup(string Id, int? Points, string? Prerequisites);
