// Collects the logs a failed acceptance run leaves outside its results folder.
//
//   dotnet run .github/scripts/collect-logs.cs -- containers <dir>
//       Writes `docker ps -a` to <dir>/containers/ps.txt and each container's logs to
//       <dir>/containers/<name>.log.
//
//   dotnet run .github/scripts/collect-logs.cs -- aspire <dir> [<since file>]
//       Copies the Aspire CLI logs (~/.aspire/logs) to <dir>/aspire-cli-logs and DCP's
//       session folders ($TMPDIR/aspire-dcp*) to <dir>/dcp. The AppHost's console shows no
//       resource logs; the CLI log has the resource state changes, and DCP's session folders
//       hold each service's console output (<id>_out, with resource-executable-<id>.log naming
//       the project). Session folders outlive the run, so with <since file> only the folders
//       written after that file are copied.
//
// Collects what it can and always exits 0, so it never hides the failure it runs after.

using System.Diagnostics;

if (args.Length < 2)
{
    Console.WriteLine("::warning::usage: collect-logs.cs containers <dir> | aspire <dir> [<since file>]");
    return 0;
}

try
{
    switch (args[0])
    {
        case "containers":
            CollectContainers(Path.Combine(args[1], "containers"));
            break;
        case "aspire":
            CollectAspire(args[1], args.Length > 2 ? File.GetLastWriteTimeUtc(args[2]) : DateTime.MinValue);
            break;
        default:
            Console.WriteLine($"::warning::collect-logs.cs: unknown mode '{args[0]}'.");
            break;
    }
}
catch (Exception e)
{
    Console.WriteLine($"::warning::Could not collect all {args[0]} logs: {e.Message}");
}

return 0;

static void CollectContainers(string dir)
{
    Directory.CreateDirectory(dir);
    File.WriteAllText(Path.Combine(dir, "ps.txt"), Docker("ps", "-a"));
    foreach (var id in Docker("ps", "-aq").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        var name = Docker("inspect", "--format", "{{.Name}}", id).Trim().TrimStart('/');
        File.WriteAllText(Path.Combine(dir, $"{name}.log"), Docker("logs", id));
    }
}

static void CollectAspire(string dir, DateTime since)
{
    var cliLogs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aspire", "logs");
    if (Directory.Exists(cliLogs))
    {
        CopyDirectory(cliLogs, Path.Combine(dir, "aspire-cli-logs"));
    }

    var dcp = Path.Combine(dir, "dcp");
    Directory.CreateDirectory(dcp);
    foreach (var session in Directory.EnumerateDirectories(Path.GetTempPath(), "aspire-dcp*"))
    {
        if (Directory.GetLastWriteTimeUtc(session) > since)
        {
            CopyDirectory(session, Path.Combine(dcp, Path.GetFileName(session)));
        }
    }
}

static void CopyDirectory(string from, string to)
{
    foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
    {
        var target = Path.Combine(to, Path.GetRelativePath(from, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        try
        {
            File.Copy(file, target, overwrite: true);
        }
        catch (IOException e)
        {
            Console.WriteLine($"::warning::Could not copy {file}: {e.Message}");
        }
    }
}

// Runs docker and returns its stdout and stderr together, as `2>&1` would.
static string Docker(params string[] arguments)
{
    var start = new ProcessStartInfo("docker")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    foreach (var argument in arguments)
    {
        start.ArgumentList.Add(argument);
    }

    using var docker = Process.Start(start)!;
    var stderr = docker.StandardError.ReadToEndAsync();
    var stdout = docker.StandardOutput.ReadToEnd();
    docker.WaitForExit();
    return stdout + stderr.Result;
}
