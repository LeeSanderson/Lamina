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
//   dotnet run .github/scripts/check-results.cs -- broken-web <results.xml> <spec method> <copies>
//       Fails unless only that spec ran, as <copies> copies, and every copy failed carrying, among the attachments
//       embedded in the report (not the loose evidence files), a Playwright trace, a screenshot, the page's URL and a
//       non-empty payment-provider journal that holds its own test ID and no other copy's (Plan.md §10, phase 2
//       criterion 2).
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
           check-results.cs broken-web <results.xml> <spec method> <copies>
    """;

return args switch
{
    ["repeat", var path, var copies] => CheckRepeat(path, copies),
    ["broken", var path, var method] => CheckBroken(path, method, evidence: null),
    ["broken", var path, var method, var evidence] => CheckBroken(path, method, evidence),
    ["violations", var path] => CheckViolations(path),
    ["channels", var path, var channels, .. var specs] when specs.Length > 0 => CheckChannels(path, channels.Split(','), specs),
    ["broken-web", var path, var method, var copies] when int.TryParse(copies, out var count) && count > 1 =>
        CheckBrokenWeb(path, method, count),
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

static int CheckBrokenWeb(string path, string method, int copies)
{
    var ran = TestsThatRan(path);
    var others = ran.Where(t => Method(t) != method).Select(Name).ToList();
    if (others.Count > 0)
    {
        return Fail($"Expected only '{method}' to run, but these ran too: [{string.Join(", ", others)}]");
    }

    if (ran.Count != copies)
    {
        return Fail($"Expected {copies} copies of '{method}' to run, but {ran.Count} ran ({path}).");
    }

    var passed = ran.Where(t => Result(t) != "Fail").Select(Name).ToList();
    if (passed.Count > 0)
    {
        return Fail($"Every copy of '{method}' should fail on purpose, but these didn't: [{string.Join(", ", passed)}]");
    }

    var testIds = ran.ToDictionary(Name, t => FooterTestId(t.Element("failure")?.Element("message")?.Value ?? ""));
    var unnamed = testIds.Where(pair => pair.Value is null).Select(pair => pair.Key).ToList();
    if (unnamed.Count > 0)
    {
        return Fail($"These copies' failure messages name no test ID: [{string.Join(", ", unnamed)}]");
    }

    var problems = new List<string>();
    foreach (var test in ran)
    {
        var testId = testIds[Name(test)]!;
        var attachments = Attachments(test);
        var missing = new List<string>();
        if (!attachments.Any(a => IsFile(a, "trace-", ".zip") && a.Bytes.AsSpan().StartsWith("PK"u8)))
        {
            missing.Add("a Playwright trace (trace-<user>.zip)");
        }

        if (!attachments.Any(a => IsFile(a, "screenshot-", ".png") && a.Bytes.AsSpan().StartsWith((byte[])[0x89, 0x50, 0x4E, 0x47])))
        {
            missing.Add("a screenshot (screenshot-<user>.png)");
        }

        if (!attachments.Any(a => IsFile(a, "url-", "") && a.Text.StartsWith("http", StringComparison.Ordinal)))
        {
            missing.Add("the page's URL (url-<user>)");
        }

        var journal = attachments.FirstOrDefault(a => a.Name == "payment-provider-journal.json");
        missing.AddRange(JournalProblems(journal, testId, testIds.Values.OfType<string>()));
        if (missing.Count > 0)
        {
            problems.Add($"{Name(test)} (test {testId}) lacks {string.Join(", ", missing)}; it carries [{string.Join(", ", attachments.Select(a => a.Name))}]");
        }
    }

    if (problems.Count > 0)
    {
        return Fail($"Every failing web copy should carry its own evidence, but:\n{string.Join("\n", problems)}");
    }

    Console.WriteLine($"All {copies} copies of the Broken web spec failed, each carrying a trace, a screenshot, a URL and a payment-provider journal that holds only its own test ID ({string.Join(", ", testIds.Values)}).");
    return 0;
}

static bool IsFile(Attachment attachment, string prefix, string suffix) =>
    attachment.Name.StartsWith(prefix, StringComparison.Ordinal) && attachment.Name.EndsWith(suffix, StringComparison.Ordinal);

static List<string> JournalProblems(Attachment? journal, string testId, IEnumerable<string> allTestIds)
{
    if (journal is null)
    {
        return ["a payment-provider journal (payment-provider-journal.json)"];
    }

    if (JsonNode.Parse(journal.Text) is not JsonArray { Count: > 0 })
    {
        return ["a non-empty payment-provider journal (it's empty or not a JSON array of requests)"];
    }

    var problems = new List<string>();
    if (!MentionsTestId(journal.Text, testId))
    {
        problems.Add("its own test ID in the payment-provider journal");
    }

    var strangers = allTestIds.Where(other => other != testId && MentionsTestId(journal.Text, other)).ToList();
    if (strangers.Count > 0)
    {
        problems.Add($"a journal free of other copies' test IDs (it holds {string.Join(", ", strangers)})");
    }

    return problems;
}

// A test ID is six lower-case letters and digits, so look for it standing alone, not inside a longer token such as a GUID.
static bool MentionsTestId(string text, string testId) =>
    Regex.IsMatch(text, $"(?<![a-z0-9]){Regex.Escape(testId)}(?![a-z0-9])");

static string? FooterTestId(string message)
{
    var footer = Regex.Match(message, @"Test (\w+) on '[^']+' · aliases: ");
    return footer.Success ? footer.Groups[1].Value : null;
}

// xUnit v3 embeds each attachment in the -result-xml report: a file as base64 with its media type, text as it is.
static List<Attachment> Attachments(XElement test) =>
    test.Element("attachments")?.Elements("attachment").Select(attachment =>
    {
        var name = (string?)attachment.Attribute("name") ?? "";
        var bytes = attachment.Attribute("media-type") is null
            ? System.Text.Encoding.UTF8.GetBytes(attachment.Value)
            : Convert.FromBase64String(attachment.Value);
        return new Attachment(name, bytes);
    }).ToList() ?? [];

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

sealed record Attachment(string Name, byte[] Bytes)
{
    public string Text => System.Text.Encoding.UTF8.GetString(Bytes);
}
