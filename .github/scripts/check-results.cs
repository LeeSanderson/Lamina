// Checks a result file written by a CI step: an xUnit.net v2+ XML file (-result-xml) or a compiler SARIF log.
//
//   dotnet run .github/scripts/check-results.cs -- repeat <results.xml> <copies>
//       Fails unless at least one test ran, none failed, and every test that ran is a
//       '[copy k/<copies>]' of its spec (so Lamina:Repeat really expanded the run).
//
//   dotnet run .github/scripts/check-results.cs -- broken <results.xml> <test method> [<evidence dir>]
//       Fails unless exactly that one test ran and failed, and its message holds the
//       last-observed state, the test ID and an alias (Plan.md §10, criterion 2). With an
//       evidence dir (Lamina:Evidence:Path), it also fails unless <dir>/<test id>/ holds
//       the payment provider's journal as a JSON array.
//
//   dotnet run .github/scripts/check-results.cs -- violations <log.sarif>
//       Fails unless the rule IDs of the errors and warnings in the SARIF log (-p:ErrorLog=<log>,version=2.1)
//       are exactly LAM001-LAM004: each analyzer rule failed the Folio.Violations build, and nothing else did
//       (Plan.md §10, phase 2 criterion 3).
//
//   dotnet run .github/scripts/check-results.cs -- channels <results.xml> <channel>[,<channel>...] <spec method>...
//       Fails unless every named spec method ran on every listed channel (its Channel trait) and every copy of it
//       passed: one source file covers each channel (Plan.md §10, phase 2 criterion 1).
//
// Every mode fails when the file holds no matching result, so a check can't pass vacuously.

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

const string Usage = """
    usage: check-results.cs repeat <results.xml> <copies>
           check-results.cs broken <results.xml> <test method> [<evidence dir>]
           check-results.cs violations <log.sarif>
           check-results.cs channels <results.xml> <channel>[,<channel>...] <spec method>...
    """;

return args switch
{
    ["repeat", var path, var copies] => CheckRepeat(path, copies),
    ["broken", var path, var method] => CheckBroken(path, method, evidence: null),
    ["broken", var path, var method, var evidence] => CheckBroken(path, method, evidence),
    ["violations", var path] => CheckViolations(path),
    ["channels", var path, var channels, .. var specs] when specs.Length > 0 => CheckChannels(path, channels.Split(','), specs),
    _ => Fail(Usage),
};

static int CheckChannels(string path, string[] channels, string[] specs)
{
    var ran = TestsThatRan(path);
    var problems = new List<string>();
    var counts = new List<string>();
    foreach (var spec in specs)
    {
        foreach (var channel in channels)
        {
            var copies = ran.Where(t => Method(t) == spec && Trait(t, "Channel") == channel).ToList();
            if (copies.Count == 0)
            {
                problems.Add($"{spec} didn't run on Channel={channel}");
                continue;
            }

            var failed = copies.Count(t => Result(t) != "Pass");
            if (failed > 0)
            {
                problems.Add($"{spec} failed {failed} of {copies.Count} times on Channel={channel}");
            }

            counts.Add($"{spec} on {channel}: {copies.Count}");
        }
    }

    if (problems.Count > 0)
    {
        return Fail($"Each spec should pass on every channel ({string.Join(", ", channels)}), but {string.Join("; ", problems)}.");
    }

    Console.WriteLine($"Every spec passed on every channel ({string.Join("; ", counts)}).");
    return 0;
}

static int CheckRepeat(string path, string copies)
{
    var ran = TestsThatRan(path);
    if (ran.Count == 0)
    {
        return Fail($"No spec ran ({path}).");
    }

    var failed = ran.Where(t => Result(t) != "Pass").Select(Name).ToList();
    if (failed.Count > 0)
    {
        return Fail($"{failed.Count} of {ran.Count} spec copies did not pass, first: {failed[0]}");
    }

    var copy = new Regex($@" \[copy \d+/{Regex.Escape(copies)}\]$");
    var notCopy = ran.Select(Name).FirstOrDefault(name => !copy.IsMatch(name));
    if (notCopy is not null)
    {
        return Fail($"Expected every spec as '[copy k/{copies}]', but '{notCopy}' is not.");
    }

    Console.WriteLine($"{ran.Count} spec copies passed, each spec repeated {copies} times.");
    return 0;
}

static int CheckBroken(string path, string method, string? evidence)
{
    var ran = TestsThatRan(path);
    var names = ran.Select(Name).ToList();
    if (names.Count != 1 || names[0] != method)
    {
        return Fail($"Expected only '{method}' to run, but ran: [{string.Join(", ", names)}]");
    }

    var test = ran[0];
    if (Result(test) != "Fail")
    {
        return Fail($"'{method}' should fail on purpose, but its result was {Result(test)}.");
    }

    var message = test.Element("failure")?.Element("message")?.Value ?? "";
    var footer = Regex.Match(message, @"Test (\w+) on '[^']+' · aliases: (.+)");
    var missing = new List<string>();
    if (!message.Contains("Last observed", StringComparison.Ordinal))
    {
        missing.Add("the last-observed state");
    }

    if (!footer.Success)
    {
        missing.Add("the test ID");
    }
    else if (!Regex.IsMatch(footer.Groups[2].Value, $@"\S+ -> \S+-{Regex.Escape(footer.Groups[1].Value)}\b"))
    {
        missing.Add("an alias");
    }

    if (missing.Count > 0)
    {
        return Fail($"The Broken spec's message lacks {string.Join(", ", missing)}:\n{message}");
    }

    Console.WriteLine($"The Broken spec failed as intended, with the last-observed state, test ID {footer.Groups[1].Value} and its aliases.");
    return evidence is null ? 0 : CheckJournal(evidence, footer.Groups[1].Value);
}

static int CheckJournal(string evidence, string testId)
{
    var journal = Path.Combine(evidence, testId, "payment-provider-journal.json");
    if (!File.Exists(journal))
    {
        return Fail($"The Broken spec carries no payment-provider journal: {journal} doesn't exist.");
    }

    if (JsonNode.Parse(File.ReadAllText(journal)) is not JsonArray requests)
    {
        return Fail($"{journal} isn't a JSON array of requests.");
    }

    Console.WriteLine($"The Broken spec carries its payment-provider journal ({requests.Count} requests).");
    return 0;
}

static int CheckViolations(string path)
{
    string[] expected = ["LAM001", "LAM002", "LAM003", "LAM004"];
    using var log = JsonDocument.Parse(File.ReadAllText(path));
    var reported = log.RootElement.GetProperty("runs").EnumerateArray()
        .SelectMany(run => run.TryGetProperty("results", out var results) ? results.EnumerateArray() : Enumerable.Empty<JsonElement>())
        .Where(result => result.TryGetProperty("level", out var level) && level.GetString() is "error" or "warning")
        .Select(result => result.GetProperty("ruleId").GetString() ?? "")
        .Distinct()
        .Order(StringComparer.Ordinal)
        .ToList();
    if (reported.Count == 0)
    {
        return Fail($"The SARIF log reports no errors or warnings ({path}).");
    }

    if (!reported.SequenceEqual(expected))
    {
        return Fail($"Expected the violations build to report exactly [{string.Join(", ", expected)}], but it reported [{string.Join(", ", reported)}].");
    }

    Console.WriteLine($"Folio.Violations failed the build with exactly {string.Join(", ", expected)}.");
    return 0;
}

static List<XElement> TestsThatRan(string path) =>
    XDocument.Load(path).Descendants("test").Where(t => Result(t) != "NotRun").ToList();

static string Name(XElement test) => (string?)test.Attribute("name") ?? "";

static string Result(XElement test) => (string?)test.Attribute("result") ?? "";

static string Method(XElement test) => (string?)test.Attribute("method") ?? "";

static string? Trait(XElement test, string name) =>
    test.Element("traits")?.Elements("trait").FirstOrDefault(t => (string?)t.Attribute("name") == name)?.Attribute("value")?.Value;

static int Fail(string message)
{
    Console.WriteLine($"::error::{message}");
    return 1;
}
