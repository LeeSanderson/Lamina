namespace Lamina;

// The SUT endpoints or connection strings a suite uses, checked once the SUT has started so a missing one fails the run,
// not every spec.
internal sealed class RequiredSutNames(string what, Func<ISystemUnderTest, IReadOnlyCollection<string>> known, bool skipWhenNoneListed)
{
    private readonly List<Func<IServiceProvider, string>> _names = [];

    // A provider that lists no endpoint names can't be checked; a missing endpoint then fails on first use.
    internal static RequiredSutNames Endpoints() => new("endpoints", system => system.EndpointNames, skipWhenNoneListed: true);

    // Every provider lists its connection strings, so a SUT that lists none has none.
    internal static RequiredSutNames ConnectionStrings() => new("connection strings", system => system.ConnectionStringNames, skipWhenNoneListed: false);

    internal void Add(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        _names.Add(_ => name);
    }

    internal void Add(Func<IServiceProvider, string> name)
    {
        ArgumentNullException.ThrowIfNull(name);
        _names.Add(name);
    }

    internal void Check(string providerName, ISystemUnderTest system, IServiceProvider services)
    {
        var listed = known(system);
        if (listed.Count == 0 && skipWhenNoneListed)
        {
            return;
        }

        var missing = _names
            .Select(name => name(services))
            .Distinct(StringComparer.Ordinal)
            .Where(name => !listed.Contains(name, StringComparer.Ordinal))
            .ToList();
        if (missing.Count > 0)
        {
            var has = listed.Count > 0 ? string.Join(", ", listed) : "none";
            throw new InvalidOperationException(
                $"The suite needs SUT {what} that SUT provider '{providerName}' doesn't have: {string.Join(", ", missing)}. It has: {has}.");
        }
    }
}
