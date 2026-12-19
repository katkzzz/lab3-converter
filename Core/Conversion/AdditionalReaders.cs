using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Lab2.Domain;
using Lab2.Infrastructure;

namespace Lab2.Conversion;

internal static class AdditionalReaders
{
    public static ProblemDefinition ReadKrsu(IProblemPackage package)
    {
        var descriptor = FormatFiles.Find(package, "testinfo.xml");
        var root = FormatFiles.Xml(package, descriptor);
        if (root.Name != "testinfo")
            throw new InvalidDataException("Ожидается testinfo.");
        string? Tool(string tag)
        {
            var path = root.Element(tag)?.Value;
            if (string.IsNullOrWhiteSpace(path) || path == "$fc")
                return null;
            if (path.StartsWith('$'))
                throw new InvalidDataException("Неизвестный встроенный checker KRSU.");
            return FormatFiles.Resolve(package, descriptor, path);
        }
        return new ProblemDefinition
        {
            TimeLimitSeconds = FormatFiles.Number(root.Element("timelimit")?.Value, 1000) / 1000,
            MemoryLimitBytes = (long)FormatFiles.Number(root.Element("memorylimit")?.Value),
            CheckerPath = Tool("checker"),
            InteractorPath = Tool("interactor"),
            Groups = root.Elements("group").Select(group => new TestGroup((string?)group.Attribute("id") ?? "", (int?)group.Attribute("points"), (string?)group.Attribute("prereq"))).ToArray(),
            Tests = root.Elements("test").Select(test => new ProblemTest(
                FormatFiles.Resolve(package, descriptor, (string?)test.Attribute("input") ?? ""),
                FormatFiles.Resolve(package, descriptor, (string?)test.Attribute("output") ?? ""),
                (string?)test.Attribute("groupid"), (int?)test.Attribute("points") ?? 0)).ToArray()
        };
    }

    public static ProblemDefinition ReadCats(IProblemPackage package)
    {
        var descriptor = package.Files.Where(path => path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault(path => FormatFiles.Xml(package, path).Name == "CATS") ?? throw new InvalidDataException("Не найден XML CATS.");
        var root = FormatFiles.Xml(package, descriptor).Element("Problem") ?? throw new InvalidDataException("Нет Problem.");
        var tests = new SortedDictionary<int, ProblemTest>();
        foreach (var node in root.Elements().Where(node => node.Name == "Test" || node.Name == "TestRange"))
        {
            var range = node.Name == "TestRange" ? $"{node.Attribute("from")?.Value}-{node.Attribute("to")?.Value}" : (string?)node.Attribute("rank") ?? "";
            var input = (string?)node.Element("In")?.Attribute("src");
            var answer = (string?)node.Element("Out")?.Attribute("src");
            if (input is null || answer is null)
                throw new InvalidDataException("CATS: нужны готовые In/Out с src. Пакет с генератором или Out use=solution требует заранее сгенерированных тестов и ответов.");
            foreach (var part in range.Split(','))
            {
                var bounds = part.Split('-');
                if (!int.TryParse(bounds[0], out var first) || !int.TryParse(bounds[^1], out var last) || first < 1 || last < first || last > 10000)
                    throw new InvalidDataException("Неподдерживаемый диапазон CATS.");
                for (var number = first; number <= last; number++)
                    tests.Add(number, new ProblemTest(
                    FormatFiles.Resolve(package, descriptor, FormatFiles.Pattern(input, number)),
                    FormatFiles.Resolve(package, descriptor, FormatFiles.Pattern(answer, number)), null, (int?)node.Attribute("points") ?? 0));
            }
        }
        var checker = (string?)root.Element("Checker")?.Attribute("src");
        return new ProblemDefinition
        {
            Id = (string?)root.Attribute("title"),
            TimeLimitSeconds = FormatFiles.Number((string?)root.Attribute("tlimit"), 1),
            MemoryLimitBytes = (long)(FormatFiles.Number((string?)root.Attribute("mlimit"), 256) * 1048576),
            InputFile = (string?)root.Attribute("inputFile"),
            OutputFile = (string?)root.Attribute("outputFile"),
            CheckerPath = checker is null ? null : FormatFiles.Resolve(package, descriptor, checker),
            Tests = tests.Values.ToArray()
        };
    }

    public static ProblemDefinition ReadEjudge(IProblemPackage package)
    {
        var descriptor = FormatFiles.Find(package, "problem.cfg");
        var config = Regex.Matches(FormatFiles.Text(package, descriptor), @"(?m)^\s*(\w+)\s*=\s*([^\r\n#]+)")
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value.Trim().Trim('"'));
        string Get(string key, string fallback) => config.GetValueOrDefault(key, fallback);
        var tests = new List<ProblemTest>();
        var prefix = (Path.GetDirectoryName(descriptor)?.Replace('\\', '/') ?? "");
        for (var number = 1; number <= 10000; number++)
        {
            var relative = "tests/" + FormatFiles.Pattern(Get("test_pat", "%02d"), number);
            if (!package.Files.Contains((prefix + "/" + relative).TrimStart('/')))
                break;
            tests.Add(new ProblemTest(FormatFiles.Resolve(package, descriptor, relative),
                FormatFiles.Resolve(package, descriptor, "tests/" + FormatFiles.Pattern(Get("corr_pat", "%02d.a"), number)), null, 0));
        }
        var groups = new List<TestGroup>();
        var valuerPath = (prefix + "/valuer.cfg").TrimStart('/');
        if (package.Files.Contains(valuerPath))
        {
            var text = Regex.Replace(FormatFiles.Text(package, valuerPath), @"(?m)#.*$", "");
            foreach (Match group in Regex.Matches(text, @"group\s+(\w+)\s*\{([^}]+)\}"))
            {
                var id = group.Groups[1].Value;
                var body = group.Groups[2].Value;
                if (Regex.IsMatch(body, @"\b(offline|skip|pass_if_count|0_if|sets_marked|skip_if_not_rejudge)\b"))
                    throw new InvalidDataException("Неподдерживаемые правила оценки EJUDGE.");
                var range = Regex.Match(body, @"tests\s+(\d+)\s*-\s*(\d+)\s*;");
                if (!range.Success)
                    throw new InvalidDataException("Ожидается диапазон tests в valuer.cfg.");
                var first = int.Parse(range.Groups[1].Value);
                var last = int.Parse(range.Groups[2].Value);
                if (first < 1 || last > tests.Count || last < first)
                    throw new InvalidDataException("В группе EJUDGE указаны отсутствующие тесты.");
                var score = Regex.Match(body, @"\bscore\s+(\d+)\s*;");
                var perTest = Regex.Match(body, @"\btest_score\s+(\d+)\s*;");
                var requires = Regex.Match(body, @"requires\s+([^;]+);");
                groups.Add(new TestGroup(id, score.Success ? int.Parse(score.Groups[1].Value) : null, requires.Success ? requires.Groups[1].Value : null));
                for (var index = first - 1; index < last; index++)
                    tests[index] = tests[index] with
                    {
                        GroupId = id,
                        Points = perTest.Success ? int.Parse(perTest.Groups[1].Value) : 0
                    };
            }
        }
        return new ProblemDefinition
        {
            Id = Get("internal_name", "problem"),
            TimeLimitSeconds = FormatFiles.Number(Get("time_limit", "1")),
            MemoryLimitBytes = FormatFiles.Memory(Get("max_vm_size", "256M")),
            CheckerPath = config.ContainsKey("check_cmd") ? FormatFiles.Resolve(package, descriptor, config["check_cmd"]) : null,
            Tests = tests,
            Groups = groups
        };
    }
}

