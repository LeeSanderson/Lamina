namespace Lamina.Runtime;

/// <summary>
/// The test context of the work in progress: the test ID of the spec that caused it, carried in W3C baggage.
/// </summary>
public static class LaminaTestContext
{
    /// <summary>
    /// The baggage key whose value is the spec's test ID.
    /// </summary>
    public static string TestIdKey => TestContextStores.TestIdKey;

    /// <summary>
    /// Captures the current test context, to restore it on the far side of a hop the platform doesn't propagate, such as an
    /// in-process queue or a stored row. The snapshot is empty when the runtime is disabled or there's no context.
    /// </summary>
    public static TestContextSnapshot Capture() =>
        LaminaRuntimeState.IsEnabled ? TestContextSnapshot.ForTestId(TestContextStores.CurrentTestId()) : TestContextSnapshot.Empty;
}
