using Du.Identity.Client;

if (args.Length < 2 || Environment.GetEnvironmentVariable("MACHINE_CLIENT_SECRET") is not { Length: > 0 } secret)
{
    Console.Error.WriteLine("设置 MACHINE_CLIENT_SECRET，然后传入 HTTPS Token Endpoint、Client ID 和可选 scope。");
    return 2;
}
using var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
var client = new MachineTokenClient(() => new HttpClient(handler, disposeHandler: false),
    new Uri(args[0]), args[1], secret, TimeSpan.FromMinutes(1));
var token = await client.GetAccessTokenAsync(args[2..]);
Console.WriteLine($"令牌到期时间 {token.ExpiresAt:O}");
return 0;
