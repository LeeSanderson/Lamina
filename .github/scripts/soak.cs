// The soak (Plan.md §10): runs every suite <runs> times in a row with Lamina:Repeat=<copies>,
// and stops at the first run in which any suite fails.
//
//   dotnet run .github/scripts/soak.cs -- <runs> <copies> <suite>=<project> [<suite>=<project>...]
//
// A run is every suite in turn, in the order given. Each suite starts its own system under test
// through Sut.Aspire with only the deployable units its suite configuration asks for, so the soak
// never names units. A suite goes through run-xunit.cs (as <suite>) and check-results.cs repeat,
// writing its results, logs and failure evidence to $TEST_RESULTS/run-<n>. A run that passes has
// its folder deleted, so after a failure the folder left behind is the failing run's, with the
// Docker containers' state and logs and DCP's session folders added (collect-logs.cs). Writes
// "N/<runs> passed" and a line per run to $GITHUB_STEP_SUMMARY (when set) and the console. Exits
// 0 only if every run passed. Expects every project to be built in Release already.

using System.Diagnostics;

if (Parse(args) is not var (runs, copies, suites))
{
    Console.WriteLine("::error::usage: soak.cs <runs> <copies (2 or more)> <suite>=<project> [<suite>=<project>...]");
    return 2;
}

var results = Environment.GetEnvironmentVariable("TEST_RESULTS");
if (string.IsNullOrEmpty(results))
{
    Console.WriteLine("::error::TEST_RESULTS must name the results directory.");
    return 2;
}

var scripts = ScriptsDirectory();
var passed = 0;
var lines = new List<string>();
for (var n = 1; n <= runs; n++)
{
    var dir = Path.Combine(results, $"run-{n}");
    Directory.CreateDirectory(dir);
    var startedMarker = Path.Combine(dir, ".started");
    File.WriteAllText(startedMarker, "");
    var clock = Stopwatch.StartNew();

    var env = new Dictionary<string, string>
    {
        ["TEST_RESULTS"] = dir,
        ["Lamina__Repeat"] = $"{copies}",
        ["Lamina__Evidence__Path"] = Path.Combine(dir, "evidence"),
    };
    string? failed = null;
    foreach (var (suite, project) in suites)
    {
        Console.WriteLine($"::group::Run {n} of {runs}: {suite}");
        var status = Script(scripts, "run-xunit.cs", env, project, suite);
        if (status == 0)
        {
            status = Script(scripts, "check-results.cs", env, "repeat", Path.Combine(dir, $"{suite}.xml"), $"{copies}");
        }

        Console.WriteLine("::endgroup::");
        if (status != 0)
        {
            failed = suite;
            break;
        }
    }

    var took = (int)clock.Elapsed.TotalSeconds;
    if (failed is not null)
    {
        Script(scripts, "collect-logs.cs", env, "containers", dir);
        Script(scripts, "collect-logs.cs", env, "aspire", dir, startedMarker);
        lines.Add($"- Run {n}: **failed** in the {failed} suite after {took} s. Its results and logs are in the artifact, under `run-{n}`.");
        Console.WriteLine($"::error::Soak run {n} of {runs} failed in the {failed} suite. Stopping.");
        break;
    }

    passed++;
    lines.Add($"- Run {n}: passed in {took} s.");
    Directory.Delete(dir, recursive: true);
}

var summary = string.Join('\n', [
    $"## {passed}/{runs} passed",
    "",
    $"Each run: the {string.Join(", ", suites.Select(s => $"{s.Suite} (`{s.Project}`)"))} specs, one suite after another, with `Lamina__Repeat={copies}` through Sut.Aspire.",
    "",
    .. lines,
]) + "\n";
Console.Write(summary);
if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summaryPath)
{
    File.AppendAllText(summaryPath, summary);
}

return passed == runs ? 0 : 1;

// Null unless args are <runs> <copies> and at least one <suite>=<project>, with distinct suite names.
// Copies must be at least 2: Lamina names copies "[copy k/n]" only when it repeats, which check-results repeat needs.
static (int Runs, int Copies, List<(string Suite, string Project)> Suites)? Parse(string[] args)
{
    if (args.Length < 3 || !int.TryParse(args[0], out var runs) || runs < 1 || !int.TryParse(args[1], out var copies) || copies < 2)
    {
        return null;
    }

    var suites = new List<(string Suite, string Project)>();
    foreach (var arg in args[2..])
    {
        var parts = arg.Split('=', 2);
        if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0 || suites.Any(s => s.Suite == parts[0]))
        {
            return null;
        }

        suites.Add((parts[0], parts[1]));
    }

    return (runs, copies, suites);
}

// Runs another file-based app in this folder and returns its exit code.
static int Script(string scripts, string tool, Dictionary<string, string> env, params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
    foreach (var argument in new[] { "run", Path.Combine(scripts, tool), "--" }.Concat(arguments))
    {
        start.ArgumentList.Add(argument);
    }

    foreach (var (key, value) in env)
    {
        start.Environment[key] = value;
    }

    using var process = Process.Start(start)!;
    process.WaitForExit();
    return process.ExitCode;
}

// dotnet run of a file-based app records the folder holding its source file.
static string ScriptsDirectory() =>
    AppContext.GetData("EntryPointFileDirectoryPath") as string
    ?? throw new InvalidOperationException("Run soak.cs with dotnet run .github/scripts/soak.cs.");
