namespace Folio.Commerce.Acceptance.Drivers;

// Who the spec's actor drivers act as: the user who last signed in through IShoppingDriver. Each user keeps their own
// cookie-jar session, and the catalogue driver (arrangement) tracks its user apart from this.
internal sealed class ApiSession
{
    private string? _user;

    internal string User => _user ?? throw new InvalidOperationException(
        "No one is signed in to the Web BFF. Sign in as a customer or staff member before acting.");

    internal void ActAs(string user) => _user = user;
}
