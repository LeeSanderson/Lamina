using System.Collections.Concurrent;
using System.Reflection;
using Xunit.Runner.Common;
using Xunit.SimpleRunner;

namespace Lamina.XunitV3.Tests;

public class SamplesRun : IAsyncLifetime
{
    private readonly ConcurrentBag<SampleResult> _results = [];
    private readonly ConcurrentQueue<string> _diagnostics = [];
    private readonly Action<XunitFilters> _filter;

    public SamplesRun()
        : this(_ => { })
    {
    }

    protected SamplesRun(Action<XunitFilters> filter) => _filter = filter;

    public IReadOnlyCollection<SampleResult> Results => _results;

    public IReadOnlyCollection<string> Diagnostics => _diagnostics;

    protected static string SamplesAssembly =>
        Path.GetFullPath(typeof(SamplesRun).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "SamplesAssembly").Value!);

    public SampleResult Single(string typeName, string methodName) =>
        _results.Single(r => r.TypeName.EndsWith($".{typeName}", StringComparison.Ordinal) && r.MethodName == methodName);

    public IReadOnlyList<SampleResult> All(string typeName) =>
        [.. _results.Where(r => r.TypeName.EndsWith($".{typeName}", StringComparison.Ordinal))];

    public async ValueTask InitializeAsync()
    {
        var options = new AssemblyRunnerOptions(PrepareAssembly())
        {
            OnTestPassed = test => _results.Add(new(test.TypeName ?? "", test.MethodName ?? "", test.TestDisplayName, Passed: true, test.Output, FailureMessage: null, test.Traits, test.Attachments)),
            OnTestFailed = test => _results.Add(new(test.TypeName ?? "", test.MethodName ?? "", test.TestDisplayName, Passed: false, test.Output, test.Exception.Message, test.Traits, test.Attachments)),
            OnDiagnosticMessage = message => _diagnostics.Enqueue(message.Message),
        };
        _filter(options.Filters);
        await using var runner = new AssemblyRunner(options);
        await runner.Run();
    }

    public virtual ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    protected virtual string PrepareAssembly() => SamplesAssembly;

    protected static void DeleteCopy(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException error)
        {
            TestContext.Current.SendDiagnosticMessage($"Left {folder} for the OS to clean: {error.Message}");
        }
    }

    protected static string CopySamples(string folder, string settingsJson)
    {
        var source = Path.GetDirectoryName(SamplesAssembly)!;
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(folder, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }

        File.WriteAllText(Path.Combine(folder, "appsettings.local.json"), settingsJson);
        return Path.Combine(folder, Path.GetFileName(SamplesAssembly));
    }
}
