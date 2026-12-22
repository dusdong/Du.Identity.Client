# Du.Identity.Client.Desktop 0.1.0-preview.13

内部验证候选，目标 net10.0，MIT（见包内 LICENSE）。需要 Microsoft.AspNetCore.App 10 共享框架，直接依赖 Duende.IdentityModel.OidcClient 7.1.0 和 System.IdentityModel.Tokens.Jwt 8.22.0。传递依赖与内容摘要见配套 packages.lock.json，必须保留原锁。

仅限本机获准的 Workspace 验收端。向 Client 维护者取得受限目录中的交接清单 MANIFEST.md、原包和 samples.tar。按独立确认的清单核对 SHA-256、构建提交和样例提交，在空目录解开样例归档。使用该样例提交的 samples/DesktopClient/DesktopClient.csproj，精确引用 [0.1.0-preview.13]。缺授权、清单或摘要不符时停止，禁止转发。

用 .NET SDK 10.0.405，在样例项目目录执行。将 NUGET_PACKAGES 指向新空目录，CONFIG 指向交接的 NuGet.Config 绝对路径。它仅从同目录 feed 取得 Du.Identity.Client.Desktop，公开依赖从 NuGet.org 取得。

```sh
dotnet restore DesktopClient.csproj --configfile "$CONFIG" --no-http-cache --locked-mode
dotnet build DesktopClient.csproj --configuration Release --no-restore
```

核对 obj/project.assets.json 与缓存原包，确认编译、运行及输出中的 Du.Identity.Client.Desktop.dll 来自上述原包的 lib/net10.0。仅验证安装和构建，真实服务联调须另行授权。

.NET 10 桌面 OIDC 客户端。应用指定 Issuer、ClientId、scope、四个协议端点（含 RevocationEndpoint）和两个固定 IPv4 loopback 回调，并使用 `DesktopOidcClient` 进行授权码登录、刷新和浏览器注销。`DesktopLoopbackBrowser` 绑定指定端口并用系统浏览器打开授权或注销页面。

应用拥有业务准入、实际存储和 UI。注入传输时须保留证书链和主机名校验，禁用重定向和 Cookie。客户端接管协议传输的释放。刷新兑换已确认后发生的协议取消以 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED` 返回，调用方从成功的刷新结果获知兑换已完成。

由 `DesktopSessionCoordinator` 保证刷新串行、旧操作代次隔离，并在存储提交后发布会话。应用实现 `IDesktopSessionProtocol` 执行业务准入。若刷新兑换已确认，准入随后取消，适配层以 `DesktopSessionException` 报告 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED`。普通兑换前取消保持原凭据。

应用在独占绑定下提供 `IDesktopSessionStorage`，读取时核对安装与配置，持久化只需主体、刷新凭据和绝对期限。`PrepareLoginAsync` 在打开浏览器前确认存储可安全替换。`DeleteAsync` 完成显式注销的本地撤销。`RequireReauthenticationAsync` 持久化已兑换但未提交后的重新认证状态。正常关闭等待刷新和写入收口并保留已提交凭据，应用随后释放自己的传输和物理租约。

仅本地失效使用 `InvalidateAsync`。用户主动退出使用 `SignOutAsync`。实现 `IDesktopSessionProtocol.RevokeRefreshTokenAsync` 时委托给同一 `DesktopOidcClient`，配置与发现一致的同源 HTTPS 撤销端点。协调器停止发布，等待在途轮换的最新结果，分别返回本地移除、刷新撤销与浏览器注销结果。存储读取失败不得当作空记录。需要特殊处理的存储须实现 `ReadForSignOutAsync`。

`Accepted` 只表示端点受理，`Unconfirmed` 表示结果不明，`NoCredential` 表示无目标且不发起浏览器注销。清理错误保留在本地分项。已发访问令牌仍按原寿命生效。

`ReauthenticateAsync` 要求当前有效会话及相同主体。`SwitchAccountAsync` 允许其他主体。两者复用绑定到同一 Issuer 的登录协议，必须重新认证、重新准入和持久提交。订阅 `Revoked` 清空旧视图。取消或拒绝不恢复旧会话。替换本地会话不会注销旧服务登录，需要终止原刷新资格时先显式退出。
