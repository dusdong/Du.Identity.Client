using System.Formats.Asn1;
using System.Globalization;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32.SafeHandles;

internal static class ReportTls
{
    private const string ServerAuth = "1.3.6.1.5.5.7.3.1";

    internal static async Task<X509Certificate2> ReadAsync(CancellationToken ct)
    {
        var expected = Environment.GetEnvironmentVariable("DU_REPORT_LEAF_SHA256");
        var descriptor = Environment.GetEnvironmentVariable("DU_REPORT_LEAF_FD");
        if (!OperatingSystem.IsMacOS() ||
            Environment.GetEnvironmentVariable("DU_ORDER_LEAF_SHA256") != null ||
            Environment.GetEnvironmentVariable("DU_ORDER_LEAF_FD") != null ||
            Environment.GetEnvironmentVariable("DU_S01_ORDER_AUDIT") != null ||
            expected is not { Length: 64 } || !expected.All(char.IsAsciiHexDigitLower) ||
            !int.TryParse(descriptor, NumberStyles.None, CultureInfo.InvariantCulture, out int fd) ||
            fd < 3 || !IsReadPipe(fd))
            throw new InvalidDataException();

        using var handle = new SafeFileHandle(fd, ownsHandle: true);
        using var input = new FileStream(handle, FileAccess.Read);
        var data = new byte[16385];
        var length = await input.ReadAtLeastAsync(data, data.Length, false, ct);
        return Decode(data.AsSpan(0, length), expected);
    }

    // Darwin 只为匿名管道返回 pipe_fdinfo，首字段 fi_openflags 必须是只读端。
    internal static bool IsReadPipe(int fd)
    {
        const int ProcPidFdPipeInfo = 6;
        const int Read = 1, Write = 2;
        var info = new byte[512];
        return proc_pidfdinfo(Environment.ProcessId, fd, ProcPidFdPipeInfo, info, info.Length) >= sizeof(int)
            && (BitConverter.ToInt32(info) & (Read | Write)) == Read;
    }

    [DllImport("libSystem.dylib")]
    private static extern int proc_pidfdinfo(int pid, int fd, int flavor, [Out] byte[] buffer, int size);

    internal static X509Certificate2 Decode(ReadOnlySpan<byte> data, string expected)
    {
        if (data.Length is 0 or > 16384 || Convert.ToHexStringLower(SHA256.HashData(data)) != expected)
            throw new InvalidDataException();

        var leaf = X509CertificateLoader.LoadCertificate(data);
        try
        {
            if (!data.SequenceEqual(leaf.RawDataMemory.Span) ||
                leaf.Extensions["2.5.29.19"] is not X509BasicConstraintsExtension { CertificateAuthority: false } ||
                leaf.Extensions["2.5.29.37"] is not X509EnhancedKeyUsageExtension usage ||
                usage.EnhancedKeyUsages.Count != 1 || usage.EnhancedKeyUsages[0].Value != ServerAuth ||
                !leaf.MatchesHostname("localhost", allowWildcards: false, allowCommonName: false) ||
                !IsCurrent(leaf) || !IsSelfSigned(leaf))
                throw new InvalidDataException();
            return leaf;
        }
        catch
        {
            leaf.Dispose();
            throw;
        }
    }

    private static bool IsCurrent(X509Certificate2 leaf) =>
        leaf.NotBefore.ToUniversalTime() <= DateTime.UtcNow && leaf.NotAfter.ToUniversalTime() > DateTime.UtcNow;

    private static bool IsSelfSigned(X509Certificate2 leaf)
    {
        if (!leaf.SubjectName.RawData.AsSpan().SequenceEqual(leaf.IssuerName.RawData) ||
            leaf.SignatureAlgorithm.Value != "1.2.840.113549.1.1.11")
            return false;
        var certificate = new AsnReader(leaf.RawDataMemory, AsnEncodingRules.DER).ReadSequence();
        var signed = certificate.ReadEncodedValue();
        certificate.ReadSequence();
        var signature = certificate.ReadBitString(out int unused);
        using var key = leaf.GetRSAPublicKey();
        return unused == 0 && !certificate.HasData && key != null &&
            key.VerifyData(signed.Span, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    internal static void VerifyPeer(X509Certificate2 leaf, X509Certificate peer)
    {
        if (!IsCurrent(leaf) || !peer.GetRawCertData().AsSpan().SequenceEqual(leaf.RawDataMemory.Span))
            throw new AuthenticationException();
    }

    internal static SocketsHttpHandler Transport(X509Certificate2 leaf) => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        PooledConnectionLifetime = TimeSpan.Zero,
        SslOptions = new()
        {
            AllowTlsResume = false,
            AllowRenegotiation = false,
            CertificateChainPolicy = new()
            {
                TrustMode = X509ChainTrustMode.CustomRootTrust,
                CustomTrustStore = { leaf },
                ApplicationPolicy = { new Oid(ServerAuth) },
                DisableCertificateDownloads = true,
                // 本次自签叶没有在线吊销服务。
                RevocationMode = X509RevocationMode.NoCheck
            }
        },
        ConnectCallback = async (context, ct) =>
        {
            if (context.DnsEndPoint is not { Host: "localhost", Port: 7443 } ||
                context.InitialRequestMessage.RequestUri is not { Scheme: "https", Host: "localhost", Port: 7443 })
                throw new InvalidDataException();
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await socket.ConnectAsync(IPAddress.Loopback, 7443, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        },
        // 标准 TLS 校验完成后，在当前连接交给 HTTP 层前再核对实际叶。
        PlaintextStreamFilter = (context, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            if (context.PlaintextStream is not SslStream { IsAuthenticated: true, IsEncrypted: true } tls ||
                tls.RemoteCertificate is not { } peer)
                throw new AuthenticationException();
            VerifyPeer(leaf, peer);
            return ValueTask.FromResult<Stream>(tls);
        }
    };
}
