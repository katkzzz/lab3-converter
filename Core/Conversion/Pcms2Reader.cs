using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Lab2.Domain;
using Lab2.Infrastructure;

namespace Lab2.Conversion;

internal static partial class Pcms2Reader
{
    public static ProblemDefinition Read(IProblemPackage package)
    {
        var problemPath = package.FindFile(path => FileName(path).Equals("problem.xml", StringComparison.OrdinalIgnoreCase))
                          ?? throw new InvalidDataException("В пакете PCMS2 не найден problem.xml.");
        using var stream = package.OpenRead(problemPath);
        var root = XDocument.Load(stream).Root ?? throw new InvalidDataException("Файл problem.xml пуст.");
        var problemDirectory = DirectoryName(problemPath);

        var testsets = root.Descendants("testset").ToArray();
        var main = testsets.FirstOrDefault(element => (string?)element.Attribute("name") == "main")
                   ?? testsets.FirstOrDefault()
                   ?? throw new InvalidDataException("В problem.xml отсутствует testset.");

        return main.Element("tests") is not null
            ? ReadPolygon(root, main, package, problemDirectory)
            : ReadLegacy(root, main, package, problemDirectory);
    }

    private static ProblemDefinition ReadPolygon(XElement root, XElement testset, IProblemPackage package, string problemDirectory)
    {
        var inputPattern = testset.Element("input-path-pattern")?.Value ?? "tests/%02d";
        var answerPattern = testset.Element("answer-path-pattern")?.Value ?? "tests/%02d.a";
        var testNodes = testset.Element("tests")?.Elements("test").ToArray() ?? [];
        if (testNodes.Length == 0)
            throw new InvalidDataException("В основном testset отсутствуют тесты.");

        var tests = testNodes.Select((test, index) => CreateTest(package, problemDirectory,
            inputPattern, answerPattern, index + 1, (string?)test.Attribute("group"), 0)).ToArray();
        var groups = tests.Where(test => !string.IsNullOrWhiteSpace(test.GroupId))
            .Select(test => test.GroupId!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => new TestGroup(id, null, null)).ToArray();

        var checker = root.Element("assets")?.Element("checker")?.Element("binary")?.Attribute("path")?.Value;
        var interactor = root.Element("assets")?.Element("interactor")?.Element("binary")?.Attribute("path")?.Value;

        return new ProblemDefinition
        {
            Id = (string?)root.Attribute("short-name") ?? (string?)root.Attribute("id"),
            TimeLimitSeconds = ParseDuration(testset.Element("time-limit")?.Value) / 1000d,
            MemoryLimitBytes = ParseLong(testset.Element("memory-limit")?.Value),
            InputFile = (string?)root.Element("judging")?.Attribute("input-file"),
            OutputFile = (string?)root.Element("judging")?.Attribute("output-file"),
            CheckerPath = ResolveOptionalFile(package, problemDirectory, checker),
            InteractorPath = ResolveOptionalFile(package, problemDirectory, interactor),
            Tests = tests,
            Groups = groups
        };
    }

    private static ProblemDefinition ReadLegacy(XElement root, XElement testset, IProblemPackage package, string problemDirectory)
    {
        var inputPattern = (string?)testset.Attribute("input-href") ?? "tests/##";
        var answerPattern = (string?)testset.Attribute("answer-href") ?? "tests/##.a";
        var tests = new List<ProblemTest>();
        var groups = new List<TestGroup>();
        var sequence = 0;

        foreach (var node in testset.Elements())
        {
            if (node.Name.LocalName == "test")
            {
                sequence++;
                tests.Add(CreateTest(package, problemDirectory, inputPattern, answerPattern, sequence, null,
                    ParseInt((string?)node.Attribute("points")) ?? 0));
            }
            else if (node.Name.LocalName == "test-group")
            {
                var groupId = (groups.Count + 1).ToString(CultureInfo.InvariantCulture);
                groups.Add(new TestGroup(groupId, ParseInt((string?)node.Attribute("group-bonus")),
                    (string?)node.Attribute("require-groups")));
                foreach (var test in node.Elements("test"))
                {
                    sequence++;
                    tests.Add(CreateTest(package, problemDirectory, inputPattern, answerPattern, sequence, groupId,
                        ParseInt((string?)test.Attribute("points")) ?? 0));
                }
            }
        }

        if (tests.Count == 0)
            throw new InvalidDataException("В основном testset отсутствуют тесты.");

        var checker = root.Descendants("verifier").Elements("binary").FirstOrDefault()?.Attribute("file")?.Value;
        var interactor = root.Descendants("interactor").Elements("binary").FirstOrDefault()?.Attribute("file")?.Value;

        return new ProblemDefinition
        {
            Id = (string?)root.Attribute("id"),
            TimeLimitSeconds = ParseDuration((string?)testset.Attribute("time-limit")),
            MemoryLimitBytes = ParseLong((string?)testset.Attribute("memory-limit")),
            InputFile = (string?)testset.Attribute("input-name"),
            OutputFile = (string?)testset.Attribute("output-name"),
            CheckerPath = ResolveOptionalFile(package, problemDirectory, checker),
            InteractorPath = ResolveOptionalFile(package, problemDirectory, interactor),
            Tests = tests,
            Groups = groups
        };
    }

    private static ProblemTest CreateTest(IProblemPackage package, string root, string inputPattern,
        string answerPattern, int number, string? groupId, int points)
    {
        var input = ResolveTestFile(package, root, inputPattern, number);
        var answer = ResolveTestFile(package, root, answerPattern, number);
        return new ProblemTest(input, answer, groupId, points);
    }

    private static string ResolveTestFile(IProblemPackage package, string root, string pattern, int number)
    {
        var hashes = HashRun().Match(pattern);
        string relative;
        if (hashes.Success)
        {
            relative = pattern[..hashes.Index] + number.ToString(new string('0', hashes.Length), CultureInfo.InvariantCulture) + pattern[(hashes.Index + hashes.Length)..];
        }
        else
        {
            var printf = PrintfNumber().Match(pattern);
            if (printf.Success)
            {
                var width = ParseInt(printf.Groups[1].Value) ?? 0;
                var formatted = width > 0
                    ? number.ToString(new string('0', width), CultureInfo.InvariantCulture)
                    : number.ToString(CultureInfo.InvariantCulture);
                relative = pattern[..printf.Index] + formatted + pattern[(printf.Index + printf.Length)..];
            }
            else
            {
                relative = pattern;
            }
        }
        var candidate = Combine(root, relative);
        if (package.Files.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            return candidate;

        var loose = package.Files.FirstOrDefault(file =>
            FileName(file).Equals(FileName(relative), StringComparison.OrdinalIgnoreCase));
        return loose ?? throw new InvalidDataException($"Не найден файл теста '{relative}'.");
    }

    private static string? ResolveOptionalFile(IProblemPackage package, string root, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        var candidate = Combine(root, path);
        if (package.Files.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            return candidate;
        return package.Files.FirstOrDefault(file => FileName(file).Equals(FileName(path), StringComparison.OrdinalIgnoreCase));
    }

    private static string Combine(string root, string path) =>
        string.IsNullOrEmpty(root) ? Normalize(path) : Normalize(root + "/" + path);
    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');
    private static string DirectoryName(string path)
    {
        var normalized = Normalize(path);
        var separator = normalized.LastIndexOf('/');
        return separator < 0 ? "" : normalized[..separator];
    }
    private static string FileName(string path) => Normalize(path).Split('/').Last();
    private static int? ParseInt(string? value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;
    private static long? ParseLong(string? value) => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;
    private static double? ParseDuration(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        value = value.Trim();
        if (value.EndsWith("ms", StringComparison.OrdinalIgnoreCase) &&
            double.TryParse(value[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var milliseconds))
            return milliseconds / 1000d;
        return double.TryParse(value.TrimEnd('s', 'S'), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? seconds : null;
    }

    [GeneratedRegex("#+")]
    private static partial Regex HashRun();

    [GeneratedRegex("%0?(\\d*)d")]
    private static partial Regex PrintfNumber();
}
