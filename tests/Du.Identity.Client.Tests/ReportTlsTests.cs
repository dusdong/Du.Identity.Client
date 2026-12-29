using System.IO.Pipes;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Du.Identity.Client.Tests;

[TestClass]
public sealed class ReportTlsTests
{
    private static byte[] Certificate(RSA key, string variant = "")
    {
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName(variant == "name" ? "other.invalid" : "localhost");
        request.CertificateExtensions.Add(names.Build());
        if (variant != "constraints")
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(variant == "ca", false, 0, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            new OidCollection { new(variant == "usage" ? "1.3.6.1.5.5.7.3.2" : "1.3.6.1.5.5.7.3.1") }, true));

        // 只生成公开证书，不绑定或持久化私钥。
        var now = DateTimeOffset.UtcNow;
        using var leaf = request.Create(request.SubjectName, X509SignatureGenerator.CreateForRSA(key, RSASignaturePadding.Pkcs1),
            now.AddHours(-2), now.AddHours(variant == "expired" ? -1 : 1), RandomNumberGenerator.GetBytes(16));
        return leaf.RawData;
    }

    private static string Digest(byte[] der) => Convert.ToHexStringLower(SHA256.HashData(der));

    [TestMethod]
    public void OnlyAnonymousPipeReadEndsAreAcceptedOnMac()
    {
        if (!OperatingSystem.IsMacOS())
            return;

        using var pipe = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.Inheritable);
        Assert.IsTrue(ReportTls.IsReadPipe(pipe.ClientSafePipeHandle.DangerousGetHandle().ToInt32()));
        Assert.IsFalse(ReportTls.IsReadPipe(pipe.SafePipeHandle.DangerousGetHandle().ToInt32()));
        using var file = File.OpenRead(typeof(ReportTlsTests).Assembly.Location);
        Assert.IsFalse(ReportTls.IsReadPipe(file.SafeFileHandle.DangerousGetHandle().ToInt32()));
    }

    [TestMethod]
    public void OnlyAnApprovedSelfSignedServerLeafIsAccepted()
    {
        using var key = RSA.Create(2048);
        var data = Certificate(key);
        var digest = Digest(data);
        using var leaf = ReportTls.Decode(data, digest);
        Assert.IsFalse(leaf.HasPrivateKey);
        Assert.Throws<InvalidDataException>(() => ReportTls.Decode(data, new string('A', 64)));
        Assert.Throws<InvalidDataException>(() => ReportTls.Decode(data, new string('0', 64)));
        foreach (var variant in new[] { "name", "ca", "constraints", "usage", "expired" })
        {
            var other = Certificate(key, variant);
            Assert.Throws<InvalidDataException>(() => ReportTls.Decode(other, Digest(other)));
        }
        data[^1] ^= 1;
        Assert.Throws<InvalidDataException>(() => ReportTls.Decode(data, Digest(data)));
        foreach (var invalid in new[] { Array.Empty<byte>(), new byte[16385] })
            Assert.Throws<InvalidDataException>(() => ReportTls.Decode(invalid, Digest(invalid)));
    }

    [TestMethod]
    public void EveryConnectionRequiresTheExactApprovedLeafAndStandardTls()
    {
        using var key = RSA.Create(2048);
        using var different = RSA.Create(2048);
        var data = Certificate(key);
        using var leaf = ReportTls.Decode(data, Digest(data));
        using var sameKey = X509CertificateLoader.LoadCertificate(Certificate(key));
        using var otherKey = X509CertificateLoader.LoadCertificate(Certificate(different));
        ReportTls.VerifyPeer(leaf, leaf);
        Assert.Throws<AuthenticationException>(() => ReportTls.VerifyPeer(leaf, sameKey));
        Assert.Throws<AuthenticationException>(() => ReportTls.VerifyPeer(leaf, otherKey));

        using var handler = ReportTls.Transport(leaf);
        Assert.IsFalse(handler.AllowAutoRedirect);
        Assert.IsFalse(handler.UseProxy);
        Assert.AreEqual(TimeSpan.Zero, handler.PooledConnectionLifetime);
        Assert.IsNotNull(handler.ConnectCallback);
        Assert.IsNotNull(handler.PlaintextStreamFilter);
        Assert.IsFalse(handler.SslOptions.AllowTlsResume);
        Assert.IsFalse(handler.SslOptions.AllowRenegotiation);
        Assert.IsNull(handler.SslOptions.RemoteCertificateValidationCallback);
        var policy = handler.SslOptions.CertificateChainPolicy;
        Assert.IsNotNull(policy);
        Assert.AreEqual(X509ChainTrustMode.CustomRootTrust, policy.TrustMode);
        Assert.IsTrue(policy.DisableCertificateDownloads);
        Assert.AreSame(leaf, policy.CustomTrustStore.Single());
        Assert.AreEqual("1.3.6.1.5.5.7.3.1", policy.ApplicationPolicy[0]!.Value);
    }
}
