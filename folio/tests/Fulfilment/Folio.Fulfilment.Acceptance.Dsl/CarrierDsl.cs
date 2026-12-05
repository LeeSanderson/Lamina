using System.Diagnostics.CodeAnalysis;
using Lamina.Dsl;
using Shouldly;

namespace Folio.Fulfilment.Acceptance.Dsl;

[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class CarrierDsl(CarrierStub stub) : LaminaDsl
{
    private const int Created = 201;
    private const int ServiceUnavailable = 503;

    public Task IsUnavailableFor(string customer, int attempts) => stub.IsUnavailableFor(Email(customer), attempts);

    public Task CollectsShipment(string customer) => stub.CollectsShipment(Email(customer));

    // Counts attempts and doesn't time them. Each must carry the spec's test ID, which the booking only has if Fulfilment carried
    // the context through its queue.
    public Task ConfirmBookingAttempts(string customer, int attempts)
    {
        var email = Email(customer);
        int?[] expected = [.. Enumerable.Repeat<int?>(ServiceUnavailable, attempts - 1), Created];
        return Eventually.Until(
            () => stub.BookingAttempts(email),
            seen => seen.ShouldSatisfyAllConditions(
                () => seen.Select(a => a.Status).ShouldBe(expected),
                () => seen.ShouldAllBe(a => a.CarriesTheSpecsTestId, "every booking should carry the spec's test ID as baggage")),
            TimeSpan.FromSeconds(10),
            $"the carrier should have had {attempts} booking attempts for {customer}: {attempts - 1} answered {ServiceUnavailable}, then one booked");
    }

    private string Email(string customer) => CustomerEmail.For(Alias(customer));
}
