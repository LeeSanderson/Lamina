namespace Lamina.Dsl;

/// <summary>
/// Pins a DSL to the default channel, so the spec's setup is always fast. Each constructor parameter whose type is a
/// capability gets the default channel's driver, whatever the spec's channel, with no footer note. Other parameters resolve
/// as usual. The run fails at start when a pinned capability has no driver on the default channel.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ArrangementDslAttribute : Attribute;
