using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Du.Identity.Client;

internal record Outcome(int? TokenStatus, string? Error, int? ResourceStatus, bool ReportVerified);

internal static class Worker
{
    private const string Issuer = "https://localhost:7443/";
    private const string Endpoint = Issuer + "connect/token";

    public static int VerifySdk(string[] args, string? actual, string? version)
    {
        if (args is not ["--verify-sdk", { Length: 64 } expected] || !expected.All(char.IsAsciiHexDigitLower))
            return 2;

        return version == "0.1.0-preview.11" && actual == expected ? 0 : 1;
    }

    public static async Task<string?> ReadSecretAsync(Stream input, CancellationToken ct)
    {
        // 多读一字节，只有第 64 字节后立即 EOF 才接受。
        var bytes = new byte[65];
        var count = await input.ReadAtLeastAsync(bytes, bytes.Length, false, ct);
        return count == 64 && bytes.Take(64).All(b => char.IsAsciiHexDigitLower((char)b))
            ? Encoding.ASCII.GetString(bytes, 0, 64)
            : null;
    }

    public static bool IsPrivatePath(string path)
    {
        if (OperatingSystem.IsWindows() || !Path.IsPathFullyQualified(path) ||
            path != Path.GetFullPath(path) || Path.GetDirectoryName(path) is not { } parent)
            return false;

        const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        return Directory.Exists(parent) && File.GetUnixFileMode(parent) == ownerOnly &&
            Directory.ResolveLinkTarget(parent, false) is null &&
            File.Exists(path) && File.ResolveLinkTarget(path, false) is null;
    }

    public static async Task<Outcome> RunAsync(HttpMessageHandler identity, HttpMessageHandler reports,
        string mode, string clientId, string scope, string secret, CancellationToken ct)
    {
        var stage = "discovery_failed";
        using var observer = new TokenObserver(identity);
        int? resourceStatus = null;
        Outcome Fail(string? error) => new(observer.Status, error, resourceStatus, false);

        try
        {
            using var discovery = new HttpClient(identity, false);
            using var metadata = await discovery.GetAsync(Issuer + ".well-known/openid-configuration", ct);
            if (metadata.StatusCode != HttpStatusCode.OK)
                return Fail(stage);

            using var document = JsonDocument.Parse(await metadata.Content.ReadAsByteArrayAsync(ct),
                new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = document.RootElement;
            if (root.GetProperty("issuer").GetString() != Issuer ||
                root.GetProperty("token_endpoint").GetString() != Endpoint)
                return Fail(stage);

            stage = "token_failed";
            var endpoint = new Uri(Endpoint);
            HttpClient CreateClient() => new(observer, false);
            string token;
            if (mode == "basic")
            {
                var sdk = new MachineTokenClient(CreateClient, endpoint, clientId, secret, TimeSpan.Zero);
                token = (await sdk.GetAccessTokenAsync([scope], ct)).Value;
            }
            else
            {
                using var client = CreateClient();
                token = (await MachineTokenClient.RequestWithPostBodyAsync(client, endpoint,
                    clientId, secret, [scope], ct, HttpStatusCode.OK)).Value;
            }

            if (observer.Status != 200)
                return Fail("token_rejected");

            stage = "resource_failed";
            using var api = new HttpClient(reports, false);
            using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/reports/summary");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await api.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            resourceStatus = (int)response.StatusCode;
            if (resourceStatus is 401 or 403)
            {
                using var body = await response.Content.ReadAsStreamAsync(ct);
                return Fail(await body.ReadAsync(new byte[1], ct) == 0 ? null : stage);
            }
            if (resourceStatus != 200)
                return Fail(stage);

            stage = "report_invalid";
            using var report = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct),
                new JsonDocumentOptions { AllowDuplicateProperties = false });
            var data = report.RootElement;
            return data.EnumerateObject().Count() == 2 && data.GetProperty("period").GetString() == "2026-01"
                && data.GetProperty("total").GetInt32() == 42
                ? new Outcome(200, null, 200, true)
                : Fail(stage);
        }
        catch (MachineAuthenticationException ex)
        {
            return Fail(ex.Error is "invalid_client" or "invalid_scope" or "unauthorized_client"
                ? ex.Error : observer.Status is >= 300 ? "token_rejected" : stage);
        }
        catch (Exception)
        {
            // 不转发响应、凭据或异常文本，取消与网络故障均按当前阶段退出。
            return Fail(stage);
        }
    }

    // Basic 接口只返回令牌，需从原始响应区分 200 与其他成功状态。
    private sealed class TokenObserver(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        public int? Status { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            Status = (int)response.StatusCode;
            return response;
        }
    }
}
