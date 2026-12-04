# Du.Identity.Client.Desktop

.NET 10 桌面 OIDC 客户端。应用指定 Issuer、ClientId、scope、授权、令牌、刷新令牌撤销和浏览器退出端点和两个固定 IPv4 loopback 回调，并使用 `DesktopOidcClient` 进行授权码登录、刷新、刷新令牌撤销和浏览器退出。`DesktopLoopbackBrowser` 绑定指定端口并用系统浏览器打开授权或注销页面。

应用拥有业务准入、实际存储和 UI。注入传输时须保留证书链和主机名校验，禁用重定向和 Cookie。客户端接管协议传输的释放。刷新兑换已确认后发生的协议取消以 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED` 返回，调用方从成功的刷新结果获知兑换已完成。

由 `DesktopSessionCoordinator` 保证刷新串行、旧操作代次隔离，并在存储提交后发布会话。应用实现 `IDesktopSessionProtocol` 执行业务准入。若刷新兑换已确认，准入随后取消，适配层以 `DesktopSessionException` 报告 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED`。普通兑换前取消保持原凭据。

应用在独占绑定下提供 `IDesktopSessionStorage`，读取时核对安装与配置，持久化只需主体、刷新凭据和绝对期限。`PrepareLoginAsync` 在打开浏览器前确认存储可安全替换。`DeleteAsync` 完成显式注销的本地撤销。`RequireReauthenticationAsync` 持久化已兑换但未提交后的重新认证状态。正常关闭等待刷新和写入收口并保留已提交凭据，应用随后释放自己的传输和物理租约。


显式注销使用 `DesktopSessionCoordinator.SignOutAsync`。协调器立即停止使用原会话，提交本地存储清理，并分别返回本地提交、刷新令牌撤销和浏览器退出状态。若已有刷新请求发出，协调器只提交该兑换返回且主体一致的最新刷新令牌。结果未知时返回远端未确认。协议只向可信发现文档匹配的精确 HTTPS 撤销端点发送刷新令牌和 public client ID。服务端接受撤销请求后，仍须使用实际令牌再次兑换来验证服务状态。

调用方以 `LocalRemovalConfirmed` 判断同一绑定跨进程拒绝恢复的结论。远端或浏览器失败时，本地清理仍独立执行。凭据读取失败时保留首个代码与原对象，且跳过持久清理、撤销请求和浏览器退出。如果已确认绑定内无凭据，返回无撤销目标并跳过两个远端调用。短暂用于撤销的令牌不另行写入持久存储。
