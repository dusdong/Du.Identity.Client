using System.Net;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Du.Identity.Client.Tests;

[TestClass]
public sealed class MachineTokenClientTests
{
    private static readonly Uri Endpoint = new("https://identity.invalid/connect/token");

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => send(request, ct);
    }

    private static MachineTokenClient Client(Handler handler, TimeProvider? clock = null, string id = "app+1")
        => new(() => new HttpClient(handler, false), Endpoint, id, "test/value", TimeSpan.FromSeconds(10), clock);

    private static HttpResponseMessage Success(int attempt) => new(HttpStatusCode.OK)
    {
        Content = new StringContent($$"""{"access_token":"sample-{{attempt}}","expires_in":"60","refresh_token":"unused"}""")
    };

    [TestMethod]
    public async Task Basic_request_cache_refresh_and_identity_isolation()
    {
        var requests = 0;
        var clock = new Clock();
        using var handler = new Handler(async (request, ct) =>
        {
            Assert.AreEqual(HttpMethod.Post, request.Method);
            Assert.AreEqual(Endpoint, request.RequestUri);
            var auth = request.Headers.Authorization!;
            Assert.AreEqual("Basic", auth.Scheme);
            var encoded = Encoding.UTF8.GetString(Convert.FromBase64String(auth.Parameter!));
            Assert.AreEqual(requests == 2 ? "other:test%2Fvalue" : "app%2B1:test%2Fvalue", encoded);
            Assert.AreEqual("grant_type=client_credentials&scope=a+b", await request.Content!.ReadAsStringAsync(ct));
            return Success(++requests);
        });
        var client = Client(handler, clock);
        var token = await client.GetAccessTokenAsync([" b", "a", "", "a"]);
        Assert.AreEqual(clock.Now.AddSeconds(60), token.ExpiresAt);
        clock.Now = clock.Now.AddSeconds(49);
        Assert.AreSame(token, await client.GetAccessTokenAsync(["a", "b"]));
        clock.Now = clock.Now.AddSeconds(1);
        Assert.AreEqual("sample-2", (await client.GetAccessTokenAsync(["a", "b"])).Value);
        Assert.AreEqual("sample-3", (await Client(handler, clock, "other").GetAccessTokenAsync(["a", "b"])).Value);
        Assert.IsFalse(token.ToString()!.Contains(token.Value));
    }

    [TestMethod]
    public async Task Concurrent_waiter_can_cancel_without_interrupting_request()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        using var handler = new Handler(async (_, ct) =>
        {
            Interlocked.Increment(ref calls);
            entered.TrySetResult();
            await release.Task.WaitAsync(ct);
            return Success(calls);
        });
        var client = Client(handler);
        var first = client.GetAccessTokenAsync(["b", "a"]).AsTask();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var second = client.GetAccessTokenAsync(["a", "b"]).AsTask();
        using var cts = new CancellationTokenSource();
        var cancelled = client.GetAccessTokenAsync(["a", "b"], cts.Token).AsTask();
        cts.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => cancelled);
        release.SetResult();
        Assert.AreSame(await first, await second);
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    [DataRow("null", DisplayName = "Null response")]
    [DataRow("not-json", DisplayName = "Malformed JSON response")]
    [DataRow("[]", DisplayName = "Array response")]
    [DataRow("{}", DisplayName = "Missing access token")]
    [DataRow("""{"access_token":" ","expires_in":60}""", DisplayName = "Whitespace access token")]
    [DataRow("""{"access_token":42,"expires_in":60}""", DisplayName = "Non-string access token")]
    [DataRow("""{"access_token":"diagnostic-marker"}""", DisplayName = "Missing expiry")]
    [DataRow("""{"access_token":"diagnostic-marker","expires_in":true}""", DisplayName = "Non-numeric expiry")]
    [DataRow("""{"access_token":"diagnostic-marker","expires_in":"not-a-number"}""", DisplayName = "Non-numeric expiry string")]
    [DataRow("""{"access_token":"diagnostic-marker","expires_in":0}""", DisplayName = "Zero expiry")]
    [DataRow("""{"access_token":"diagnostic-marker","expires_in":-1}""", DisplayName = "Negative expiry")]
    [DataRow("""{"access_token":"diagnostic-marker","expires_in":1e309}""", DisplayName = "Non-finite expiry")]
    [DataRow("""{"access_token":"diagnostic-marker","expires_in":1e99}""", DisplayName = "Expiry exceeds absolute limit")]
    [DataRow("""{"access_token":"diagnostic-marker\uD800","expires_in":60}""", DisplayName = "Undecodable access token")]
    [DataRow("""{"access_token":"diagnostic-marker","expires_in":"60\uD800"}""", DisplayName = "Undecodable expiry string")]
    public async Task Invalid_response_is_structured_and_does_not_enter_cache(string body)
    {
        int calls = 0;
        using var handler = new Handler((_, _) => Task.FromResult(++calls == 1
            ? new HttpResponseMessage(HttpStatusCode.Accepted) { Content = new StringContent(body) }
            : Success(calls)));
        var client = Client(handler);
        var error = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(
            () => client.GetAccessTokenAsync(["a"]).AsTask());
        Assert.AreEqual(HttpStatusCode.Accepted, error.StatusCode);
        Assert.IsNull(error.Error);
        Assert.IsNull(error.ErrorDescription);
        Assert.IsNull(error.InnerException);
        Assert.DoesNotContain("diagnostic-marker", error.ToString());
        Assert.DoesNotContain("test/value", error.ToString());
        Assert.AreEqual(1, calls);
        Assert.AreEqual("sample-2", (await client.GetAccessTokenAsync(["a"])).Value);
        Assert.AreEqual(2, calls);
    }

    [TestMethod]
    public async Task Client_factory_failure_is_propagated()
    {
        var factoryError = new InvalidOperationException("factory-marker");
        var client = new MachineTokenClient(() => throw factoryError, Endpoint,
            "test-client", "test-secret", TimeSpan.Zero);

        var error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => client.GetAccessTokenAsync(["a"]).AsTask());

        Assert.AreSame(factoryError, error);
    }

    [TestMethod]
    public async Task Rejection_exposes_only_protocol_code()
    {
        using var handler = new Handler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("""{"error":"invalid_client","error_description":"test/value diagnostic-marker"}""")
        }));
        var ex = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(() => Client(handler).GetAccessTokenAsync([]).AsTask());
        Assert.AreEqual(HttpStatusCode.Unauthorized, ex.StatusCode);
        Assert.AreEqual("invalid_client", ex.Error);
        Assert.AreEqual("[REDACTED]", ex.ErrorDescription);
        Assert.IsFalse(ex.ToString().Contains("test/value"));
        Assert.IsFalse(ex.ToString().Contains("diagnostic-marker"));
    }

    [TestMethod]
    public async Task Timeout_and_caller_cancellation_have_distinct_results()
    {
        using var handler = new Handler((_, ct) => Task.FromCanceled<HttpResponseMessage>(new CancellationToken(true)));
        var client = Client(handler);
        var ex = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(() => client.GetAccessTokenAsync([]).AsTask());
        StringAssert.Contains(ex.Message, "超时");
        await Assert.ThrowsAsync<OperationCanceledException>(() => client.GetAccessTokenAsync([], new CancellationToken(true)).AsTask());
    }
}
