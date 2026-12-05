namespace Folio.Commerce.Acceptance.Drivers;

// Who the spec's api drivers act as: the user who last signed in. Each user keeps their own cookie-jar session.
internal sealed class ApiSession
{
    private string? _user;

    internal string User => _user ?? throw new InvalidOperationException(
        "No one is signed in to the Web BFF. Sign in as a customer or staff member before acting.");

    internal void ActAs(string user) => _user = user;
}
