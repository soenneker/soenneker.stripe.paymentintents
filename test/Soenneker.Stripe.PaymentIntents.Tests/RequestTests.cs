using System;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Stripe.PaymentIntents.Tests;

public sealed class RequestTests
{
    [Test]
    public async Task Only_populated_idempotency_keys_are_sent(CancellationToken cancellationToken)
    {
        using var client = new RecordingStripeClient();
        using var util = new StripePaymentIntentsUtil(client);
        foreach (string? key in new string?[] { null, " ", "retry" })
        {
            await util.Create("customer", 12.34m, key, new[] { "card" }, cancellationToken: cancellationToken);
            if (client.Key != (string.IsNullOrWhiteSpace(key) ? null : key))
                throw new InvalidOperationException("Unexpected idempotency header.");
        }
    }
}
