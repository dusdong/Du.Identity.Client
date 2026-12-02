using System.Net;
using System.Net.Http.Headers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Du.Identity.Client.Tests;

[TestClass]
public sealed class PostBodyTokenTests
{
    private static readonly Uri Endpoint = new("https://identity.invalid/connect/token");
    private const string DiagnosticMarker = "synthetic-diagnostic-marker";

    [TestMethod]
    public async Task Post_body_encodes_credentials_preserves_scope_order_and_uses_new_secret_each_time()
    {
        var requests = 0;
        using var handler = new Handler(async (request, cancellationToken) =>
        {
            Assert.AreEqual(HttpMethod.Post, request.Method);
            Assert.AreEqual(Endpoint, request.RequestUri);
            Assert.IsFalse(request.Headers.Contains("Authorization"));
            Assert.AreEqual("application/json", request.Headers.Accept.Single().MediaType);
            Assert.AreEqual("application/x-www-form-urlencoded", request.Content!.Headers.ContentType!.MediaType);
            var body = await request.Content.ReadAsStringAsync(cancellationToken);
            var expectedSecret = requests == 0 ? "first%26secret%3D%3F" : "rotated%2Fsecret%3A";
            Assert.IsTrue(body ==
                $"grant_type=client_credentials&client_id=app%2B%E7%A7%9F%E6%88%B7&client_secret={expectedSecret}&scope=z%3Awrite+a%2Bread+z%3Awrite",
                "表单字节必须保留配置顺序，并对每个字段编码一次。");
            return Response($$"""{"access_token":"sample-{{++requests}}","expires_in":60}""");
        });
        using var client = new HttpClient(handler);

        var first = await MachineTokenClient.RequestWithPostBodyAsync(
            client, Endpoint, "app+租户", "first&secret=?", ["z:write", "a+read", "z:write"]);
        var second = await MachineTokenClient.RequestWithPostBodyAsync(
            client, Endpoint, "app+租户", "rotated/secret:", ["z:write", "a+read", "z:write"]);
        var third = await MachineTokenClient.RequestWithPostBodyAsync(
            client, Endpoint, "app+租户", "rotated/secret:", ["z:write", "a+read", "z:write"]);

        Assert.AreEqual(3, requests);
        Assert.AreEqual("sample-1", first.Value);
        Assert.AreEqual("sample-2", second.Value);
        Assert.AreEqual("sample-3", third.Value);
        Assert.AreEqual(60, third.ExpiresInSeconds);
        Assert.IsFalse(third.ToString()!.Contains(third.Value, StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("", null, DisplayName = "缺失 expires_in")]
    [DataRow(",\"expires_in\":0", 0, DisplayName = "零秒")]
    [DataRow(",\"expires_in\":-15", -15, DisplayName = "负数秒")]
    [DataRow(",\"expires_in\":2147483647", int.MaxValue, DisplayName = "最大整数秒")]
    public async Task Post_body_returns_original_token_and_optional_integer_seconds(string expiry, int? expected)
    {
        using var client = new HttpClient(new Handler((_, _) =>
            Task.FromResult(Response($$"""{"access_token":" token-bytes ","token_type":"Bearer","refresh_token":"ignored"{{expiry}}}"""))));

        var token = await RequestAsync(client);

        Assert.AreEqual(expected, token.ExpiresInSeconds);
        Assert.AreEqual(" token-bytes ", token.Value);
    }

    [TestMethod]
    [DataRow("{", DisplayName = "无效 JSON")]
    [DataRow("null", DisplayName = "非对象")]
    [DataRow("{}", DisplayName = "缺失 access_token")]
    [DataRow("{\"access_token\":null}", DisplayName = "空值 access_token")]
    [DataRow("{\"access_token\":123}", DisplayName = "非字符串 access_token")]
    [DataRow("{\"access_token\":\" \"}", DisplayName = "空白 access_token")]
    [DataRow("{\"access_token\":\"synthetic-diagnostic-marker\\uD800\"}", DisplayName = "无效 Unicode access_token")]
    [DataRow("{\"access_token\":\"synthetic-diagnostic-marker\",\"expires_in\":null}", DisplayName = "空值 expires_in")]
    [DataRow("{\"access_token\":\"synthetic-diagnostic-marker\",\"expires_in\":\"30\"}", DisplayName = "字符串 expires_in")]
    [DataRow("{\"access_token\":\"synthetic-diagnostic-marker\",\"expires_in\":30.5}", DisplayName = "小数 expires_in")]
    [DataRow("{\"access_token\":\"synthetic-diagnostic-marker\",\"expires_in\":2147483648}", DisplayName = "越界 expires_in")]
    public async Task Post_body_rejects_invalid_success_response_without_leaking_payload(string body)
    {
        using var client = new HttpClient(new Handler((_, _) => Task.FromResult(Response(body))));

        var error = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(() => RequestAsync(client));

        Assert.AreEqual(HttpStatusCode.OK, error.StatusCode);
        AssertRedacted(error);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Unauthorized)]
    [DataRow(HttpStatusCode.TemporaryRedirect)]
    public async Task Post_body_rejects_status_without_reading_error_body(HttpStatusCode statusCode)
    {
        var body = new UnreadableContent();
        using var client = new HttpClient(new Handler((_, _) =>
            Task.FromResult(new HttpResponseMessage(statusCode) { Content = body })));

        var error = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(() => RequestAsync(client));

        Assert.AreEqual(statusCode, error.StatusCode);
        Assert.IsNull(error.Error);
        Assert.IsNull(error.ErrorDescription);
        Assert.IsFalse(body.Read);
        Assert.IsTrue(body.Disposed);
        AssertRedacted(error);
    }

    [TestMethod]
    public async Task Post_body_network_error_is_redacted_and_next_request_can_succeed()
    {
        var attempts = 0;
        using var client = new HttpClient(new Handler((_, _) => ++attempts == 1
            ? Task.FromException<HttpResponseMessage>(new HttpRequestException(DiagnosticMarker))
            : Task.FromResult(Response("""{"access_token":"sample"}"""))));

        var error = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(() => RequestAsync(client));

        Assert.IsNull(error.StatusCode);
        Assert.Contains("网络请求失败", error.Message);
        AssertRedacted(error);
        Assert.AreEqual("sample", (await RequestAsync(client)).Value);
        Assert.AreEqual(2, attempts);
    }

    [TestMethod]
    public async Task Post_body_response_stream_failure_is_redacted()
    {
        using var client = new HttpClient(new Handler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new UnreadableContent() })));

        var error = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(() => RequestAsync(client));

        Assert.Contains("网络请求失败", error.Message);
        AssertRedacted(error);
    }

    [TestMethod]
    public async Task Post_body_timeout_is_redacted()
    {
        using var client = new HttpClient(new Handler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException();
        }))
        {
            Timeout = TimeSpan.FromMilliseconds(100)
        };

        var error = await Assert.ThrowsExactlyAsync<MachineAuthenticationException>(
            () => RequestAsync(client).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.IsNull(error.StatusCode);
        Assert.Contains("请求超时", error.Message);
        AssertRedacted(error);
    }

    [TestMethod]
    public async Task Post_body_preserves_caller_cancellation_without_handler_details()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var client = new HttpClient(new Handler(async (_, cancellationToken) =>
        {
            started.SetResult();
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw new OperationCanceledException(DiagnosticMarker, cancellationToken);
            }
            throw new InvalidOperationException();
        }));
        using var cancellation = new CancellationTokenSource();
        var request = RequestAsync(client, cancellation.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellation.Cancel();

        var error = await Assert.ThrowsAsync<OperationCanceledException>(
            () => request.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.AreEqual(cancellation.Token, error.CancellationToken);
        AssertRedacted(error);
    }

    [TestMethod]
    public async Task Post_body_rejects_default_authorization_before_sending()
    {
        using var client = new HttpClient(new Handler((_, _) => throw new AssertFailedException("不应发送请求。")));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", DiagnosticMarker);

        var error = await Assert.ThrowsExactlyAsync<ArgumentException>(() => RequestAsync(client));

        Assert.AreEqual("httpClient", error.ParamName);
        AssertRedacted(error);
    }

    [TestMethod]
    public async Task Post_body_requires_https_before_sending()
    {
        using var client = new HttpClient(new Handler((_, _) => throw new AssertFailedException("不应发送请求。")));

        var error = await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => MachineTokenClient.RequestWithPostBodyAsync(
                client, new Uri("http://identity.invalid/connect/token"), "example", DiagnosticMarker, []));

        Assert.AreEqual("endpoint", error.ParamName);
        AssertRedacted(error);
    }

    private static Task<MachineTokenResponse> RequestAsync(HttpClient client, CancellationToken cancellationToken = default) =>
        MachineTokenClient.RequestWithPostBodyAsync(client, Endpoint, "example", DiagnosticMarker, [], cancellationToken);

    private static HttpResponseMessage Response(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static void AssertRedacted(Exception exception)
    {
        Assert.IsNull(exception.InnerException);
        Assert.DoesNotContain(DiagnosticMarker, exception.ToString());
    }

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }

    private sealed class UnreadableContent : HttpContent
    {
        public bool Read { get; private set; }
        public bool Disposed { get; private set; }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            Read = true;
            throw new IOException(DiagnosticMarker);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }

        protected override void Dispose(bool disposing)
        {
            Disposed |= disposing;
            base.Dispose(disposing);
        }
    }
}
