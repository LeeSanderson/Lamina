// Stops the AppHost a CI step started in the background, as Ctrl+C would, so Aspire stops its resources too.
//
//   dotnet run .github/scripts/stop-apphost.cs -- <pid>
//       Sends SIGINT to <pid> and waits up to 60 s for it to exit.
//
// Always exits 0: it runs after the specs whatever their outcome, and a stuck AppHost dies with the runner anyway.

using System.Diagnostics;

var patience = TimeSpan.FromSeconds(60);

if (args.Length != 1 || !int.TryParse(args[0], out var pid))
{
    Console.WriteLine("::warning::usage: stop-apphost.cs <pid>");
    return 0;
}

Process apphost;
try
{
    apphost = Process.GetProcessById(pid);
}
catch (ArgumentException)
{
    Console.WriteLine($"The AppHost (pid {pid}) has already exited.");
    return 0;
}

using (apphost)
{
    using var interrupt = Process.Start(new ProcessStartInfo("kill") { ArgumentList = { "-INT", pid.ToString(System.Globalization.CultureInfo.InvariantCulture) }, UseShellExecute = false })!;
    interrupt.WaitForExit();
    if (apphost.WaitForExit(patience))
    {
        Console.WriteLine($"The AppHost (pid {pid}) stopped.");
    }
    else
    {
        Console.WriteLine($"::warning::The AppHost (pid {pid}) was still running {patience.TotalSeconds:0} s after SIGINT.");
    }
}

return 0;
