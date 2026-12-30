using System.Net;
using System.Reflection;
using System.Security.Authentication;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Du.Identity.Client.Tests;

[TestClass]
public sealed class WorkerTests
{
    private const string Discovery = """
        {"issuer":"https://localhost:7443/","token_endpoint":"https://localhost:7443/connect/token"}
        """;
    private const string Token = """{"access_token":"synthetic","expires_in":300}""";
    private const string Report = """{"period":"2026-01","total":42}""";

    private sealed class Stub(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> send)
        : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(send(request, ct));
        }
    }

    private static HttpResponseMessage Reply(int status, string body) =>
        new((HttpStatusCode)status) { Content = new StringContent(body) };

    private static Task<Outcome> Run(Stub id, Stub api, string mode = "basic", CancellationToken ct = default) =>
        Worker.RunAsync(id, api, mode, "sample-reports-reader", "reports.read", new string('a', 64), ct);

    [TestMethod]
    [DataRow("issuer")]
    [DataRow("endpoint")]
    [DataRow("tls")]
    [DataRow("redirect")]
    [DataRow("cancel")]
    public async Task DiscoveryFailureStopsBeforeExchange(string cause)
    {
        using var source = new CancellationTokenSource();
        using var id = new Stub((_, ct) =>
        {
            if (cause == "cancel")
            {
                source.Cancel();
                ct.ThrowIfCancellationRequested();
            }
            return cause switch
            {
                "tls" => throw new HttpRequestException("synthetic", new AuthenticationException()),
                "redirect" => Reply(302, Discovery),
                "issuer" => Reply(200, Discovery.Replace("7443/\"", "7444/\"")),
                _ => Reply(200, Discovery.Replace("connect/token", "other"))
            };
        });
        using var api = new Stub((_, _) => Reply(200, Report));
        var result = await Run(id, api, ct: source.Token);
        Assert.AreEqual(new Outcome(null, "discovery_failed", null, false), result);
        var request = id.Requests.Single();
        Assert.AreEqual("https://localhost:7443/.well-known/openid-configuration", request.RequestUri!.AbsoluteUri);
        Assert.IsNull(request.Headers.Authorization);
        Assert.IsNull(request.Content);
        Assert.IsEmpty(api.Requests);
    }

    [TestMethod]
    [DataRow(401, "invalid_client", "invalid_client")]
    [DataRow(400, "invalid_scope", "invalid_scope")]
    [DataRow(400, "synthetic", "token_rejected")]
    [DataRow(201, "", "token_rejected")]
    public async Task RejectionDoesNotExposeDetailsOrCallResource(int status, string code, string expected)
    {
        using var id = new Stub((r, _) => r.Method == HttpMethod.Get ? Reply(200, Discovery)
            : Reply(status, status == 201 ? Token : JsonSerializer.Serialize(new { error = code, error_description = "synthetic" })));
        using var api = new Stub((_, _) => Reply(200, Report));
        var result = await Run(id, api);
        Assert.AreEqual(new Outcome(status, expected, null, false), result);
        Assert.IsFalse(JsonSerializer.Serialize(result).Contains("synthetic"));
        Assert.IsEmpty(api.Requests);
    }

    [TestMethod]
    [DataRow("basic", 200, Report, true)]
    [DataRow("post-body", 200, Report, true)]
    [DataRow("basic", 401, "", false)]
    [DataRow("post-body", 403, "", false)]
    [DataRow("basic", 200, """{"period":"2026-01","total":41}""", false)]
    public async Task OnlyExpectedReportSucceeds(string mode, int status, string body, bool success)
    {
        string? form = null;
        using var id = new Stub((r, _) =>
        {
            if (r.Method == HttpMethod.Get)
                return Reply(200, Discovery);
            form = r.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return Reply(200, Token);
        });
        using var api = new Stub((_, _) => Reply(status, body));
        var result = await Run(id, api, mode);
        Assert.AreEqual(new Outcome(200, !success && status == 200 ? "report_invalid" : null, status, success), result);
        Assert.HasCount(2, id.Requests);
        var exchange = id.Requests[1];
        Assert.AreEqual("https://localhost:7443/connect/token", exchange.RequestUri!.AbsoluteUri);
        Assert.AreEqual(mode == "basic" ? "Basic" : null, exchange.Headers.Authorization?.Scheme);
        Assert.AreEqual(mode == "post-body", form!.Contains("client_secret="));
        var request = api.Requests.Single();
        Assert.AreEqual(HttpMethod.Get, request.Method);
        Assert.AreEqual("http://localhost/reports/summary", request.RequestUri!.AbsoluteUri);
        Assert.AreEqual("Bearer synthetic", request.Headers.Authorization!.ToString());
    }

    [TestMethod]
    [DataRow(401)]
    [DataRow(403)]
    public async Task DeniedReportWithBodyIsAResourceFailure(int status)
    {
        using var id = new Stub((r, _) => Reply(200, r.Method == HttpMethod.Get ? Discovery : Token));
        using var api = new Stub((_, _) => Reply(status, Report));
        var result = await Run(id, api);
        Assert.AreEqual(new Outcome(200, "resource_failed", status, false), result);
        Assert.IsFalse(JsonSerializer.Serialize(result).Contains("2026-01"));
    }

    [TestMethod]
    public async Task SecretRequiresExactLowercaseHexThenEof()
    {
        var valid = new string('f', 64);
        foreach (var text in new[] { valid, valid[..63], valid + "0", valid + "\n", valid.ToUpperInvariant(), valid[..63] + "g" })
        {
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text));
            var result = await Worker.ReadSecretAsync(stream, CancellationToken.None);
            Assert.AreEqual(text == valid, result == valid);
            if (text != valid)
                Assert.IsNull(result);
        }
    }

    [TestMethod]
    public void LocalSocketRequiresPrivateDirectory()
    {
        if (OperatingSystem.IsWindows())
            return;

        var dir = Directory.CreateTempSubdirectory("uds");
        try
        {
            var path = Path.Combine(dir.FullName, "s");
            using var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.Unix,
                System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Unspecified);
            socket.Bind(new System.Net.Sockets.UnixDomainSocketEndPoint(path));
            Assert.IsTrue(Worker.IsPrivatePath(path));
            Assert.IsFalse(Worker.IsPrivatePath(Path.Combine(dir.FullName, ".", "s")));
            File.CreateSymbolicLink(path + "link", path);
            Assert.IsFalse(Worker.IsPrivatePath(path + "link"));
            dir.UnixFileMode |= UnixFileMode.GroupRead;
            Assert.IsFalse(Worker.IsPrivatePath(path));
        }
        finally
        {
            dir.Delete(true);
        }
    }

    private static string SdkVersion => typeof(MachineTokenClient).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    [TestMethod]
    public void BothSamplesAndPackageReadmeMatchLoadedSdk()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "delivery");
        var package = File.ReadAllText(Path.Combine(root, "README.md"));
        Assert.StartsWith($"# Du.Identity.Client {SdkVersion}\n", package.ReplaceLineEndings("\n"));
        Assert.Contains($"Du.Identity.Client [{SdkVersion}]", package);
        Assert.Contains("Sample.Orders", package);
        Assert.Contains("Sample.Worker", package);
        foreach (var sample in new[] { "MachineClient", "Sample.Worker" })
        {
            var project = XDocument.Load(Path.Combine(root, sample, sample + ".csproj"));
            var reference = project.Descendants("PackageReference").Single();
            Assert.AreEqual("Du.Identity.Client", (string?)reference.Attribute("Include"));
            Assert.AreEqual($"[{SdkVersion}]", (string?)reference.Attribute("Version"));
            Assert.IsFalse(project.Descendants("ProjectReference").Any());
            var readme = File.ReadAllText(Path.Combine(root, sample, "README.md"));
            Assert.AreEqual($"# {sample} {SdkVersion}", readme.Split('\n')[0].TrimEnd());
            Assert.Contains($"Du.Identity.Client [{SdkVersion}]", readme);
        }
    }

    [TestMethod]
    public void OfflineCheckRequiresSameVersionAndExactDigest()
    {
        var version = SdkVersion;
        string[] args = ["--verify-sdk", new string('a', 64)];
        Assert.AreEqual(0, Worker.VerifySdk(args, args[1], version));
        Assert.AreEqual(1, Worker.VerifySdk(args, args[1], version + "-mismatch"));
        Assert.AreEqual(1, Worker.VerifySdk(args, args[1], null));
        Assert.AreEqual(1, Worker.VerifySdk(args, new string('b', 64), version));
        Assert.AreEqual(1, Worker.VerifySdk(args, null, null));
        Assert.AreEqual(2, Worker.VerifySdk([args[0]], args[1], version));
        Assert.AreEqual(2, Worker.VerifySdk([.. args, "extra"], args[1], version));
        foreach (var bad in new[] { args[1].ToUpperInvariant(), args[1][..63], args[1] + "0", new string('z', 64) })
            Assert.AreEqual(2, Worker.VerifySdk([args[0], bad], bad, version));
    }
}
