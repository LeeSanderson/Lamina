namespace Folio.Web;

internal sealed class UserSession
{
    private const string StaffRole = "staff";

    internal event EventHandler? Changed;

    internal bool IsKnown { get; private set; }

    internal SignedInUser? User { get; private set; }

    internal bool IsSignedOut => IsKnown && User is null;

    internal bool IsStaff => User?.Roles.Contains(StaffRole, StringComparer.Ordinal) == true;

    internal void SignedIn(SignedInUser user) => Set(user);

    internal void SignedOut() => Set(user: null);

    private void Set(SignedInUser? user)
    {
        IsKnown = true;
        User = user;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

internal sealed record SignedInUser(string Name, IReadOnlyList<string> Roles);
