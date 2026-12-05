using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Stubs.Oidc;

/// <summary>
/// A <see cref="LaminaStub"/> over the admin API of <c>Lamina.Stubs.Oidc.Issuer</c>, a minimal OpenID Connect issuer. A
/// spec pre-arranges a sign-in with <c>WillSignIn</c>; the issuer then approves at once any <c>/authorize</c>
/// request whose baggage carries this spec's test ID and that user (<c>lamina.user</c>), with no login page. The admin
/// API needs <c>Lamina:Runtime:Secret</c> in the suite's configuration.
/// </summary>
public abstract class OidcStub : LaminaStub
{
    private const string SecretSetting = "Lamina:Runtime:Secret";
    private const string SecretHeader = "Lamina-Secret";

    private string? _secret;

    /// <summary>
    /// Arranges the next sign-ins of <paramref name="alias"/> in this spec. The id token carries <c>sub</c> and <c>name</c>
    /// (the alias), <c>email</c> (<c>&lt;alias&gt;@folio.test</c>) and one <c>role</c> claim per role;
    /// <paramref name="claims"/> overrides or adds to these. The alias must be an aliased name, so the arrangement can
    /// only match this spec, and it is removed when the spec ends.
    /// </summary>
    [SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "Named by Plan.md §6.5, like WireMock stubs' WillDecline.")]
    public Task WillSignIn(string alias, IEnumerable<string> roles, IReadOnlyDictionary<string, string> claims)
    {
        ArgumentException.ThrowIfNullOrEmpty(alias);
        ArgumentNullException.ThrowIfNull(roles);
        ArgumentNullException.ThrowIfNull(claims);
        RequireKeyedToSpec($"the sign-in of '{alias}'", alias);
        return ArrangeAsync(alias, [.. roles], claims);
    }

    /// <summary>
    /// Arranges the next sign-ins of <paramref name="alias"/> in this spec, with the default claims and one <c>role</c>
    /// claim per role.
    /// </summary>
    [SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "Named by Plan.md §6.5, like WireMock stubs' WillDecline.")]
    public Task WillSignIn(string alias, IEnumerable<string> roles) =>
        WillSignIn(alias, roles, new Dictionary<string, string>(StringComparer.Ordinal));

    private async Task ArrangeAsync(string alias, string[] roles, IReadOnlyDictionary<string, string> claims)
    {
        TrackRule(alias);
        using var request = Admin(HttpMethod.Put, $"sign-ins/{Uri.EscapeDataString(TestId)}/{Uri.EscapeDataString(alias)}");
        request.Content = JsonContent.Create(new { roles, claims });
        await SendAsync(request, $"arrange the sign-in of '{alias}'").ConfigureAwait(false);
    }

    /// <summary>
    /// Attaches the issuer's record of this spec's <c>/authorize</c> and <c>/token</c> attempts, with their outcomes, as
    /// <c>&lt;resource&gt;-journal.json</c>.
    /// </summary>
    protected override async Task CollectAsync(IEvidenceSink sink)
    {
        using var request = Admin(HttpMethod.Get, $"journal/{Uri.EscapeDataString(TestId)}");
        var journal = JsonNode.Parse(await SendAsync(request, "read the journal").ConfigureAwait(false));
        using var buffer = new MemoryStream();
        await using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
        {
            (journal ?? new JsonArray()).WriteTo(writer);
        }

        sink.AddFile($"{Resource}-journal.json", buffer.ToArray(), "application/json");
    }

    protected override async Task DeleteRulesAsync(IReadOnlyList<string> ids)
    {
        using var request = Admin(HttpMethod.Delete, $"sign-ins/{Uri.EscapeDataString(TestId)}");
        await SendAsync(request, "remove this spec's sign-ins").ConfigureAwait(false);
    }

    // Read on first use and kept: the sign-ins are removed while the spec's services are being disposed.
    private HttpRequestMessage Admin(HttpMethod method, string path)
    {
        _secret ??= Scope.Services.GetRequiredService<IConfiguration>()[SecretSetting];
        if (string.IsNullOrEmpty(_secret))
        {
            throw new InvalidOperationException(
                $"{GetType().Name} needs {SecretSetting} in the suite's configuration: the OIDC issuer's admin API takes it as the {SecretHeader} header.");
        }

        return new HttpRequestMessage(method, new Uri(Endpoint, $"_lamina/oidc/{path}")) { Headers = { { SecretHeader, _secret } } };
    }

    private async Task<string> SendAsync(HttpRequestMessage request, string what)
    {
        using var response = await Http.SendAsync(request).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return response.IsSuccessStatusCode
            ? body
            : throw new InvalidOperationException($"The OIDC issuer refused to {what} ({response.StatusCode:D}): {body}");
    }
}
