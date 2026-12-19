using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Lab2.Domain;
using Lab2.Infrastructure;

namespace Lab2.Conversion;

internal static class AdditionalWriters
{
    public static void Write(ProblemDefinition problem, IProblemPackage source, string directory, string format)
    {
        string? CopyTool(string? path, string name)
        {
            if (path is null)
                return null;
            var target = name + Path.GetExtension(path);
            FormatFiles.Copy(source, path, directory, target);
            return target;
        }
        var checker = CopyTool(problem.CheckerPath, "checker");
        var interactor = CopyTool(problem.InteractorPath, "interactor");
        for (var index = 0; index < problem.Tests.Count; index++)
        {
            var test = problem.Tests[index];
            FormatFiles.Copy(source, test.InputPath, directory, $"tests/{index + 1:00}");
            FormatFiles.Copy(source, test.AnswerPath, directory, $"tests/{index + 1:00}.a");
        }
        if (format == "PCMS2")
        {
            var tests = new XElement("testset", new XAttribute("name", "main"),
                new XAttribute("input-href", "tests/##"), new XAttribute("answer-href", "tests/##.a"),
                new XAttribute("time-limit", (problem.TimeLimitSeconds ?? 1).ToString(CultureInfo.InvariantCulture) + "s"),
                new XAttribute("memory-limit", problem.MemoryLimitBytes ?? 268435456),
                problem.Tests.Select(test => new XElement("test", new XAttribute("points", test.Points))));
            var script = new XElement("script", new XAttribute("type", "%ioi"), tests);
            if (problem.Groups.Count > 0)
            {
                tests.Elements("test").Remove();
                var groupOrder = problem.Tests.Select(test => test.GroupId).Distinct().ToArray();
                if (groupOrder.Any(id => id is null))
                    throw new InvalidDataException("Смешанные сгруппированные и несгруппированные тесты пока не поддерживаются.");
                var groupMap = groupOrder.Select((id, index) => (id: id!, number: index + 1)).ToDictionary(item => item.id, item => item.number);
                foreach (var groupId in groupOrder)
                {
                    var group = problem.Groups.Single(item => item.Id == groupId);
                    var groupTests = problem.Tests.Select((test, index) => (test, index)).Where(item => item.test.GroupId == groupId).ToArray();
                    if (groupTests[^1].index - groupTests[0].index + 1 != groupTests.Length)
                        throw new InvalidDataException("Группа должна содержать последовательные тесты.");
                    var node = new XElement("test-group", new XAttribute("score", "sum"));
                    if (group.Points.HasValue)
                        node.Add(new XAttribute("group-bonus", group.Points.Value));
                    if (!string.IsNullOrWhiteSpace(group.Prerequisites))
                    {
                        var prerequisites = group.Prerequisites.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
                        if (prerequisites.Any(id => !groupMap.ContainsKey(id)))
                            throw new InvalidDataException("Неизвестная зависимость группы.");
                        node.Add(new XAttribute("require-groups", string.Join(" ", prerequisites.Select(id => groupMap[id]))));
                    }
                    node.Add(groupTests.Select(item => new XElement("test", new XAttribute("points", item.test.Points))));
                    tests.Add(node);
                }
            }
            if (checker is not null)
                script.Add(new XElement("verifier", new XAttribute("type", "%alt"), new XElement("binary", new XAttribute("file", checker))));
            if (interactor is not null)
                script.Add(new XElement("interactor", new XAttribute("type", "%testlib"), new XElement("binary", new XAttribute("file", interactor))));
            new XDocument(new XElement("problem", new XAttribute("id", problem.Id ?? "problem"), new XElement("judging", script))).Save(Path.Combine(directory, "problem.xml"));
        }
        else if (format == "CATS")
        {
            var root = new XElement("Problem", new XAttribute("title", problem.Id ?? "Converted problem"),
                new XAttribute("tlimit", problem.TimeLimitSeconds ?? 1), new XAttribute("mlimit", (problem.MemoryLimitBytes ?? 268435456) / 1048576d),
                new XAttribute("inputFile", "*STDIN"), new XAttribute("outputFile", "*STDOUT"));
            if (checker is not null)
                root.Add(new XElement("Checker", new XAttribute("name", "checker"), new XAttribute("src", checker), new XAttribute("style", "testlib")));
            for (var index = 0; index < problem.Tests.Count; index++)
                root.Add(new XElement("Test", new XAttribute("rank", index + 1), new XAttribute("points", problem.Tests[index].Points),
                new XElement("In", new XAttribute("src", $"tests/{index + 1:00}")), new XElement("Out", new XAttribute("src", $"tests/{index + 1:00}.a"))));
            new XDocument(new XElement("CATS", new XAttribute("version", "1.4"), root)).Save(Path.Combine(directory, "problem.xml"));
        }
        else if (format == "EJUDGE")
        {
            var config = new StringBuilder("[problem]\nuse_stdin = 1\nuse_stdout = 1\nuse_corr = 1\n");
            config.AppendLine($"time_limit = {Math.Ceiling(problem.TimeLimitSeconds ?? 1).ToString(CultureInfo.InvariantCulture)}");
            config.AppendLine($"max_vm_size = {problem.MemoryLimitBytes ?? 268435456}");
            config.AppendLine("test_pat = \"%02d\"\ncorr_pat = \"%02d.a\"");
            if (checker is not null)
                config.AppendLine($"check_cmd = \"{checker}\"\nenable_testlib_mode = 1");
            var groups = new StringBuilder();
            foreach (var group in problem.Groups)
            {
                var indices = problem.Tests.Select((test, index) => (test, number: index + 1)).Where(item => item.test.GroupId == group.Id).ToArray();
                if (indices.Length == 0)
                    continue;
                if (indices[^1].number - indices[0].number + 1 != indices.Length)
                    throw new InvalidDataException("EJUDGE требует последовательные тесты внутри группы.");
                if (indices.Select(item => item.test.Points).Distinct().Count() > 1)
                    throw new InvalidDataException("Неодинаковые баллы тестов внутри группы EJUDGE не поддерживаются.");
                groups.AppendLine($"group {group.Id} {{\n tests {indices[0].number}-{indices[^1].number};");
                if (group.Points.HasValue)
                    groups.AppendLine($" score {group.Points};");
                if (indices[0].test.Points != 0)
                    groups.AppendLine($" test_score {indices[0].test.Points};");
                if (!string.IsNullOrWhiteSpace(group.Prerequisites))
                    groups.AppendLine($" requires {group.Prerequisites.Replace(' ', ',')};");
                groups.AppendLine("}");
            }
            if (problem.Groups.Count == 0)
                for (var index = 0; index < problem.Tests.Count; index++)
                    groups.AppendLine($"group {index + 1} {{ tests {index + 1}-{index + 1}; score {problem.Tests[index].Points}; }}");
            File.WriteAllText(Path.Combine(directory, "valuer.cfg"), groups.ToString());
            File.WriteAllText(Path.Combine(directory, "problem.cfg"), config.ToString());
        }
        else
            throw new InvalidDataException("Неизвестный целевой формат.");
    }
}
