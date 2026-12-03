using System.Text.Json;
using System.Text.Json.Serialization;
using Du.Identity.Client.Desktop;

if (args is ["--help"])
{
    Console.WriteLine("用法：DesktopClient <公开配置 JSON>");
    Console.WriteLine("命令：login、refresh、status、logout、exit");
    return 0;
}

if (args.Length != 1)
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

    identity = new DesktopOidcClient(options, new DesktopLoopbackBrowser());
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
