using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Folio.Payments.Tests;

public sealed class ProviderWebhookTests
{
    private readonly string _database = Guid.NewGuid().ToString();

    [Fact]
    public async Task AConfirmationThatRacesTheRetryWorkerRecordingPendingStillConfirms()
    {
        var payment = await ALostPaymentAsync();
        await using var db = Db(new BeforeTheFirstSave(() => SettleAsync(payment.Id, p =>
        {
            p.Status = PaymentStatus.Pending;
            p.ProviderPaymentId = "pay_8f2k";
        })));

        var confirmed = await ProviderWebhookEndpoints.ConfirmAsync(db, payment.Reference, "pay_8f2k", TestContext.Current.CancellationToken);

        confirmed.ShouldNotBeNull().Status.ShouldBe(PaymentStatus.Confirmed);
        var stored = await ReadAsync(payment.Id);
        stored.Status.ShouldBe(PaymentStatus.Confirmed);
        stored.ProviderPaymentId.ShouldBe("pay_8f2k");
    }

    [Fact]
    public async Task AConfirmationThatRacesAnotherDeliveryOfTheSameWebhookSucceeds()
    {
        var payment = await ALostPaymentAsync();
        await using var db = Db(new BeforeTheFirstSave(() => SettleAsync(payment.Id, p => p.Confirm("pay_8f2k"))));

        var confirmed = await ProviderWebhookEndpoints.ConfirmAsync(db, payment.Reference, "pay_8f2k", TestContext.Current.CancellationToken);

        confirmed.ShouldNotBeNull().Status.ShouldBe(PaymentStatus.Confirmed);
        (await ReadAsync(payment.Id)).Status.ShouldBe(PaymentStatus.Confirmed);
    }

    [Fact]
    public async Task AConfirmationThatRacesADeclineLeavesThePaymentDeclined()
    {
        var payment = await ALostPaymentAsync();
        await using var db = Db(new BeforeTheFirstSave(() => SettleAsync(payment.Id, p => p.Status = PaymentStatus.Declined)));

        var confirmed = await ProviderWebhookEndpoints.ConfirmAsync(db, payment.Reference, "pay_8f2k", TestContext.Current.CancellationToken);

        confirmed.ShouldNotBeNull().Status.ShouldBe(PaymentStatus.Declined);
        (await ReadAsync(payment.Id)).Status.ShouldBe(PaymentStatus.Declined);
    }

    [Fact]
    public async Task AnUnknownReferenceConfirmsNothing()
    {
        await using var db = Db();

        (await ProviderWebhookEndpoints.ConfirmAsync(db, "folio-unknown", "pay_8f2k", TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    private PaymentsDbContext Db(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<PaymentsDbContext>().UseInMemoryDatabase(_database).AddInterceptors(interceptors).Options);

    private async Task<Payment> ALostPaymentAsync()
    {
        var id = Guid.CreateVersion7();
        var payment = new Payment
        {
            Id = id,
            OrderId = Guid.NewGuid(),
            Reference = $"folio-{id:N}",
            IdempotencyKey = Guid.NewGuid(),
            Amount = 25.99m,
            CardToken = "visa-k3f9",
            Status = PaymentStatus.AwaitingSubmission,
            CreatedAt = new DateTimeOffset(2026, 11, 23, 9, 0, 0, TimeSpan.Zero),
            Attempts = 1,
        };
        await using var db = Db();
        db.Payments.Add(payment);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return payment;
    }

    private async Task SettleAsync(Guid id, Action<Payment> settle)
    {
        await using var db = Db();
        settle(await db.Payments.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<Payment> ReadAsync(Guid id)
    {
        await using var db = Db();
        return await db.Payments.AsNoTracking().SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken);
    }

    // Something else settles the payment after the webhook read it but before its save lands.
    private sealed class BeforeTheFirstSave(Func<Task> interleave) : SaveChangesInterceptor
    {
        private int _saves;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _saves) == 1)
            {
                await interleave();
            }

            return result;
        }
    }
}
