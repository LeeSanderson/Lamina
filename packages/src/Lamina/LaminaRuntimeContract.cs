namespace Lamina;

/// <summary>
/// The names the test side shares with a SUT's Lamina runtime, besides the baggage keys in <see cref="LaminaBaggage"/>. The
/// runtime packages keep their own copies, because the SUT never references Lamina.
/// </summary>
public static class LaminaRuntimeContract
{
    /// <summary>
    /// The configuration key of the secret the suite shares with the SUT's runtime and the OIDC issuer's admin API.
    /// </summary>
    public static string SecretSetting => "Lamina:Runtime:Secret";

    /// <summary>
    /// The request header that carries <see cref="SecretSetting"/>'s value.
    /// </summary>
    public static string SecretHeader => "Lamina-Secret";

    /// <summary>
    /// The cookie that carries the test ID on requests with no <c>baggage</c> header, such as a browser's page loads.
    /// </summary>
    public static string TestIdCookie => "lamina-test";
}
