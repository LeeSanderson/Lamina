// Runs an xUnit v3 test project through its own runner (dotnet run), not dotnet test: under
// Microsoft.Testing.Platform, dotnet test drops xUnit diagnostic messages, which carry Lamina's
// run-start line (provider, endpoints, time to ready) and teardown line.
//
//   dotnet run .github/scripts/run-xunit.cs -- <project> <name> [--expect-failure] [runner args...]
//
// Writes to $TEST_RESULTS: <name>.trx and <name>.xml (results), <name>.log (the runner's
// output, also shown on the console) and <name>.host.log (everything logged through
// Microsoft.Extensions.Logging, including the Aspire resource logs Sut.Aspire forwards).
// The logs go to stderr so they can't interleave with the runner's lines; under
// Lamina:Repeat=50 they run to hundreds of thousands of lines. Services an Aspire AppHost
// starts inherit the setting too, so their resource log lines are forwarded at error level
// ("fail:"); the level says which stream a line came from, not that anything failed.
//
// If the runner prints nothing for 10 minutes (RUN_XUNIT_IDLE_MINUTES), the script treats the run
// as hung: it kills the runner's process tree and fails, keeping the logs written so far. Its
// long-running notices (-longRunning) don't count as output.
//
// Exits with the runner's exit code, and on failure prints the last 200 lines of the host log.
// With --expect-failure the run must fail: it exits 0 when the runner failed and 1 when it
// passed. Expects the project to be built in Release already.

using System.Diagnostics;

if (args.Length < 2)
{
    Console.WriteLine("::error::usage: run-xunit.cs <project> <name> [--expect-failure] [runner args...]");
    return 2;
}

var project = args[0];
var name = args[1];
var expectFailure = args.Length > 2 && args[2] == "--expect-failure";
var runnerArgs = args.Skip(expectFailure ? 3 : 2);

var results = Environment.GetEnvironmentVariable("TEST_RESULTS");
if (string.IsNullOrEmpty(results))
{
    Console.WriteLine("::error::TEST_RESULTS must name the results directory.");
    return 2;
}

Directory.CreateDirectory(results);
var hostLogPath = Path.Combine(results, $"{name}.host.log");

var start = new ProcessStartInfo("dotnet")
{
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    UseShellExecute = false,
};
foreach (var arg in new[] { "run", "--project", project, "-c", "Release", "--no-build", "--", "-noColor",
             "-result-trx", Path.Combine(results, $"{name}.trx"), "-result-xml", Path.Combine(results, $"{name}.xml") }
             .Concat(runnerArgs))
{
    start.ArgumentList.Add(arg);
}

start.Environment["Logging__Console__LogToStandardErrorThreshold"] = "Trace";

var idleLimit = TimeSpan.FromMinutes(int.TryParse(Environment.GetEnvironmentVariable("RUN_XUNIT_IDLE_MINUTES"), out var minutes) ? minutes : 10);
var lastOutput = Stopwatch.StartNew();
var hung = false;

int status;
using (var log = new StreamWriter(Path.Combine(results, $"{name}.log")))
using (var hostLog = new StreamWriter(hostLogPath))
using (var runner = Process.Start(start)!)
{
    var stdout = Task.Run(() => Pump(runner.StandardOutput, line =>
    {
        // The runner repeats its long-running notices while a test is stuck, so they don't count as progress.
        if (!line.Contains("[Long Running Test]", StringComparison.Ordinal))
        {
            lock (lastOutput)
            {
                lastOutput.Restart();
            }
        }

        Console.WriteLine(line);
        log.WriteLine(line);
    }));
    var stderr = Task.Run(() => Pump(runner.StandardError, hostLog.WriteLine));
    var pumps = Task.WhenAll(stdout, stderr);
    while (await Task.WhenAny(pumps, Task.Delay(TimeSpan.FromSeconds(15))) != pumps)
    {
        TimeSpan idle;
        lock (lastOutput)
        {
            idle = lastOutput.Elapsed;
        }

        if (idle >= idleLimit)
        {
            hung = true;
            Console.WriteLine($"::error::{name}: the runner printed nothing for {idle.TotalMinutes:0} minutes, so it is treated as hung and killed.");
            runner.Kill(entireProcessTree: true);
            break;
        }
    }

    await runner.WaitForExitAsync();
    await Task.WhenAny(pumps, Task.Delay(TimeSpan.FromSeconds(30)));
    status = hung ? 1 : runner.ExitCode;
}

if (expectFailure && !hung)
{
    if (status == 0)
    {
        Console.WriteLine($"::error::{name} passed, but it must fail.");
        return 1;
    }

    Console.WriteLine($"{name} failed, as expected (runner exit code {status}).");
    return 0;
}

if (status != 0)
{
    Console.WriteLine($"::group::Last 200 lines of {name}.host.log");
    foreach (var line in Tail(hostLogPath, 200))
    {
        Console.WriteLine(line);
    }

    Console.WriteLine("::endgroup::");
}

return status;

static async Task Pump(StreamReader reader, Action<string> write)
{
    while (await reader.ReadLineAsync() is { } line)
    {
        write(line);
    }
}

static IEnumerable<string> Tail(string path, int count)
{
    var last = new Queue<string>(count);
    foreach (var line in File.ReadLines(path))
    {
        if (last.Count == count)
        {
            last.Dequeue();
        }

        last.Enqueue(line);
    }

    return last;
}
