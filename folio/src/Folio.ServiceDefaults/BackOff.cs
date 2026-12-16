using Microsoft.Extensions.Configuration;

namespace Folio.ServiceDefaults;

public sealed record BackOff(TimeSpan First, TimeSpan Max)
{
    private const double Growth = 2;

    public TimeSpan After(int attempts)
    {
        var grown = First.TotalMilliseconds * Math.Pow(Growth, attempts - 1);
        return grown >= Max.TotalMilliseconds ? Max : TimeSpan.FromMilliseconds(grown);
    }

    public static BackOff From(IConfiguration section, TimeSpan defaultFirst, TimeSpan defaultMax) =>
        new(
            section.GetValue<TimeSpan?>("FirstBackOff") ?? defaultFirst,
            section.GetValue<TimeSpan?>("MaxBackOff") ?? defaultMax);
}
