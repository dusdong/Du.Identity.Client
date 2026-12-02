using Du.Identity.Client;

var postBody = args.Length > 0 && args[0] == "--post-body";
if (postBody)
{
    args = args[1..];
}
if (args.Length < 2 || Environment.GetEnvironmentVariable("MACHINE_CLIENT_SECRET") is not { Length: > 0 } secret)
{
    Console.Error.WriteLine("设置 MACHINE_CLIENT_SECRET，然后传入 [--post-body] HTTPS Token Endpoint、Client ID 和可选 scope。");
    return 2;
}
using var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
if (postBody)
{
    using var http = new HttpClient(handler, disposeHandler: false);
    var response = await MachineTokenClient.RequestWithPostBodyAsync(http, new Uri(args[0]), args[1], secret, args[2..]);
    Console.WriteLine(response.ExpiresInSeconds is int seconds ? $"令牌有效期 {seconds} 秒" : "已取得令牌，有效期由调用方决定。");
    return 0;
}

var client = new MachineTokenClient(() => new HttpClient(handler, disposeHandler: false),
    new Uri(args[0]), args[1], secret, TimeSpan.FromMinutes(1));
var token = await client.GetAccessTokenAsync(args[2..]);
Console.WriteLine($"令牌到期时间 {token.ExpiresAt:O}");
return 0;
