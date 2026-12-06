using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Folio.Fulfilment.Tests;

// The database refuses the first n saves that record a carrier's answer on a shipment, as a dropped connection would.
internal sealed class FailingRecordings(int failures) : SaveChangesInterceptor
{
    private int _remaining = failures;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (RecordsAnAnswer(eventData.Context) && Interlocked.Decrement(ref _remaining) >= 0)
        {
            throw new DbUpdateException("The connection to the database was lost.");
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static bool RecordsAnAnswer(DbContext? context) =>
        context?.ChangeTracker.Entries<Shipment>().Any(entry => entry.State == EntityState.Modified) == true;
}
