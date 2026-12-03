using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Du.Identity.Client.Desktop;

if (args is ["--help"])
{
    Console.WriteLine("用法：DesktopClient <公开配置 JSON> [--browser-launcher <绝对路径>]");
    Console.WriteLine("命令：login、refresh、status、logout、exit");
    return 0;
}

if (args is not ([_] or [_, "--browser-launcher", _]) ||
    (args.Length == 3 && (!Path.IsPathFullyQualified(args[2]) || !File.Exists(args[2]))))
{
    Console.Error.WriteLine("configuration=invalid");
    return 2;
}

DesktopOidcClient identity;
try
{
    using var configuration = File.OpenRead(args[0]);
    var options = JsonSerializer.Deserialize<DesktopOidcOptions>(configuration, new JsonSerializerOptions
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
    });
    if (options is null)
    {
        Console.Error.WriteLine("configuration=invalid");
        return 2;
    }

    var browser = args.Length == 3
        ? new DesktopLoopbackBrowser((uri, token) => LaunchBrowserAsync(args[2], uri, token))
        : new DesktopLoopbackBrowser();
    identity = new DesktopOidcClient(options, browser);
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
    or NotSupportedException or JsonException or DesktopOidcException)
{
    Console.Error.WriteLine("configuration=invalid");
    return 2;
}

using (identity)
{
    var session = new DesktopConsole(identity, Console.Out);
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
