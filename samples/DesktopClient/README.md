# DesktopClient 独立 Console

样例用 .NET 10 和冻结的 `Du.Identity.Client.Desktop 0.1.0-preview.2`，通过默认系统浏览器登录、向令牌端点即时刷新，并通过浏览器请求远端退出。请准备受信的非生产 Du.Identity HTTPS Host，核对已登记的 DesktopPublic 客户端允许 authorization code、PKCE 和 refresh token。

## 准备包源

向隔离源放入已登记的桌面原包 `Du.Identity.Client.Desktop.0.1.0-preview.2.nupkg`，SHA-256 为 `d3980150cf2218fa36e6a52fef7bdd7a8a2dfe3cc11906ba3df986e5e7b27bf8`。在本次的 NuGet.Config 里把该 ID 精确映射到隔离源，其他依赖映射到 NuGet.org 或经批准的等价镜像。将环境变量 `NUGET_PACKAGES` 指向本次新建的空缓存，`DESKTOP_NUGET_CONFIG` 指向此配置。在样例目录执行：

```sh
dotnet restore DesktopClient.csproj --configfile "$DESKTOP_NUGET_CONFIG" --no-http-cache --locked-mode
dotnet build DesktopClient.csproj --configuration Release --no-restore
```

还原后核对缓存里的 nupkg 和冻结原包 SHA-256 相同。ASP.NET Core 共享框架随 .NET 10 Web 运行时提供。

## 配置与运行

以下是配置格式示例。把 `identity.example`、公开 Client ID、Scope、各端点及回环地址替换成核对后的登记值，写入本次专用的 JSON 文件。Issuer 使用规范的 HTTPS origin 根路径并保留结尾斜杠。三个端点与 Issuer 同源，并与服务发现结果一致。两个回调都使用 `127.0.0.1`、同一个非特权端口和不同的精确路径。Scope 包含 `openid` 和 `offline_access`，业务 Scope 按实际登记选取。可省略 `BrowserTimeout`，默认两分钟，上限五分钟。

```json
{
  "Issuer": "https://identity.example/",
  "ClientId": "desktop-example",
  "Scope": "openid offline_access",
  "AuthorizeEndpoint": "https://identity.example/connect/authorize",
  "TokenEndpoint": "https://identity.example/connect/token",
  "EndSessionEndpoint": "https://identity.example/connect/logout",
  "RedirectUri": "http://127.0.0.1:18753/identity/callback",
  "PostLogoutRedirectUri": "http://127.0.0.1:18753/identity/logout",
  "BrowserTimeout": "00:02:00"
}
```

样例使用平台默认 TLS 信任。先确认它会启动本次专用的系统浏览器会话，再把 `DESKTOP_CLIENT_CONFIGURATION` 指向配置文件。程序从标准输入逐行读取命令。

```sh
dotnet bin/Release/net10.0/DesktopClient.dll "$DESKTOP_CLIENT_CONFIGURATION"
```

需要指定独立浏览器会话时，可以额外传入 `--browser-launcher <绝对可执行路径>`。启动器从标准输入读取一行地址，由它在专用图形浏览器中打开并保持该会话直至回调完成，随后退出 0。浏览器启动失败时返回非零退出码。启动器应遵循浏览器正常 TLS 校验，地址及查询参数须始终留在会话内存和本次专用浏览器上下文中。

| 命令 | 结果 |
| --- | --- |
| `login` | 打开浏览器，以 Code/S256 完成登录。协议验证成功后在本进程内保存会话 |
| `refresh` | 立即向已核对的令牌端点发送刷新请求，成功后替换令牌，失败后清空会话 |
| `status` | 返回 `session=empty`、`session=active` 或 `session=access-expired` |
| `logout` | 先清空本进程会话，再打开浏览器。按回调显示 `logout=confirmed` 或 `logout=unconfirmed` |
| `exit` 或输入结束 | 退出进程。需要远端退出时先执行 `logout` |

会话只在进程内存中存活。控制台只输出固定状态，配置只接受上述公开字段。需要中止当前操作时按 Ctrl+C。检测到用户取消时立即退出，其余命令可以继续，最终退出码保留本次首个失败的退出码。

| 退出码 | 含义 |
| --- | --- |
| `0` | 所有已执行命令成功，或显示用法 |
| `2` | 启动参数、配置或命令无效 |
| `3` | 无会话时请求刷新 |
| `4` | 协议拒绝、端点或浏览器失败、回调超时、需要重新登录，或无法确认远端退出 |
| `130` | 操作被用户取消 |
