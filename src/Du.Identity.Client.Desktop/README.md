# Du.Identity.Client.Desktop

.NET 10 桌面 OIDC 客户端。应用指定 Issuer、ClientId、scope、三个协议端点和两个固定 IPv4 loopback 回调，并使用 `DesktopOidcClient` 进行授权码登录、刷新和浏览器注销。`DesktopLoopbackBrowser` 绑定指定端口并用系统浏览器打开授权或注销页面。

当前 Client 主线源码项目声明 `0.1.0-preview.4`。公开桌面样例精确锁定历史原包 `[0.1.0-preview.2]`。复验时按实际 nupkg、摘要、样例及宿主选取对应组合。[桌面原包样例](https://github.com/dusdong/Du.Identity.Client/blob/d676639395f1fb4c7333a9b1b2c94a44f2b592e9/samples/DesktopClient/README.md) · [Workspace 治理专题兼容记录](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)

应用拥有业务准入、实际存储和 UI。注入传输时须保留证书链和主机名校验，禁用重定向和 Cookie。客户端接管协议传输的释放。刷新兑换已确认后发生的协议取消以 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED` 返回，调用方从成功的刷新结果获知兑换已完成。

由 `DesktopSessionCoordinator` 保证刷新串行、旧操作代次隔离，并在存储提交后发布会话。应用实现 `IDesktopSessionProtocol` 执行业务准入。若刷新兑换已确认，准入随后取消，适配层以 `DesktopSessionException` 报告 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED`。普通兑换前取消保持原凭据。

应用在独占绑定下提供 `IDesktopSessionStorage`，读取时核对安装与配置，持久化只需主体、刷新凭据和绝对期限。`PrepareLoginAsync` 在打开浏览器前确认存储可安全替换。`DeleteAsync` 完成显式注销的本地撤销。`RequireReauthenticationAsync` 持久化已兑换但未提交后的重新认证状态。正常关闭等待刷新和写入收口并保留已提交凭据，应用随后释放自己的传输和物理租约。

显式本地退出使用 `DesktopSessionCoordinator.InvalidateAsync`。需要浏览器退出时，`SignOutAsync` 先提交本地清理，再调用协议注销并核对精确回调与 state。PocketTenant `.7` 专题中的远端刷新令牌撤销及分阶段结果仍由专题记录。[专题说明](https://github.com/dusdong/Du.Identity.Client/blob/1b534c1f6ced7b72cc0749efbd8134d20e6412b8/src/Du.Identity.Client.Desktop/README.md)
