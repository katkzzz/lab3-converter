using Lab2.Conversion;
using Lab2.Infrastructure;
using System.Xml.Linq;

if (args.Length != 1) throw new ArgumentException("Укажите путь к папке с примерами KRSU, PCMS2, CATS, EJUDGE.");
var examples = Path.GetFullPath(args[0]);
var output = Path.Combine(AppContext.BaseDirectory, "results", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(output);
var converters = BuiltInConverters.Create().ToArray();
void Convert(string from, string to, string input, string name)
{
    using var source = ProblemPackage.Open(input);
    converters.Single(item => item.SourceFormat == from && item.TargetFormat == to).Convert(source, Path.Combine(output, name));
    Console.WriteLine($"PASS {from}->{to}: {name}");
}
foreach (var target in new[] { "PCMS2", "CATS", "EJUDGE" })
{
    Convert("KRSU", target, Path.Combine(examples, "KRSU", "A"), target);
    Convert(target, "KRSU", Path.Combine(output, target), target + "-back");
    for (var index = 1; index <= 27; index++)
    {
        foreach (var prefix in new[] { "input", "output" })
            if (!File.ReadAllBytes(Path.Combine(examples, "KRSU", "A", $"{prefix}{index:00}.txt")).SequenceEqual(File.ReadAllBytes(Path.Combine(output, target + "-back", $"{prefix}{index:00}.txt"))))
                throw new Exception("Changed test contents");
    }
}
try { Convert("CATS", "KRSU", Path.Combine(examples, "CATS"), "cats-original"); throw new Exception("Expected missing answers error"); }
catch (InvalidDataException error) { Console.WriteLine("EXPECTED CATS rejection: " + error.Message); }
Console.WriteLine("Round trips verified: all 27 inputs and answers preserved.");
Convert("EJUDGE", "PCMS2", Path.Combine(output, "EJUDGE"), "ejudge-pcms");
Convert("PCMS2", "EJUDGE", Path.Combine(output, "PCMS2"), "pcms-ejudge");
Convert("PCMS2", "CATS", Path.Combine(output, "PCMS2"), "pcms-cats");
Convert("CATS", "PCMS2", Path.Combine(output, "CATS"), "cats-pcms");
Convert("CATS", "EJUDGE", Path.Combine(output, "CATS"), "cats-ejudge");
try { Convert("EJUDGE", "KRSU", Path.Combine(examples,"EJUDGE","sample"), "empty-ejudge"); throw new Exception("Expected empty tests error"); }
catch (InvalidDataException error) { Console.WriteLine("EXPECTED EJUDGE rejection: " + error.Message); }
Convert("PCMS2", "KRSU", Path.Combine(examples,"PCMS2","sample"), "pcms-original");
var flatEjudge = Path.Combine(output, "flat-ejudge");
Directory.CreateDirectory(flatEjudge);
File.Copy(Path.Combine(output, "EJUDGE", "problem.cfg"), Path.Combine(flatEjudge, "problem.cfg"));
Directory.CreateDirectory(Path.Combine(flatEjudge, "tests"));
foreach (var file in Directory.GetFiles(Path.Combine(output, "EJUDGE", "tests"))) File.Copy(file, Path.Combine(flatEjudge, "tests", Path.GetFileName(file)));
Convert("EJUDGE", "CATS", flatEjudge, "ejudge-cats");

