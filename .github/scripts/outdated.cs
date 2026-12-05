// The dependency check (Plan.md §9.2): runs dotnet outdated over both solutions and writes a
// section per solution to $GITHUB_STEP_SUMMARY (when set).
//
//   dotnet run .github/scripts/outdated.cs -- <blocking: true|false>
//
// Outdated packages fail the step when blocking is true (push and nightly) and only warn when
// it's false (pull requests). Expects the local tools to be restored (dotnet tool restore).

using System.Diagnostics;

// Held back on purpose (Plan.md §9.2):
// - EF Core 11 targets net11.0 only; Folio is net10.0 (#47).
// - Microsoft.CodeAnalysis.CSharp 5.0.0 is the channel generator's compiler baseline
//   (.NET 10 GA), so the generator loads on every SDK 10 compiler. Permanent
//   (docs/adr/0004-roslyn-5-0-generator-baseline.md).
// - Microsoft.Extensions.Hosting.Abstractions 10.0.0 is Lamina.Runtime's floor. The runtime runs inside SUT
//   services, and a newer version lifts their shared-framework Microsoft.Extensions assemblies, which runs two
//   LoggerMessage generators side by side (CS0757) (#74).
var solutions = new Dictionary<string, string[]>
{
    ["packages/Lamina.slnx"] = ["Microsoft.CodeAnalysis.", "Microsoft.Extensions.Hosting.Abstractions"],
    ["folio/Folio.slnx"] = ["Microsoft.EntityFrameworkCore.", "Microsoft.CodeAnalysis.", "Microsoft.Extensions.Hosting.Abstractions"],
};

if (args.Length != 1 || !bool.TryParse(args[0], out var blocking))
{
    Console.WriteLine("::error::usage: outdated.cs <blocking: true|false>");
    return 2;
}

var summaryPath = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
var temp = Environment.GetEnvironmentVariable("RUNNER_TEMP") is { Length: > 0 } runnerTemp ? runnerTemp : Path.GetTempPath();
var anyOutdated = false;
foreach (var (solution, excludes) in solutions)
{
    var report = Path.Combine(temp, $"outdated-{Path.GetFileNameWithoutExtension(solution)}.md");
    var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
    foreach (var argument in new[] { "outdated", solution }
                 .Concat(excludes.SelectMany(exclude => new[] { "--exclude", exclude }))
                 .Concat(["--fail-on-updates", "--output-format", "markdown", "--output", report]))
    {
        start.ArgumentList.Add(argument);
    }

    using var outdated = Process.Start(start)!;
    outdated.WaitForExit();

    string section;
    if (outdated.ExitCode == 0)
    {
        section = $"### `{solution}`: all packages up to date\n";
    }
    else
    {
        anyOutdated = true;
        section = $"### `{solution}`: outdated packages\n" + (File.Exists(report) ? File.ReadAllText(report) : "");
    }

    if (!string.IsNullOrEmpty(summaryPath))
    {
        File.AppendAllText(summaryPath, section + "\n");
    }
}

if (!anyOutdated)
{
    return 0;
}

if (blocking)
{
    Console.WriteLine("::error::Outdated packages found. See the job summary.");
    return 1;
}

Console.WriteLine("::warning::Outdated packages found. See the job summary. This does not block pull requests.");
return 0;
