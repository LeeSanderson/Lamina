using Microsoft.Extensions.Configuration;

namespace Folio.AppHost;

// The deployable units the AppHost starts, from the Units setting next to Profile: '--Units commerce,edge'. With no Units, every
// unit starts. A unit brings what it needs: Edge's Web BFF calls Commerce's services, so Edge starts Commerce too.
internal sealed class FolioUnits
{
    internal const string Commerce = "commerce";
    internal const string Edge = "edge";
    internal const string Fulfilment = "fulfilment";
    internal const string Notifications = "notifications";

    private static readonly string[] All = [Commerce, Edge, Fulfilment, Notifications];

    private readonly HashSet<string> _units;

    private FolioUnits(IEnumerable<string> units) => _units = new HashSet<string>(units, StringComparer.OrdinalIgnoreCase);

    // Commerce publishes OrderCompleted, Fulfilment consumes it and publishes ShipmentCollected, and Notifications consumes that.
    internal bool NeedKafka => Has(Commerce) || Has(Fulfilment) || Has(Notifications);

    internal static FolioUnits From(IConfiguration configuration)
    {
        var setting = configuration["Units"];
        if (string.IsNullOrWhiteSpace(setting))
        {
            return new FolioUnits(All);
        }

        var named = setting.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var unknown = named.Where(unit => !All.Contains(unit, StringComparer.OrdinalIgnoreCase)).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidOperationException(
                $"The Folio AppHost has no unit named {string.Join(", ", unknown.Select(unit => $"'{unit}'"))}. The units are {string.Join(", ", All)}; " +
                "pass them as '--Units commerce,edge', or leave Units out to start every unit.");
        }

        if (named.Contains(Edge, StringComparer.OrdinalIgnoreCase))
        {
            named.Add(Commerce);
        }

        return new FolioUnits(named);
    }

    internal bool Has(string unit) => _units.Contains(unit);
}
