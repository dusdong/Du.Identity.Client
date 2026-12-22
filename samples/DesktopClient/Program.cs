using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Du.Identity.Client.Desktop;

if (args is ["--help"])
{
    Console.WriteLine("用法：DesktopClient <公开配置 JSON> [--browser-launcher <绝对路径>]");
    Console.WriteLine("PortableLocal 追加 --portable-init <上下文 JSON>，再次启动使用 --portable-local <上下文 JSON>");
    Console.WriteLine("命令：login、refresh、status、logout、exit。PortableLocal 另有 reauthenticate、switch、restore、access、admission allow、admission deny");
    return 0;
}

if (args.Length is not (1 or 3 or 5))
    return InvalidConfiguration();

string? launcher = null;
string? portable = null;
var initialize = false;
for (var index = 1; index < args.Length; index += 2)
{
    switch (args[index])
    {
        case "--browser-launcher" when launcher is null &&
            Path.IsPathFullyQualified(args[index + 1]) && File.Exists(args[index + 1]):
            launcher = args[index + 1];
            break;
        case "--portable-init" or "--portable-local" when portable is null:
            initialize = args[index] == "--portable-init";
            portable = args[index + 1];
            break;
        default:
            return InvalidConfiguration();
    }
}

var json = new JsonSerializerOptions
{
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    AllowDuplicateProperties = false,
};
try
{
    using var configuration = File.OpenRead(args[0]);
    var options = JsonSerializer.Deserialize<DesktopOidcOptions>(configuration, json);
    if (options is null)
        return InvalidConfiguration();

    var browser = launcher is not null
        ? new DesktopLoopbackBrowser((uri, token) => LaunchBrowserAsync(launcher, uri, token))
        : new DesktopLoopbackBrowser();
    using var identity = new DesktopOidcClient(options, browser);
    if (portable is null)
        return await RunConsoleAsync(new DesktopConsole(identity, Console.Out));

    using var contextFile = File.OpenRead(portable);
    var context = JsonSerializer.Deserialize<PortableContext>(contextFile, json);
    if (context is null || context.Root is null)
        return InvalidConfiguration();

    Action<string> trace = value => Console.WriteLine("event:" + value);
    using var storage = new PortableSessionStorage(context, options, initialize, trace);
    await using var session = new PortableSession(new BrowserSessionProtocol(identity), storage, Console.Out, trace: trace);
    return await RunConsoleAsync(session);
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
    or NotSupportedException or JsonException or DesktopOidcException)
{
    return InvalidConfiguration();
}
catch (DesktopSessionException error)
{
    Console.Error.WriteLine(error.Code == "PORTABLE_LOCAL_LEASE_UNAVAILABLE"
        ? "portable-local=lease-unavailable"
        : "portable-local=unavailable");
    return 4;
}

static int InvalidConfiguration()
{
    Console.Error.WriteLine("configuration=invalid");
    return 2;
}

static async Task<int> RunConsoleAsync(IDesktopConsoleSession session)
{
    Console.WriteLine("ready");
    var exitCode = 0;
    while (Console.ReadLine() is { } command)
    {
        command = command.Trim();
        if (command == "exit")
            break;
        if (command.Length == 0)
            continue;

        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, signal) =>
        {
            signal.Cancel = true;
            cancellation.Cancel();
        };
        int result;
        Console.CancelKeyPress += cancel;
        try
        {
            result = await session.ExecuteAsync(command, cancellation.Token);
        }
        finally
        {
            Console.CancelKeyPress -= cancel;
        }

        if (result == DesktopConsole.Cancelled)
            return result;
        if (exitCode == 0)
            exitCode = result;
    }

    return exitCode;
}

static async Task LaunchBrowserAsync(string executable, Uri uri, CancellationToken cancellationToken)
{
    cancellationToken.ThrowIfCancellationRequested();
    using var launcher = Process.Start(new ProcessStartInfo(executable)
    {
        UseShellExecute = false,
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    }) ?? throw new InvalidOperationException("DESKTOP_BROWSER_LAUNCHER_UNAVAILABLE");
    try
    {
        // 地址只交给启动器的标准输入，避免出现在进程参数中。
        var output = launcher.StandardOutput.BaseStream.CopyToAsync(Stream.Null, cancellationToken);
        var error = launcher.StandardError.BaseStream.CopyToAsync(Stream.Null, cancellationToken);
        await launcher.StandardInput.WriteLineAsync(uri.AbsoluteUri.AsMemory(), cancellationToken);
        launcher.StandardInput.Close();
        await launcher.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(output, error);
        if (launcher.ExitCode != 0)
            throw new InvalidOperationException("DESKTOP_BROWSER_LAUNCHER_FAILED");
    }
    finally
    {
        if (!launcher.HasExited)
        {
            try { launcher.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) when (launcher.HasExited) { }
            await launcher.WaitForExitAsync();
        }
    }
}
