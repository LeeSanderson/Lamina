namespace Lamina.XunitV3.Tests;

public sealed class ApiChannelRun() : SamplesRun(filters => filters.AddIncludedTraitFilter("Channel", "api"));
