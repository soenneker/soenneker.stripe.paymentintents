using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Stripe.Client.Abstract;
using Soenneker.Stripe.OpenApiClient;

namespace Soenneker.Stripe.PaymentIntents.Tests;

internal sealed class RecordingStripeClient : HttpMessageHandler, IStripeClientUtil
{
    private readonly HttpClient _http;
    private readonly HttpClientRequestAdapter _adapter;
    private readonly StripeOpenApiClient _client;

    internal string? Key { get; private set; }
    internal int Requests { get; private set; }
    internal int Lookups { get; private set; }

    internal RecordingStripeClient()
    {
        _http = new HttpClient(this, disposeHandler: false);
        _adapter = new HttpClientRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: _http) { BaseUrl = "https://example.invalid" };
        _client = new StripeOpenApiClient(_adapter);
    }

    public ValueTask<StripeOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        Lookups++;
        return new(_client);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests++;
        Key = request.Headers.TryGetValues("Idempotency-Key", out var values) ? string.Join(",", values) : null;
        string response = request.Method == HttpMethod.Get
            ? """{"data":[{"id":"id1"}],"has_more":false}"""
            : """{"id":"created"}""";

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(response, Encoding.UTF8, "application/json")
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _adapter.Dispose();
            _http.Dispose();
        }

        base.Dispose(disposing);
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
