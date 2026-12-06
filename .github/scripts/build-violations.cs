// Builds Folio.Violations, the project of deliberate analyzer violations, and expects the build to fail.
//
//   dotnet run .github/scripts/build-violations.cs -- <log.sarif>
//       Run from the repository root. Builds folio/tests/Violations in Release with the compiler's SARIF log written
//       to <log.sarif>. Fails if the build succeeds or writes no log. Which rules failed it is check-results
//       violations' job.

using System.Diagnostics;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: build-violations.cs <log.sarif>");
    return 2;
}

var sarif = Path.GetFullPath(args[0]);
File.Delete(sarif);
var build = new ProcessStartInfo("dotnet") { UseShellExecute = false };
// %2C is an escaped comma, which -p would otherwise read as a separator.
foreach (var argument in new[] { "build", "folio/tests/Violations", "-c", "Release", $"-p:ErrorLog={sarif}%2Cversion=2.1" })
{
    build.ArgumentList.Add(argument);
}

using var dotnet = Process.Start(build)!;
dotnet.WaitForExit();

if (dotnet.ExitCode == 0)
{
    Console.Error.WriteLine("::error::Folio.Violations built cleanly, but every analyzer rule should have failed it.");
    return 1;
}

if (!File.Exists(sarif))
{
    Console.Error.WriteLine($"::error::Folio.Violations failed to build but wrote no SARIF log at {sarif}, so it didn't fail on the analyzers.");
    return 1;
}

Console.WriteLine("Folio.Violations failed to build, as expected.");
return 0;
