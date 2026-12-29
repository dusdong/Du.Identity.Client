using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Du.Identity.Client;

if (args.FirstOrDefault() == "--verify-sdk")
{
    string? actual = null;
    string? version = null;
    try
    {
        (actual, version) = LoadedSdk();
    }
    catch (Exception)
    {
        // 来源不可读时仅报告验证失败。
    }
    var code = Worker.VerifySdk(args, actual, version);
    Console.WriteLine(JsonSerializer.Serialize(new { sdkSha256 = actual, verified = code == 0 }));
    return code;
}

var mode = args.FirstOrDefault() is "basic" or "post-body" ? args[0] : null;
var result = new Outcome(null, "invalid_input", null, false);
string? sdkSha256 = null;
try
{
    sdkSha256 = LoadedSdk().Hash;
    if (mode != null && args is [_, "sample-reports-reader" or "sample-reports-control",
        "reports.read" or "reports.other", var path] && Console.IsInputRedirected &&
        Worker.IsPrivatePath(path))
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var leaf = await ReportTls.ReadAsync(timeout.Token);
        using var input = Console.OpenStandardInput();
        if (await Worker.ReadSecretAsync(input, timeout.Token) is { } secret)
        {
            using var identity = ReportTls.Transport(leaf);
            using var reports = new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, UseCookies = false };
            reports.ConnectCallback = async (_, ct) =>
            {
                var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                try
                {
                    await socket.ConnectAsync(new UnixDomainSocketEndPoint(path), ct);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            };
            result = await Worker.RunAsync(identity, reports, mode, args[1], args[2],
                secret, timeout.Token);
        }
    }
}
catch (InvalidDataException)
{
    result = new Outcome(null, "invalid_input", null, false);
}
catch (Exception)
{
    // 入口或发现准备异常时，尚未兑换，禁止透传异常原文。
    result = new Outcome(null, "discovery_failed", null, false);
}

Console.WriteLine(JsonSerializer.Serialize(new
{
    mode, pid = Environment.ProcessId, sdkSha256,
    tokenStatus = result.TokenStatus, error = result.Error,
    resourceStatus = result.ResourceStatus, reportVerified = result.ReportVerified
}));
return result.ReportVerified ? 0 : 1;

// 隔离 SDK 类型加载，让入口也能捕获缺少程序集时的异常。
[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
static (string Hash, string? Version) LoadedSdk()
{
    var assembly = typeof(MachineTokenClient).Assembly;
    using var file = File.OpenRead(assembly.Location);
    var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    return (Convert.ToHexStringLower(SHA256.HashData(file)), version?.Split('+')[0]);
}
