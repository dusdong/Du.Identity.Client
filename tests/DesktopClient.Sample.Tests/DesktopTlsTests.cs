using System.IO.Pipes;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Du.Identity.Client.Desktop;

public sealed class DesktopTlsTests
{
    [Theory]
    [InlineData("2030-02-28T12:30:00.1234567")]
    [InlineData("2030-02-28")]
    [InlineData("12:30:00Z")]
    [InlineData("2030-02-28T12:30:00+01")]
    [InlineData("2030-02-28T12:30:00+0100")]
    [InlineData("2030-02-28T12:30:00+14:01")]
    [InlineData("2030-02-30T12:30:00Z")]
    public void ApprovalMustNotInferExpiryFromLocalTimeZone(string value)
    {
        var json = JsonSerializer.Serialize(new { ExpiresAt = value });
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DesktopApproval>(json));
    }

    [Theory]
    [InlineData("2030-02-28T12:30:00.1234567Z", 0)]
    [InlineData("2030-02-28T18:00:00.1234567+05:30", 330)]
    [InlineData("2030-02-28T04:30:00.1234567-08:00", -480)]
    public void ExplicitExpiryRetainsInstantAndOffset(string value, int offsetMinutes)
    {
        var json = JsonSerializer.Serialize(new { ExpiresAt = value });
        var approval = JsonSerializer.Deserialize<DesktopApproval>(json)!;
        Assert.Equal(new DateTimeOffset(2030, 2, 28, 12, 30, 0, TimeSpan.Zero).AddTicks(1234567), approval.ExpiresAt);
        Assert.Equal(TimeSpan.FromMinutes(offsetMinutes), approval.ExpiresAt.Offset);
    }

    [Fact]
    public void HandlerIsDisposedExactlyOnceEvenWhenConstructionFails()
    {
        var valid = new Probe();
        using (DesktopTls.CreateClient(Fixture.Options, new DesktopLoopbackBrowser(), valid))
            Assert.Equal(0, valid.Disposals);
        Assert.Equal(1, valid.Disposals);

        var invalid = new Probe();
        var rejected = new DesktopOidcOptions
        {
            Issuer = Fixture.Options.Issuer, ClientId = Fixture.Options.ClientId, Scope = Fixture.Options.Scope,
            AuthorizeEndpoint = Fixture.Options.AuthorizeEndpoint, TokenEndpoint = Fixture.Options.TokenEndpoint,
            RevocationEndpoint = Fixture.Options.TokenEndpoint, EndSessionEndpoint = Fixture.Options.EndSessionEndpoint,
            RedirectUri = Fixture.Options.RedirectUri, PostLogoutRedirectUri = Fixture.Options.PostLogoutRedirectUri,
        };
        Assert.Throws<DesktopOidcException>(() => DesktopTls.CreateClient(rejected, new DesktopLoopbackBrowser(), invalid));
        Assert.Equal(1, invalid.Disposals);
    }

    private sealed class Probe : HttpMessageHandler
    {
        internal int Disposals;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            throw new InvalidOperationException();
        protected override void Dispose(bool disposing)
        {
            if (disposing) Disposals++;
            base.Dispose(disposing);
        }
    }

    [Fact]
    public void OnlyReadEndsAreConsumedAndClosedOnBothOutcomes()
    {
        if (!OperatingSystem.IsMacOS()) return;
        using var file = File.OpenRead(typeof(DesktopTlsTests).Assembly.Location);
        Assert.False(DesktopTls.IsReadPipe(file.SafeFileHandle.DangerousGetHandle().ToInt32()));
        using var key = RSA.Create(2048);
        var data = Certificate(key);
        using var leaf = Read(data);
        Assert.False(leaf.HasPrivateKey);
        Assert.Equal(data, leaf.RawData);
        Assert.Throws<InvalidDataException>(() => Read(data, new string('0', 64)));
        foreach (var fault in new[] { "missing-ca", "ca", "usage", "name", "expired" })
            Assert.Throws<InvalidDataException>(() => Read(Certificate(key, fault)));
        data[^1] ^= 1;
        Assert.Throws<InvalidDataException>(() => Read(data));
    }

    [Fact]
    public async Task DedicatedTransportDoesNotUseSystemRootsOrConnectToAnotherPort()
    {
        if (!OperatingSystem.IsMacOS()) return;
        using var key = RSA.Create(2048);
        using var leaf = Read(Certificate(key));
        using var allowed = new TcpListener(IPAddress.Loopback, 0);
        using var other = new TcpListener(IPAddress.Loopback, 0);
        allowed.Start();
        other.Start();
        var port = ((IPEndPoint)allowed.LocalEndpoint).Port;
        var wrong = ((IPEndPoint)other.LocalEndpoint).Port;
        using var transport = DesktopTls.Transport(leaf, port, DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.False(transport.UseCookies);
        Assert.False(transport.UseProxy);
        Assert.False(transport.AllowAutoRedirect);
        Assert.Equal(TimeSpan.Zero, transport.PooledConnectionLifetime);
        Assert.False(transport.SslOptions.AllowTlsResume);
        Assert.False(transport.SslOptions.AllowRenegotiation);
        Assert.Null(transport.SslOptions.RemoteCertificateValidationCallback);
        var policy = transport.SslOptions.CertificateChainPolicy;
        Assert.NotNull(policy);
        Assert.True(policy.DisableCertificateDownloads);
        Assert.Equal(X509ChainTrustMode.CustomRootTrust, policy.TrustMode);
        Assert.Same(leaf, Assert.Single(policy.CustomTrustStore.Cast<X509Certificate2>()));
        using var client = new HttpClient(transport, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(3) };
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync($"https://localhost:{wrong}/"));
        using var expired = new HttpClient(DesktopTls.Transport(leaf, port, DateTimeOffset.UtcNow.AddSeconds(-1)))
        { Timeout = TimeSpan.FromSeconds(3) };
        await Assert.ThrowsAsync<HttpRequestException>(() => expired.GetAsync($"https://localhost:{port}/"));
        Assert.False(allowed.Pending());
        Assert.False(other.Pending());
    }

    private static X509Certificate2 Read(byte[] data, string? digest = null)
    {
        int fd;
        using (var pipe = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.Inheritable))
        {
            Assert.False(DesktopTls.IsReadPipe(pipe.SafePipeHandle.DangerousGetHandle().ToInt32()));
            pipe.Write(data);
            // 模拟父进程传给子进程的独立描述符，读端由 DesktopTls 接管。
            fd = dup(pipe.ClientSafePipeHandle.DangerousGetHandle().ToInt32());
            Assert.True(fd >= 3);
        }
        try { return DesktopTls.ReadLeaf(fd.ToString(), digest ?? Convert.ToHexStringLower(SHA256.HashData(data))); }
        finally { Assert.False(DesktopTls.IsReadPipe(fd)); }
    }

    [DllImport("libSystem.dylib")]
    private static extern int dup(int fd);

    private static byte[] Certificate(RSA key, string fault = "")
    {
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName(fault == "name" ? "wrong.invalid" : "localhost");
        request.CertificateExtensions.Add(names.Build());
        if (fault != "missing-ca")
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(fault == "ca", false, 0, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            new OidCollection { new(fault == "usage" ? "1.3.6.1.5.5.7.3.2" : "1.3.6.1.5.5.7.3.1") }, true));
        var now = DateTimeOffset.UtcNow;
        using var leaf = request.Create(request.SubjectName,
            X509SignatureGenerator.CreateForRSA(key, RSASignaturePadding.Pkcs1),
            now.AddHours(-2), now.AddHours(fault == "expired" ? -1 : 1), RandomNumberGenerator.GetBytes(16));
        return leaf.RawData;
    }
}
