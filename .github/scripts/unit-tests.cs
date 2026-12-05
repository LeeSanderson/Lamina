// Runs every unit test project: each project named *.Tests.csproj that git tracks, in either
// solution. Integration test projects, Lamina.XunitV3.Tests.Samples and the acceptance Specs
// projects don't match, so they stay out.
//
//   dotnet run .github/scripts/unit-tests.cs
//
// dotnet test runs in Microsoft.Testing.Platform mode (global.json) and rebuilds each project.
// Runs them all, even after a failure, and exits 1 if any failed.

using System.Diagnostics;

var projects = Run("git", ["ls-files", "*.Tests.csproj"], capture: true).Output
    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
if (projects.Length == 0)
{
    const string none = "No unit test projects yet.";
    Console.WriteLine(none);
    if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
    {
        File.AppendAllText(summary, none + "\n");
    }

    return 0;
}

var status = 0;
foreach (var project in projects)
{
    Console.WriteLine($"::group::{project}");
    // No -warnaserror here: in MTP mode dotnet test passes it to the test app, which exits 5.
    // TreatWarningsAsErrors in Directory.Build.props still applies.
    if (Run("dotnet", ["test", "--project", project, "-c", "Release"], capture: false).ExitCode != 0)
    {
        status = 1;
    }

    Console.WriteLine("::endgroup::");
}

return status;

static (int ExitCode, string Output) Run(string file, string[] arguments, bool capture)
{
    var start = new ProcessStartInfo(file) { RedirectStandardOutput = capture, UseShellExecute = false };
    foreach (var argument in arguments)
    {
        start.ArgumentList.Add(argument);
    }

    using var process = Process.Start(start)!;
    var output = capture ? process.StandardOutput.ReadToEnd() : "";
    process.WaitForExit();
    return (process.ExitCode, output);
}
