using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Lab2.Domain;
using Lab2.Infrastructure;

namespace Lab2.Conversion;

internal static class KrsuWriter
{
    public static void Write(ProblemDefinition problem, IProblemPackage source, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        var digits = Math.Max(2, problem.Tests.Count.ToString(CultureInfo.InvariantCulture).Length);
        var root = new XElement("testinfo",
            new XElement("checker", CopyTool(problem.CheckerPath, "checker", source, outputDirectory) ?? "$fc"),
            new XElement("memorylimit", problem.MemoryLimitBytes ?? 0),
            new XElement("timelimit", Math.Round((problem.TimeLimitSeconds ?? 1d) * 1000d).ToString(CultureInfo.InvariantCulture)),
            new XElement("testversion", "1"),
            new XElement("runtype", problem.Groups.Count > 0 ? "2" : "1"));

        var interactor = CopyTool(problem.InteractorPath, "interactor", source, outputDirectory);
        if (interactor is not null)
            root.Add(new XElement("interactor", interactor));

        foreach (var group in problem.Groups)
        {
            var element = new XElement("group", new XAttribute("id", group.Id));
            if (group.Points.HasValue)
                element.Add(new XAttribute("points", group.Points.Value));
            if (!string.IsNullOrWhiteSpace(group.Prerequisites))
                element.Add(new XAttribute("prereq", group.Prerequisites.Replace(' ', ',')));
            root.Add(element);
        }

        for (var index = 0; index < problem.Tests.Count; index++)
        {
            var test = problem.Tests[index];
            var number = (index + 1).ToString(new string('0', digits), CultureInfo.InvariantCulture);
            var inputName = $"input{number}.txt";
            var outputName = $"output{number}.txt";
            Copy(source, test.InputPath, Path.Combine(outputDirectory, inputName));
            Copy(source, test.AnswerPath, Path.Combine(outputDirectory, outputName));

            var element = new XElement("test",
                new XAttribute("input", inputName),
                new XAttribute("output", outputName),
                new XAttribute("points", test.Points));
            if (!string.IsNullOrWhiteSpace(test.GroupId))
                element.Add(new XAttribute("groupid", test.GroupId));
            root.Add(element);
        }

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        var settings = new XmlWriterSettings { Indent = true, Encoding = new System.Text.UTF8Encoding(false) };
        using var writer = XmlWriter.Create(Path.Combine(outputDirectory, "testinfo.xml"), settings);
        document.Save(writer);
    }

    private static string? CopyTool(string? sourcePath, string fallbackName, IProblemPackage source, string outputDirectory)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            return null;
        var extension = Path.GetExtension(sourcePath);
        var targetName = string.IsNullOrWhiteSpace(Path.GetFileName(sourcePath)) ? fallbackName + extension : Path.GetFileName(sourcePath);
        Copy(source, sourcePath, Path.Combine(outputDirectory, targetName));
        return targetName;
    }

    private static void Copy(IProblemPackage source, string sourcePath, string targetPath)
    {
        using var input = source.OpenRead(sourcePath);
        using var output = File.Create(targetPath);
        input.CopyTo(output);
    }
}
