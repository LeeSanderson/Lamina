// Says whether Verify's maintenance-fee exemption needs renewing soon (#49), and can open the
// renewal issue.
//
//   dotnet run .github/scripts/verify-exemption.cs -- <Directory.Build.props> [--today yyyy-MM-dd] [--open-issue]
//
// Reads Verify_SponsorshipExemptionUntil (yyyy-MM, the last covered month) and writes until=,
// expires= (the first day after the covered month), days_left= and due= to $GITHUB_OUTPUT when
// set, and to stdout. due is true from RenewWithinDays before expiry, which gives the monthly
// schedule two runs to raise it. An empty --today means today. With --open-issue and due, opens
// a renewal issue through gh unless one with the same title is already open (gh needs GH_TOKEN).
// Fails if the property is missing or not yyyy-MM, so a broken check is noticed rather than
// staying quiet.

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

const string Property = "Verify_SponsorshipExemptionUntil";
const int RenewWithinDays = 62;
const string Usage = "usage: verify-exemption.cs <Directory.Build.props> [--today yyyy-MM-dd] [--open-issue]";

string? props = null;
string? todayArg = null;
var openIssue = false;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--today" when i + 1 < args.Length:
            todayArg = args[++i];
            break;
        case "--open-issue":
            openIssue = true;
            break;
        case var arg when props is null && !arg.StartsWith("--", StringComparison.Ordinal):
            props = arg;
            break;
        default:
            return Fail(Usage);
    }
}

if (props is null)
{
    return Fail(Usage);
}

var values = XDocument.Load(props).Descendants(Property).Select(e => e.Value.Trim()).ToList();
if (values.Count != 1)
{
    return Fail($"expected one {Property} in {props}, found {values.Count}");
}

var until = values[0];
var match = Regex.Match(until, @"^(\d{4})-(\d{2})$");
if (!match.Success || int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) is < 1 or > 12)
{
    return Fail($"{Property} is '{until}', not yyyy-MM");
}

var expires = new DateOnly(
    int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
    int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
    1).AddMonths(1);
var today = string.IsNullOrEmpty(todayArg)
    ? DateOnly.FromDateTime(DateTime.UtcNow)
    : DateOnly.ParseExact(todayArg, "yyyy-MM-dd", CultureInfo.InvariantCulture);
var daysLeft = expires.DayNumber - today.DayNumber;
var due = daysLeft <= RenewWithinDays;

var expiresText = expires.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
var lines = $"until={until}\nexpires={expiresText}\ndays_left={daysLeft}\ndue={(due ? "true" : "false")}\n";
if (Environment.GetEnvironmentVariable("GITHUB_OUTPUT") is { Length: > 0 } output)
{
    File.AppendAllText(output, lines);
}

Console.Write(lines);
if (daysLeft <= 0)
{
    Console.WriteLine($"::error::Verify's OpenSource exemption ran out on {expiresText}; builds fail with SC021.");
}
else if (due)
{
    Console.WriteLine($"::warning::Verify's OpenSource exemption runs out on {expiresText} ({daysLeft} days).");
}

if (openIssue && due)
{
    return OpenRenewalIssue(until, expiresText);
}

return 0;

static int OpenRenewalIssue(string until, string expires)
{
    var title = $"Renew Verify's OpenSource exemption (covered until {until})";
    var (listed, existing) = Gh("issue", "list", "--state", "open", "--search", $"in:title \"{title}\"", "--json", "number,title",
        "--jq", $"map(select(.title == \"{title}\")) | .[0].number // empty");
    if (listed != 0)
    {
        return Fail("gh issue list failed.");
    }

    if (existing.Trim().Length > 0)
    {
        Console.WriteLine($"Renewal issue #{existing.Trim()} is already open.");
        return 0;
    }

    var body = $"""
        Opened by the `verify-exemption` workflow (#49).

        Lamina claims Verify's `OpenSource` maintenance-fee exemption through `{until}`. From **{expires}**, every build that references Verify fails with SponsorCheck SC021.

        To renew:

        1. Confirm Lamina is still open source and earns no revenue. Voluntary donations and sponsorships don't count as revenue. If that's no longer true, the exemption doesn't apply: sponsor Verify or replace it instead (see #48).
        2. In `Directory.Build.props`, move `Verify_SponsorshipExemptionUntil` on, to no more than 12 months from the month you renew (format `yyyy-MM`).
        3. Build `packages/Lamina.slnx` and check there's no SC021, then push and close this issue.

        This needs the owner: only they can confirm the no-revenue condition.
        """;
    var (created, url) = Gh("issue", "create", "--title", title, "--label", "enhancement,ready-for-human", "--body", body);
    Console.WriteLine(url.Trim());
    return created == 0 ? 0 : Fail("gh issue create failed.");
}

static (int ExitCode, string Stdout) Gh(params string[] arguments)
{
    var start = new ProcessStartInfo("gh") { RedirectStandardOutput = true, UseShellExecute = false };
    foreach (var argument in arguments)
    {
        start.ArgumentList.Add(argument);
    }

    using var gh = Process.Start(start)!;
    var stdout = gh.StandardOutput.ReadToEnd();
    gh.WaitForExit();
    return (gh.ExitCode, stdout);
}

static int Fail(string message)
{
    Console.WriteLine($"::error::{message}");
    return 1;
}
