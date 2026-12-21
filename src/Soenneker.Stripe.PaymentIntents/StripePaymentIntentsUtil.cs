using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions;
using Soenneker.Stripe.Client.Abstract;
using Soenneker.Stripe.OpenApiClient.Models;
using Soenneker.Stripe.OpenApiClient.V1.Payment_intents;
using Soenneker.Stripe.PaymentIntents.Abstract;

namespace Soenneker.Stripe.PaymentIntents;

public sealed class StripePaymentIntentsUtil(IStripeClientUtil client) : IStripePaymentIntentsUtil
{
    public async ValueTask<PaymentIntent> Create(string stripeCustomerId, decimal amount, string? idempotencyKey = null,
        IEnumerable<string>? paymentMethodTypes = null, PostPaymentIntentsXWwwFormUrlencodedRequestAutomaticPaymentMethods? automaticPaymentMethods = null, CancellationToken cancellationToken = default)
    {
        var options = new PostPaymentIntentsXWwwFormUrlencodedRequest
        {
            Amount = checked((int)decimal.Round(amount * 100, 0, MidpointRounding.AwayFromZero)),
            Currency = "usd", Customer = stripeCustomerId
        };
        if (paymentMethodTypes != null)
        {
            var allowed = new List<PostPaymentIntentsXWwwFormUrlencodedRequestAllowedPaymentMethodTypesItem?>(
                paymentMethodTypes.TryGetNonEnumeratedCount(out int count) ? count : 0);
            if (paymentMethodTypes is string[] values)
            {
                foreach (string value in values)
                    allowed.Add(ParseMethod(value));
            }
            else
            {
                foreach (string value in paymentMethodTypes)
                    allowed.Add(ParseMethod(value));
            }
            options.AllowedPaymentMethodTypes = allowed;
        }
        else
            options.AutomaticPaymentMethods = automaticPaymentMethods ?? new() { Enabled = true };
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_intents.PostAsync(options, string.IsNullOrWhiteSpace(idempotencyKey) ? null : ConfigureIdempotency(idempotencyKey), cancellationToken)
            ?? throw new InvalidOperationException("Stripe returned an empty payment intent.");
    }

    public async ValueTask<PaymentIntent> Confirm(string id, string returnUrl, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_intents[id].Confirm.PostAsync(new() { ReturnUrl = returnUrl }, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Stripe returned an empty payment intent.");
    }
    public async ValueTask<PaymentIntent> Get(string id, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_intents[id].GetAsync(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Stripe returned an empty intent.");
    }

    public async ValueTask<PaymentIntent> Update(string id, Dictionary<string, string> metadata, CancellationToken cancellationToken = default)
    {
        var options = new PostPaymentIntentsIntentXWwwFormUrlencodedRequest();
        ArgumentNullException.ThrowIfNull(metadata, "source");
        var fields = new PostPaymentIntentsIntentXWwwFormUrlencodedRequestMetadataAnyOf1();
        var data = fields.AdditionalData;
        if (data is Dictionary<string, object> dictionary)
            dictionary.EnsureCapacity(metadata.Count);
        foreach (var pair in metadata)
            data.Add(pair.Key, pair.Value);
        options.Metadata = new() { PostPaymentIntentsIntentXWwwFormUrlencodedRequestMetadataAnyOf1 = fields };
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_intents[id].PostAsync(options, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Stripe returned an empty intent.");
    }

    public async ValueTask<IEnumerable<PaymentIntent>> List(string customerId, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        List<PaymentIntent>? result = null;
        var endpoint = api.V1.Payment_intents;
        string? cursor = null;
        Action<RequestConfiguration<Payment_intentsRequestBuilder.Payment_intentsRequestBuilderGetQueryParameters>> configurePage = c =>
        {
            c.QueryParameters.Customer = customerId;
            c.QueryParameters.Limit = 100;
            c.QueryParameters.StartingAfter = cursor;
        };

        do
        {
            var page = await endpoint.GetAsync(configurePage, cancellationToken);
            if (page?.Data is not { Count: > 0 }) break;
            if (result == null) result = page.Data;
            else result.AddRange(page.Data);
            cursor = page.HasMore == true ? page.Data[^1].Id : null;
        } while (cursor != null);
        return result ?? [];
    }
    public async ValueTask<PaymentIntent> Cancel(string id, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_intents[id].Cancel.PostAsync(new(), cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Stripe returned an empty intent.");
    }
    public async ValueTask<PaymentIntent> Capture(string id, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_intents[id].Capture.PostAsync(new(), cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Stripe returned an empty intent.");
    }

    private static PostPaymentIntentsXWwwFormUrlencodedRequestAllowedPaymentMethodTypesItem? ParseMethod(string value) =>
        Microsoft.Kiota.Abstractions.Helpers.EnumHelpers.GetEnumValue<PostPaymentIntentsXWwwFormUrlencodedRequestAllowedPaymentMethodTypesItem>(value);

    private static Action<RequestConfiguration<DefaultQueryParameters>> ConfigureIdempotency(string key) =>
        config => config.Headers.Add("Idempotency-Key", key);

    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
