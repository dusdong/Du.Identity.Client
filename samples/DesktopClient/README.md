# DesktopClient 独立 Console · 0.1.0-preview.15

本样例精确引用 `Du.Identity.Client.Desktop [0.1.0-preview.15]`，适用于 macOS ARM64 Development 本机和独立客体的离线安装与受控合成业务联调。目标为 net10.0，需要 .NET SDK 10.0.405 和 Microsoft.AspNetCore.App 10 共享框架。桌面包使用 MIT 许可。本人批准后，样例以系统浏览器完成 Code/S256 登录，后台仅连接批准的本机 HTTPS 实例。服务须登记 DesktopPublic、精确回调、刷新与撤销。登录、重验、切换、刷新和恢复都要求发现中的撤销地址与登记逐字一致。缺失或不一致时，停止本次操作。单独撤销会重新发现并独立报告结果。

## 使用范围

- 本机与独立客体分别核准。仅限合成身份与该环境内本人批准的 localhost 实例，禁止使用真实用户数据、转交副本、移植会话或用于 Production。
- 取件、现场运行和真实系统浏览器资格分别核实。此说明不授予权限，离线结果不能证明浏览器或业务通过。授权缺失、到期、撤回或范围不符时停止对应操作，停用已有副本并保全原件、状态与回执。
- 浏览器联调须另获准使用专用资料。由本人在该资料内逐实例核准本次公开叶，以正常 TLS 连接。禁止使用个人资料、写入系统信任或豁免证书错误。结束、取消或中断时在原资料内撤回，核重启后重新拒绝、系统信任未变和进程释放。无法核清时停止后续联调并保留首因。

## 在仓库外安装同版原包

向 Client 维护者取得本批交接根目录。独立确认接收端、用途、期限、撤回状态和 `original.sha256` 的预期 SHA-256。无授权、过期、已撤回、缺件或任一核对不符时停止，保留原件。不得外发、重打、换包、改锁或联网补件。机器包与桌面包即使同号也不能混用。

1. 将 `ROOT` 设为交接根绝对路径，`EXPECTED_SHA256` 设为独立确认的清单摘要（小写十六进制）。先核对清单及原件，再按 `MANIFEST.md` 核对打包提交、样例提交、包内 README、LICENSE 及资产。只用清单指定的同版样例提交，禁止使用打包提交中的旧样例。
2. `feed/` 仅含 `Du.Identity.Client.Desktop.0.1.0-preview.15.nupkg`，84774 字节，SHA-256 为 `391bfb07d388185cb6a2e59700c913d8e0b15b25ca3c1926b2ee59e66fdb4678`。包内 nuspec 对应打包提交 `7576680b1262efe487afcaeec3f302441b9bbf50`。另核 `public/` 十个公开依赖的来源、版本与整包摘要。只用交接根的 `NuGet.Config`，两处本地源按包 ID 映射。
3. `samples.tar` 在 `samples/DesktopClient/` 下仅有九个普通文件，分别为 `DesktopClient.csproj`、`packages.lock.json`、`README.md`、`Program.cs`、`DesktopConsole.cs`、`DesktopTls.cs`、`PortableFileProtection.cs`、`PortableSession.cs` 和 `PortableSessionStorage.cs`。核对归档清单，拒绝额外路径、重复文件和链接。

```sh
cd "${ROOT:?}" || exit 1
test "$(shasum -a 256 original.sha256 | cut -d ' ' -f 1)" = "${EXPECTED_SHA256:?}" || exit 1
shasum -a 256 -c original.sha256 || exit 1
tar -tvf samples.tar || exit 1
```

完成上述核对后，将 `WORK` 设为无相关检出及上级构建配置的新建私有空目录绝对路径。在干净的终端环境执行以下命令。独立安装不需要 Client 仓库或测试工程，不得加载 `VerifySource.targets`。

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

核对项目仅精确引用上述桌面包。将 `obj/project.assets.json` 中 11 个包的版本和 NuGet 内容摘要与完整锁逐项比对，确认无项目引用。核对缓存内 `.nupkg.metadata` 的来源及原包字节。编译和运行均须使用包内 `lib/net10.0/Du.Identity.Client.Desktop.dll`，与 `bin/Release/net10.0/` 下同名文件的 SHA-256 都应为 `1b44f7aaab18111d570e3e3d644d04cac0cadbfabe5974b3472f21c4d3825b72`。`--help` 只检查入口，进程实际加载的 SDK、浏览器资格与业务结果须独立核对。

## 配置与受控启动

启动方先核实本人决定、实例归属、当前版本、Host 身份、有效期限、回环登记与本次公开叶原件。它直接创建子进程，保持运行并单独交付以下输入。子进程核对父 PID、当前有效 UID 和启动意图。PID、UID 和环境值本身不能证明用户已批准，授权与父进程可信性由受控启动方负责。不要把批准值写入业务 JSON、全局环境或日志。

- 在上述安装目录运行 `dotnet bin/Release/net10.0/DesktopClient.dll <公开配置 JSON> --instance <实例 UUID> --decision <本人决定 UUID>`。真实浏览器联调须追加下述启动器参数。两个 UUID 均使用非空 D 格式。标准输入留给逐行命令。
- 子进程环境 `DU_DESKTOP_APPROVAL` 是独立 JSON 对象，含整数 `ParentPid` 和 `OwnerUid`、布尔值 `Approved`（必须为 true）、含完整日期、时间及显式 `Z` 或 `±HH:mm` 偏移的 ISO 8601 截止时间 `ExpiresAt`、规范的 `Issuer` 和对象 `Binding`。后者含 `InstanceId`、`DecisionId`、`RegistrationSha256` 和 `LeafSha256`。两个摘要分别对应已核准的原始配置文件字节与单张公开 DER，格式为 64 位小写十六进制。不得从待校验配置、浏览器或网络取信任锚。
- 启动方创建匿名管道，只让子进程继承大于 2 的只读端，将其十进制描述符放在 `DU_DESKTOP_LEAF_FD`。启动后立即写入一张公开 DER（最多 16384 字节）并关闭写端。读取须在五秒内完成。样例关闭读端，并在调用启动器前移除这两个环境值。输入缺失、错属、未批准、过期或平台不支持时拒绝启动。
- 每次后台请求新建至 `127.0.0.1` 指定端口的连接，TLS 名称为 `localhost`。仅信本次自签 RSA/SHA-256 叶，要求显式 `CA=false`、仅 Server Authentication 用途、匹配的 DNS SAN、有效期限与精确 DER。先验证链与名称，交给 HTTP 层前再核对当前连接的实际叶和授权时限。禁用代理、跳转、Cookie、连接复用、TLS 恢复和系统根回退。浏览器独立执行正常 TLS 校验，不能继承后台例外。

公开配置使用无 BOM 的 UTF-8。下列 `{hostPort}` 与 `{callbackPort}` 必须替换为本次实际分配、已登记的非特权端口。Issuer 是以斜杠结束的 HTTPS origin，四个端点与之同源。两个回调指向同一 IPv4 回环端口、不同精确路径。Scope 包含 `openid` 和 `offline_access`，业务 Scope 按登记选择。`BrowserTimeout` 默认两分钟，上限五分钟。

```json
{
  "Issuer": "https://localhost:{hostPort}/",
  "ClientId": "desktop-example",
  "Scope": "openid offline_access",
  "AuthorizeEndpoint": "https://localhost:{hostPort}/connect/authorize",
  "TokenEndpoint": "https://localhost:{hostPort}/connect/token",
  "RevocationEndpoint": "https://localhost:{hostPort}/connect/revocation",
  "EndSessionEndpoint": "https://localhost:{hostPort}/connect/logout",
  "RedirectUri": "http://127.0.0.1:{callbackPort}/identity/callback",
  "PostLogoutRedirectUri": "http://127.0.0.1:{callbackPort}/identity/logout",
  "BrowserTimeout": "00:02:00"
}
```

真实系统浏览器联调必须传入 `--browser-launcher <绝对可执行路径>`。启动器从标准输入读取一行地址，由它在专用图形浏览器中打开并保持该会话直至回调完成，随后退出 0。浏览器启动失败时返回非零退出码。不得回退到个人默认浏览器。启动器须遵循浏览器正常 TLS 校验，地址及查询参数须始终留在会话内存和本次专用浏览器上下文中。

| 命令 | 结果 |
| --- | --- |
| `login` | 打开浏览器，以 Code/S256 完成登录。协议验证成功后在本进程内保存会话 |
| `refresh` | 立即向已核对的令牌端点发送刷新请求，成功后替换令牌，失败后清空会话 |
| `status` | 返回 `session=empty`、`session=active` 或 `session=access-expired` |
| `logout` | 清空本进程会话。分别显示刷新撤销 `logout:refresh` 和浏览器回调 `logout:remote`。无凭据时仍可退出浏览器 |
| `exit` 或输入结束 | 退出进程。需要远端退出时先执行 `logout` |

会话只在进程内存中存活。控制台只输出固定状态，配置只接受上述公开字段。需要中止当前操作时按 Ctrl+C。检测到用户取消时立即退出，其余命令可以继续，最终退出码保留本次首个失败的退出码。

| 退出码 | 含义 |
| --- | --- |
| `0` | 所有已执行命令成功，或显示用法 |
| `2` | 启动参数、配置或命令无效 |
| `3` | 无会话时请求刷新或退出 |
| `4` | 协议拒绝、端点或浏览器失败、回调超时、需要重新登录，或无法确认远端退出 |
| `130` | 操作被用户取消 |

## 显式启用 PortableLocal

PortableLocal 使用相同的批准输入和公开 OIDC 配置。只用于新安装和新 profile。首次使用前，创建一个仅当前账户可以访问的父目录，再选一个尚不存在的子目录作为会话根。macOS 父目录权限为 `0700`，从文件系统根到会话根的路径必须使用真实目录。请使用专用本地文件系统，例如 APFS。

另外创建上下文 JSON，用新生成的 UUID 和本次 profile 名。示例中的根路径须换成上述子目录的绝对路径。应保留这份设置供后续启动使用。

```json
{
  "Root": "/absolute/private-parent/new-session",
  "InstallationId": "34c61cb7-9188-42b3-872c-5c5f5842462c",
  "Profile": "desktop-example"
}
```

在上述受控启动命令中，首次追加 `--portable-init <上下文 JSON>`，后续追加 `--portable-local <原上下文 JSON>`。每次都由受控父进程重新核对批准并提供本次只读管道。

| 命令 | PortableLocal 行为 |
| --- | --- |
| `login` | 通过浏览器完成 OIDC，在样例准入通过并持久提交后发布 |
| `reauthenticate` | 重新验证当前身份，要求相同的签发方和主体。选择另一账号会退出本地会话 |
| `switch` | 在同一浏览器重新登录，允许切换主体。仅当重新准入并成功保存后发布 |
| `restore` | 启动后显式读取会话，向受信 Host 交换刷新凭据，再经准入和持久提交发布 |
| `access` 或 `refresh` | 读取协调器的访问状态。Access Token 剩余超过一分钟时复用，进入窗口才刷新。默认内存模式的 `refresh` 仍立即发起 OIDC 刷新 |
| `admission allow`、`admission deny` | 控制本进程的样例业务准入，供验证 Login、Refresh 和 Restore。真实消费者应接入自身业务账号状态 |
| `logout` | 分别输出本进程清空、持久撤销、凭据材料清理、刷新撤销和浏览器退出。任一未确认结果返回失败 |
| `exit` 或输入结束 | 正常释放进程锁，保留已提交的会话，供后续显式恢复 |

`logout:refresh=accepted` 只表示服务受理。中断时显示 `unconfirmed`，不会以浏览器结果代替撤销。无目标时显示 `no-credential` 和浏览器 `skipped`，返回 3。重验和切换保留浏览器上下文，无法验证、取消或业务拒绝均不恢复旧视图。替换本地会话不承诺终止旧的刷新资格。如有这一需求先执行 `logout`。

每次登录建立八小时绝对会话期限，刷新和恢复沿用该截止点。PortableLocal 的退出码 3 也包括无可恢复会话。若返回 `session=reauthentication-required`，停止恢复，保全原状态。目录存在时 `--portable-init` 失败。缺失密钥、解密失败、上下文错配或权限不符时，应由这份样例数据的所有者检查，保留未知对象原件。

样例终身持有会话根的进程锁。恢复材料以 AES-GCM 加密，校验格式、根路径、安装 UUID、profile、Issuer、ClientId、Scope 及完整的 `Binding`。Subject、Refresh Token 与原截止点一起写入加密记录。根密钥保存在同一用户专用目录，安全性由该 OS 账户与文件系统权限保障。同一用户的备份回滚、掉电持久性和产品 Native 迁移不在样例资格内。存储先发布交换中的状态，再调用远端；提交前进程中止时再次启动要求重认证。注销先提交持久撤销，再尝试清理记录和完成远端浏览器回调。若持久撤销未确认，样例仍报告注销失败且旧状态可能恢复。

交换标记提交前中断且原提交仍有效时，可以按原条件恢复。标记已提交但结果未知时保留 `ExchangePending`，兑换后取消或提交失败时可能进入 `Reauthenticate`。这两种状态都禁止重放旧刷新凭据。读取目标失败时不删除未知材料。持久撤销成功而材料清理失败时，重开应读空。刷新撤销未确认和浏览器取消分别处置。

仅在同一获准版本、实例、决定、登记、原始材料、代次和提交状态可核时重开。本版保留 PortableLocal 格式 2，不自动迁移历史状态。换版、换叶、换实例、登记漂移、交换未决或退出未知时，保全原资料并停用，另获准后新建实例、配置和 profile，显式重登。不得覆盖原登记、重放旧凭据或从备份恢复已撤销的会话。

## 仓内样例测试

`tests/DesktopClient.Sample.Tests` 使用合成输入，分项校验传输限制、签名与主体、持久提交、异常中断、进程锁和重开。管道和回环传输检查针对 macOS。源码测试只说明当前源码组合，原件安装、浏览器资格、现场业务和其他平台另验。

### 直接复验本仓源码

此节仅用于开发者完整检出，独立安装请按上文执行。从 Client 仓根启动。准备 .NET SDK 10.0.405、可用的 NuGet 配置文件 `DESKTOP_NUGET_CONFIG` 和只含所需公开依赖的本地源 `PUBLIC_PACKAGES`，两个路径均用绝对路径。无需取得桌面私有包。`tests/DesktopClient.Sample.Tests/VerifySource.targets` 只在显式传入时生效。还原和测试都须传同一导入路径，使用独立空缓存及构建目录。以下命令在仓外新目录中运行 VSTest，避免继承外层工程的测试运行器选择。

```sh
test_dir="$PWD/tests/DesktopClient.Sample.Tests"
project="$test_dir/DesktopClient.Sample.Tests.csproj"
import="$test_dir/VerifySource.targets"
work=$(mktemp -d) || exit 1
cd "$work" || exit 1
export NUGET_PACKAGES="$work/packages" DOTNET_CLI_HOME="$work/cli"
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1
printf '%s\n' '{"sdk":{"version":"10.0.405","rollForward":"disable"}}' > global.json
dotnet restore "$project" --artifacts-path "$work/build" --configfile "$DESKTOP_NUGET_CONFIG" \
  --source "$PUBLIC_PACKAGES" --disable-build-servers -p:NuGetAudit=false \
  -p:CustomAfterMicrosoftCommonTargets="$import" || exit 1
dotnet test "$project" --no-restore --artifacts-path "$work/build" --disable-build-servers \
  -p:CustomAfterMicrosoftCommonTargets="$import"
```

检查 `$work/build/obj` 下 `DesktopClient` 和 `DesktopClient.Sample.Tests` 两份 `project.assets.json`。两者的 `libraries` 中 `Du.Identity.Client.Desktop/` 项均须为 `type: project`，`msbuildProject` 指向 `../../src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj`。项目的版本号与包相同也不能证明使用了原件。确认缓存只含公开依赖、原工程和锁未改。此方式验证源码，不能证明原包可安装。验收同版原件时必须去掉该导入，另用空缓存、原件源、精确引用及完整锁，独立核实还原图和进程实载。
