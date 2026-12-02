# 机器客户端开发与消费

目标框架为 .NET 10。提取输入为 DuckLake SDK `f2f2c7699766a704160053746a56a213e8f777e0`。首个包版本为 `0.1.0-preview.1`。协议使用 BCL HttpClient 和 System.Text.Json。

```csharp
using Du.Identity.Client;

using var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
var client = new MachineTokenClient(() => new HttpClient(handler, disposeHandler: false),
    tokenEndpoint, clientId, clientSecret, TimeSpan.FromMinutes(1));
var token = await client.GetAccessTokenAsync(["ducklake.provision"], cancellationToken);
```

宿主提供 HTTPS 端点、身份和秘密。工厂为每次取令牌创建可释放的 HttpClient，可以复用底层 handler。实例绑定构造时的配置，轮换凭据或更换端点时替换整个实例。每个实例按规范化 scope 缓存，独立等待者可取消。首次请求失败后释放等待者，下次可重新获取。进入提前到期窗口时重新发送 Basic client_credentials 请求。MachineAccessToken 提供 Value 和 ExpiresAt；业务层自行决定授权、请求发送和重试。

MachineAuthenticationException 提供可空的 StatusCode、Error 和 ErrorDescription。超时转换为认证异常，调用方取消传播 OperationCanceledException。标准 OAuth 拒绝码可读，端点提供的描述统一替换为 [REDACTED]。宿主不得记录请求凭据或令牌。

从独立仓根执行以下命令。示例只引用本地包。传入已经登记的测试身份并在宿主设置 MACHINE_CLIENT_SECRET，示例只输出到期时间。

```sh
dotnet test Du.Identity.Client.slnx -c Release
dotnet pack src/Du.Identity.Client -c Release -o artifacts/feed
dotnet restore samples/MachineClient --source "$PWD/artifacts/feed" --packages artifacts/sample-cache
dotnet run --project samples/MachineClient --no-restore -- https://identity.invalid/connect/token example-client example.read
```

M2 将验证逐次读取凭据、PostBody、精确 scope、无缓存和缺失 expires_in 时的产品行为。阶段进度见[路线图](../product/roadmap.md)。
