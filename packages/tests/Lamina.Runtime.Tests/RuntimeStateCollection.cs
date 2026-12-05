namespace Lamina.Runtime.Tests;

// The runtime's state is per process, as it is in a SUT, so tests that touch it share one collection and never run in parallel.
[CollectionDefinition]
public sealed class RuntimeStateCollection;
