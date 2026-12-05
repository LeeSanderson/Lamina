namespace Folio.Violations;

public static class Lam004WallClock
{
    public static DateTimeOffset OrderPlacedAt() => DateTimeOffset.UtcNow;
}
