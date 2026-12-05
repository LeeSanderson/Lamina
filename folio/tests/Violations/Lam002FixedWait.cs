namespace Folio.Violations;

public static class Lam002FixedWait
{
    public static Task WaitForTheOrderAsync(CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
}