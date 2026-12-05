namespace Lamina.Playwright.IntegrationTests;

// The trace test watches the temp folder for Playwright's artifacts, so no other test may launch a browser alongside it.
[CollectionDefinition]
public sealed class BrowserCollection;
