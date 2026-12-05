// The soak (Plan.md §10, criterion 1): runs the specs project <runs> times in a row with
// Lamina:Repeat=<copies>, each run starting its own system under test, and stops at the first
// run that fails.
//
//   dotnet run .github/scripts/soak.cs -- <project> <runs> <copies>
//
// Each run goes through run-xunit.cs and check-results.cs repeat, writing its results and logs
// to $TEST_RESULTS/run-<n>. A run that passes has its folder deleted, so after a failure the
// folder left behind is the failing run's, with the Docker containers' state and logs and DCP's
// session folders added (collect-logs.cs). Writes "N/<runs> passed" and a line per run to
// $GITHUB_STEP_SUMMARY (when set) and the console. Exits 0 only if every run passed. Expects
// the project to be built in Release already.

using System.Diagnostics;

if (args.Length != 3 || !int.TryParse(args[1], out var runs) || !int.TryParse(args[2], out var copies))
{
    Console.WriteLine("::error::usage: soak.cs <project> <runs> <copies>");
    return 2;
}

var project = args[0];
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
    Console.WriteLine($"::group::Run {n} of {runs}");
    Directory.CreateDirectory(dir);
    var startedMarker = Path.Combine(dir, ".started");
    File.WriteAllText(startedMarker, "");
    var clock = Stopwatch.StartNew();

    var env = new Dictionary<string, string> { ["TEST_RESULTS"] = dir, ["Lamina__Repeat"] = $"{copies}" };
    var status = Script(scripts, "run-xunit.cs", env, project, "commerce");
    if (status == 0)
    {
        status = Script(scripts, "check-results.cs", env, "repeat", Path.Combine(dir, "commerce.xml"), $"{copies}");
    }

    var took = (int)clock.Elapsed.TotalSeconds;
    Console.WriteLine("::endgroup::");

    if (status != 0)
    {
        Script(scripts, "collect-logs.cs", env, "containers", dir);
        Script(scripts, "collect-logs.cs", env, "aspire", dir, startedMarker);
        lines.Add($"- Run {n}: **failed** after {took} s. Its results and logs are in the artifact, under `run-{n}`.");
        Console.WriteLine($"::error::Soak run {n} of {runs} failed. Stopping.");
        break;
    }

    passed++;
    lines.Add($"- Run {n}: passed in {took} s.");
    Directory.Delete(dir, recursive: true);
}

var summary = string.Join('\n', [
    $"## {passed}/{runs} passed",
    "",
    $"Each run: the specs in `{project}` with `Lamina__Repeat={copies}` through Sut.Aspire.",
    "",
    .. lines,
]) + "\n";
Console.Write(summary);
if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summaryPath)
{
    File.AppendAllText(summaryPath, summary);
}

return passed == runs ? 0 : 1;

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
