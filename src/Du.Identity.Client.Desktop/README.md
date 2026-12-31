# Du.Identity.Client.Desktop 0.1.0-preview.15

内部候选，适用于 macOS ARM64 Development 本机和独立客体的离线安装与受控合成业务联调。目标 net10.0，许可 MIT（包内 LICENSE）。需要 Microsoft.AspNetCore.App 10 共享框架，直接依赖 Duende.IdentityModel.OidcClient 7.1.0 和 System.IdentityModel.Tokens.Jwt 8.22.0。机器 SDK 是不同包，不能混用。

## 适用条件

- 本机与独立客体分别核准。每次只在获准环境内用合成身份访问本人批准的 `https://localhost:<端口>/`，不得跨机连接、转交包或移植会话。禁止使用真实用户数据或用于 Production。
- 取件、现场运行和真实系统浏览器资格分别核实。本说明不授予权限。授权缺失、过期、撤回或范围不符时停止对应操作，停用已有副本并保全原件、状态与回执。
- 浏览器联调须另获准使用专用资料。由本人在该资料内逐实例核准本次公开叶，使用正常 TLS，禁止个人资料、系统信任写入或证书错误豁免。结束、取消或中断时在原资料内撤回，核重启后重新拒绝、系统信任未变和进程释放。无法核清时停止后续联调并保留首因。

## 独立取得与安装

向 Client 维护者按上述包 ID 和版本取得本批受限交接目录。独立确认批准的接收端、用途、有效期、撤回状态及清单预期摘要。无授权、到期、撤回、来源不明、缺件或任一核对失败时停止，保留原件，不转发、不重打。

1. 从独立确认的交付记录核对 `original.sha256` 的 SHA-256，再按该清单核对交接文件。按 `MANIFEST.md` 核对打包提交、样例提交、包内 nuspec、README、LICENSE、DLL 和原包摘要。
2. `NuGet.Config` 只允许两个本地源。`feed/` 仅提供本版桌面包，`public/` 由获准人员按本批记录从已核缓存另备 10 个公开依赖包。逐件核对版本、来源和文件摘要。锁中的 NuGet 内容摘要与整包 SHA-256 分别核对，禁止联网补件。
3. 以清单指定的同版样例提交为准，禁止直接使用打包提交所带的旧样例。交接缺少同版样例或锁时停止。`samples.tar` 仅含 `samples/DesktopClient/` 下的九个普通文件。核对归档目录、文件名与摘要，拒绝额外路径和链接。解到独立可写目录，保留原件。确认 `DesktopClient.csproj` 仅精确引用桌面包 `[0.1.0-preview.15]`，保留完整 `packages.lock.json`。不得导入源码测试目标、使用项目引用或改锁。

在无相关检出和上级构建配置的独立目录，使用 .NET SDK 10.0.405。将 `ROOT` 设为交接根绝对路径，`WORK` 设为另一处新建的私有空目录绝对路径，`EXPECTED_SHA256` 设为独立取得的 `original.sha256` 预期摘要（小写十六进制）。先执行校验，核对以上各项后再执行构建。

```sh
cd "${ROOT:?}" || exit 1
test "$(shasum -a 256 original.sha256 | cut -d ' ' -f 1)" = "${EXPECTED_SHA256:?}" || exit 1
shasum -a 256 -c original.sha256 || exit 1
tar -tvf samples.tar || exit 1
```

```sh
cd "${WORK:?}" || exit 1
export HOME="$WORK" DOTNET_CLI_HOME="$WORK/cli" NUGET_PACKAGES="$WORK/packages"
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1 NUGET_CERT_REVOCATION_MODE=offline
printf '%s\n' '{"sdk":{"version":"10.0.405","rollForward":"disable"}}' > global.json || exit 1
test "$(dotnet --version)" = 10.0.405 || exit 1
tar -xf "$ROOT/samples.tar" || exit 1
cd samples/DesktopClient || exit 1
dotnet restore DesktopClient.csproj --configfile "$ROOT/NuGet.Config" --locked-mode \
  --no-http-cache --disable-build-servers -p:NuGetAudit=false || exit 1
dotnet build DesktopClient.csproj -c Release --no-restore --disable-build-servers || exit 1
dotnet bin/Release/net10.0/DesktopClient.dll --help
```

核对 `obj/project.assets.json` 的 11 个包及锁、来源和缓存原包。确认编译和运行资产为包内 `lib/net10.0/Du.Identity.Client.Desktop.dll`，输出 DLL 摘要一致。`--help` 仅检查启动用法。另在获准进程中回读实际加载的 SDK 版本、提交和摘要，记录退出及清理结果。安装不证明现场通过或消费者采用。

## 升级前检查

本版调整交付用途，公开 API、依赖、配置、发现校验和存储格式与桌面 .14 一致。事先登记独立的同源 HTTPS 撤销地址 `RevocationEndpoint`，逐字核对发现中的 `revocation_endpoint`。缺字段、显式 null、异源、HTTP、查询串或同源错路径均拒绝。不要从发现回填配置。

| 操作 | 发现不符时的结果 |
| --- | --- |
| 登录、本人重验、切换账号 | 登录步骤返回 `DESKTOP_IDENTITY_DISCOVERY_REJECTED`，不打开浏览器、不兑换 |
| 刷新、恢复时的刷新 | 刷新步骤返回同一错误，不提交刷新凭据。命中仍有效的访问令牌不能证明刷新成功 |
| 单独撤销 | 重新发现，错配时不提交并返回 `DESKTOP_IDENTITY_REVOCATION_UNCONFIRMED`。固定目标返回跳转或响应丢失也报告未确认，不跟随、不重试 |

先核对服务登记与发现，再处理会话。重验或切换失败不恢复旧身份。刷新或恢复失败后，若会话已失效或要求重新认证，须显式登录。存储读取或清理未确认时先保全原状态，不强行覆盖。

## 使用 DesktopClient 样例

按同版样例目录中的 `README.md` 准备公开配置和回环登记。受控 macOS 父进程须先核实本人决定、实例、目标、登记字节和公开叶，再直接启动并保持运行。子进程参数为 `dotnet bin/Release/net10.0/DesktopClient.dll <公开配置 JSON> --instance <实例 UUID> --decision <决定 UUID>`。真实浏览器联调必须追加 `--browser-launcher <绝对可执行路径>`。由受控启动器从标准输入读取一行地址，仅在上述专用浏览器上下文中打开并等到回调完成，不记录地址和查询参数。不得回退到个人默认浏览器。

- 父进程仅在子进程环境传入独立批准 `DU_DESKTOP_APPROVAL` 和只读匿名管道描述符 `DU_DESKTOP_LEAF_FD`。截止时间须含完整日期、时间和显式 `Z` 或 `±HH:mm` 偏移。管道只写入一张已核的公开 DER 后关闭写端。后台逐连接验证本机目标和叶证书。浏览器独立使用正常 TLS。不得从业务配置或网络取锚、修改系统信任或记录批准材料。
- 看到 `ready` 后从标准输入逐行发送 `status`、`exit`，首次空会话应返回 `session=empty` 并正常退出。获准交互时使用 `login`、`refresh`、`logout`。默认浏览器超时 120 秒。Ctrl+C 可取消当前操作，取消退出码为 130。普通 `exit` 不等于注销。
- PortableLocal 新建时追加 `--portable-init <上下文 JSON>`，重开时追加 `--portable-local <原上下文 JSON>` 并显式执行 `restore`。支持 `reauthenticate`、`switch` 和 `access`。内存模式立即刷新，PortableLocal 的 `refresh` 可能复用尚有效的访问令牌。退出时分别核对内存、持久撤销、材料清理、刷新撤销和浏览器结果。无凭据时内存模式仍可注销浏览器，PortableLocal 跳过浏览器。

PortableLocal 格式 2 绑定实例、决定、登记字节和叶证书，不自动迁移旧格式。仅在同一获准版本、原登记、材料、代次和提交状态均可核实时重开。换版、绑定漂移、交换未决、要求重认证或退出未知时停用并保全原资料，另获准后准备新实例、新配置和新 profile，显式重登。不得重放旧凭据或从备份恢复已撤销会话。

## 接入自有应用

.NET 10 桌面 OIDC 客户端。应用指定 Issuer、ClientId、scope、四个协议端点（含 RevocationEndpoint）和两个固定 IPv4 loopback 回调，并使用 `DesktopOidcClient` 进行授权码登录、刷新和浏览器注销。`DesktopLoopbackBrowser` 绑定指定端口并用系统浏览器打开授权或注销页面。

应用拥有业务准入、实际存储和 UI。注入传输时须保留证书链和主机名校验，禁用重定向和 Cookie。客户端接管协议传输的释放。刷新兑换已确认后发生的协议取消以 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED` 返回，调用方从成功的刷新结果获知兑换已完成。

由 `DesktopSessionCoordinator` 保证刷新串行、旧操作代次隔离，并在存储提交后发布会话。应用实现 `IDesktopSessionProtocol` 执行业务准入。若刷新兑换已确认，准入随后取消，适配层以 `DesktopSessionException` 报告 `DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED`。仅在交换未开始、原提交仍有效且没有未决标记时，才可沿用原凭据。

应用在独占绑定下提供 `IDesktopSessionStorage`，读取时核对安装与配置，持久化只需主体、刷新凭据和绝对期限。`PrepareLoginAsync` 在打开浏览器前确认存储可安全替换。`DeleteAsync` 完成显式注销的本地撤销。`RequireReauthenticationAsync` 持久化已兑换但未提交后的重新认证状态。正常关闭等待刷新和写入收口并保留已提交凭据，应用随后释放自己的传输和物理租约。

仅本地失效使用 `InvalidateAsync`。用户主动退出使用 `SignOutAsync`。实现 `IDesktopSessionProtocol.RevokeRefreshTokenAsync` 时委托给同一 `DesktopOidcClient`，配置与发现一致的同源 HTTPS 撤销端点。协调器停止发布，等待在途轮换的最新结果，分别返回本地移除、刷新撤销与浏览器注销结果。存储读取失败不得当作空记录。需要特殊处理的存储须实现 `ReadForSignOutAsync`。

`Accepted` 只表示端点受理，`Unconfirmed` 表示结果不明，`NoCredential` 表示无目标且不发起浏览器注销。清理错误保留在本地分项。已发访问令牌仍按原寿命生效。

`ReauthenticateAsync` 要求当前有效会话及相同主体。`SwitchAccountAsync` 允许其他主体。两者复用绑定到同一 Issuer 的登录协议，必须重新认证、重新准入和持久提交。订阅 `Revoked` 清空旧视图。取消或拒绝不恢复旧会话。替换本地会话不会注销旧服务登录，需要终止原刷新资格时先显式退出。
