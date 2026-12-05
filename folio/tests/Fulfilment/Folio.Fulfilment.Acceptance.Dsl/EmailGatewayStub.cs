using System.Diagnostics.CodeAnalysis;
using Lamina;
using Lamina.Stubs.WireMock;

namespace Folio.Fulfilment.Acceptance.Dsl;

// Notifications sends an email with POST /messages {to, template, data}; journal queries key on the aliased recipient email. By
// default the gateway takes every message: 202.
[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "Domain verbs, like the other stubs.")]
public sealed class EmailGatewayStub : WireMockStub
{
    private const string MessagesPath = "/messages";
    private const string BaggageHeader = "baggage";
    private const int Accepted = 202;

    private static readonly Guid TakeAnyMessageId = new("f0110000-0000-4000-8000-00000000e001");

    protected override string Resource => "email-gateway";

    public async Task<IReadOnlyList<SentEmail>> EmailsTo(string recipientEmail) =>
        [.. (await Journal(Message(recipientEmail))).Select(e => new SentEmail(
            e.Status,
            e.Body?["template"]?.GetValue<string>(),
            e.Body?["data"]?["orderId"]?.GetValue<string>(),
            e.Body?["data"]?["trackingReference"]?.GetValue<string>(),
            string.Equals(LaminaBaggage.TestId(e.Header(BaggageHeader)), TestId, StringComparison.Ordinal)))];

    protected override Task InstallDefaults() => Default(TakeAnyMessageId, Post(MessagesPath), new StubResponse(Accepted));

    private static StubRequest Message(string recipientEmail) => Post(MessagesPath).WithBodyField("to", recipientEmail);
}
