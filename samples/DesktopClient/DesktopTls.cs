using System.Formats.Asn1;
using System.Globalization;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;
using Du.Identity.Client.Desktop;
using Microsoft.Win32.SafeHandles;

internal sealed record DesktopBinding(Guid InstanceId, Guid DecisionId, string RegistrationSha256, string LeafSha256);

internal sealed record DesktopApproval(int ParentPid, uint? OwnerUid, bool Approved,
    [property: JsonRequired, JsonConverter(typeof(ApprovalExpiryConverter))] DateTimeOffset ExpiresAt,
    string Issuer, DesktopBinding Binding)
{
    internal int Verify(Guid instance, Guid decision, string issuer, ReadOnlySpan<byte> registration)
    {
        if (!OperatingSystem.IsMacOS() || ParentPid <= 1 || getppid() != ParentPid || geteuid() != OwnerUid ||
            !Approved || ExpiresAt <= DateTimeOffset.UtcNow ||
            Binding is null || instance == Guid.Empty || instance != Binding.InstanceId ||
            decision == Guid.Empty || decision != Binding.DecisionId ||
            Binding.RegistrationSha256 != Convert.ToHexStringLower(SHA256.HashData(registration)) ||
            !Uri.TryCreate(Issuer, UriKind.Absolute, out var origin) ||
            Issuer != issuer || origin.Port < 1024 || Issuer != $"https://localhost:{origin.Port}/")
            throw new InvalidDataException();
        return origin.Port;
    }

    [DllImport("libSystem.dylib")]
    private static extern int getppid();

    [DllImport("libSystem.dylib")]
    private static extern uint geteuid();
}

// 限定批准输入，避免 DateTimeOffset 将缺失偏移的时间按子进程本地时区解释。
internal sealed class ApprovalExpiryConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String || reader.GetString() is not { Length: >= 17 } text ||
            text[10] != 'T' || !(text.EndsWith('Z') || (text[^6] is '+' or '-' && text[^3] == ':')) ||
            !reader.TryGetDateTimeOffset(out var expiry))
            throw new JsonException();
        return expiry;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

internal static class DesktopTls
{
    private const string ServerAuth = "1.3.6.1.5.5.7.3.1";

    internal static X509Certificate2 ReadLeaf(string? descriptor, string expected)
    {
        if (!OperatingSystem.IsMacOS() ||
            !int.TryParse(descriptor, NumberStyles.None, CultureInfo.InvariantCulture, out int fd) ||
            fd < 3 || !IsReadPipe(fd))
            throw new InvalidDataException();

        using var handle = new SafeFileHandle(fd, ownsHandle: true);
        using var input = new FileStream(handle, FileAccess.Read, bufferSize: 1);
        var data = new byte[16385];
        var length = 0;
        // 读取有界且必须收到 EOF。父进程未关闭写端时不得一直等到用户登录。
        var deadline = Environment.TickCount64 + 5000;
        var pipe = new PollDescriptor { Descriptor = fd, Events = 1 };
        while (length < data.Length)
        {
            var remaining = deadline - Environment.TickCount64;
            if (remaining <= 0 || poll(ref pipe, 1, (int)remaining) != 1 || (pipe.Returned & (1 | 16)) == 0)
                throw new InvalidDataException();
            var count = input.Read(data.AsSpan(length));
            if (count == 0) break;
            length += count;
        }
        return Decode(data.AsSpan(0, length), expected);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PollDescriptor
    {
        internal int Descriptor;
        internal short Events;
        internal short Returned;
    }

    [DllImport("libSystem.dylib")]
    private static extern int poll(ref PollDescriptor descriptor, uint count, int timeout);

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

    private static X509Certificate2 Decode(ReadOnlySpan<byte> data, string expected)
    {
        if (data.Length is 0 or > 16384 || Convert.ToHexStringLower(SHA256.HashData(data)) != expected)
            throw new InvalidDataException();

        var leaf = X509CertificateLoader.LoadCertificate(data);
        try
        {
            if (!data.SequenceEqual(leaf.RawDataMemory.Span) || !Valid(leaf))
                throw new InvalidDataException();
            return leaf;
        }
        catch
        {
            leaf.Dispose();
            throw;
        }
    }

    private static bool Valid(X509Certificate2 leaf) =>
        leaf.Extensions["2.5.29.19"] is X509BasicConstraintsExtension { CertificateAuthority: false } &&
        leaf.Extensions["2.5.29.37"] is X509EnhancedKeyUsageExtension usage &&
        usage.EnhancedKeyUsages.Count == 1 && usage.EnhancedKeyUsages[0].Value == ServerAuth &&
        leaf.MatchesHostname("localhost", allowWildcards: false, allowCommonName: false) &&
        IsCurrent(leaf) && IsSelfSigned(leaf);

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

    internal static DesktopOidcClient CreateClient(DesktopOidcOptions options, IDesktopBrowser browser,
        HttpMessageHandler handler)
    {
        try { return new DesktopOidcClient(options, browser, handler); }
        catch
        {
            handler.Dispose();
            throw;
        }
    }

    internal static SocketsHttpHandler Transport(X509Certificate2 leaf, int port, DateTimeOffset expiresAt) => new()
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
            if (DateTimeOffset.UtcNow >= expiresAt ||
                context.DnsEndPoint.Host != "localhost" || context.DnsEndPoint.Port != port ||
                context.InitialRequestMessage.RequestUri is not { Scheme: "https", Host: "localhost" } target ||
                target.Port != port)
                throw new InvalidDataException();
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await socket.ConnectAsync(IPAddress.Loopback, port, ct);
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
                tls.RemoteCertificate is not { } peer ||
                !peer.GetRawCertData().AsSpan().SequenceEqual(leaf.RawDataMemory.Span) ||
                !Valid(leaf) || DateTimeOffset.UtcNow >= expiresAt)
                throw new AuthenticationException();
            return ValueTask.FromResult<Stream>(tls);
        }
    };
}
