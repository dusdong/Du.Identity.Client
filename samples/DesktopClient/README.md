# DesktopClient 独立 Console

样例用 .NET 10 和开发验证包 `Du.Identity.Client.Desktop 0.1.0-preview.13`，通过默认系统浏览器登录、向令牌端点即时刷新，并通过浏览器请求远端退出。请准备受信的非生产 Du.Identity HTTPS Host，核对已登记的 DesktopPublic 客户端允许 authorization code、PKCE、refresh token 和撤销端点。

该操作说明对应样例的 `[0.1.0-preview.13]` 精确包引用和锁。仅限本机 Workspace 受控安装与构建验证，以下服务运行说明只供另行授权的联调参考。

## 准备包源

本轮仅本地开发验证。向隔离源放入与锁文件对应的桌面构建包 `Du.Identity.Client.Desktop.0.1.0-preview.13.nupkg`，SHA-256 为 `30b1221c208065d29e5dc8d98f78f4cb1036d0555f8bcb1b9304584195db8237`。在本次的 NuGet.Config 里把该 ID 精确映射到隔离源，其他依赖映射到 NuGet.org。将环境变量 `NUGET_PACKAGES` 指向本次新建的空缓存，`DESKTOP_NUGET_CONFIG` 指向此配置。在样例目录执行：

```sh
dotnet restore DesktopClient.csproj --configfile "$DESKTOP_NUGET_CONFIG" --no-http-cache --locked-mode
dotnet build DesktopClient.csproj --configuration Release --no-restore
```

还原后核对缓存里的 nupkg 和本次开发包 SHA-256 相同。ASP.NET Core 共享框架随 .NET 10 Web 运行时提供。

## 配置与运行

以下是配置格式示例。把 `identity.example`、公开 Client ID、Scope、各端点及回环地址替换成核对后的登记值，写入本次专用的 JSON 文件。Issuer 使用规范的 HTTPS origin 根路径并保留结尾斜杠。四个端点与 Issuer 同源，并与服务发现结果一致。两个回调都使用 `127.0.0.1`、同一个非特权端口和不同的精确路径。Scope 包含 `openid` 和 `offline_access`，业务 Scope 按实际登记选取。可省略 `BrowserTimeout`，默认两分钟，上限五分钟。

```json
{
  "Issuer": "https://identity.example/",
  "ClientId": "desktop-example",
  "Scope": "openid offline_access",
  "AuthorizeEndpoint": "https://identity.example/connect/authorize",
  "TokenEndpoint": "https://identity.example/connect/token",
  "RevocationEndpoint": "https://identity.example/connect/revocation",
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

PortableLocal 使用和上文相同的开发验证包及公开 OIDC 配置。它是新安装/profile 的独立样例。首次使用前，创建一个仅当前账户可以访问的父目录，再选一个尚不存在的子目录作为会话根。Unix 父目录权限为 `0700`，从文件系统根到会话根的路径必须使用真实目录。Windows 在当前用户拥有的父目录上禁用 ACL 继承，给予当前用户 FullControl，并让子目录和文件继承该规则。样例要求专用本地文件系统，例如 APFS、NTFS 或 ext4。

另外创建上下文 JSON，用新生成的 UUID 和本次 profile 名。示例中的根路径须换成上述子目录的绝对路径。应保留这份设置供后续启动使用。

```json
{
  "Root": "/absolute/private-parent/new-session",
  "InstallationId": "34c61cb7-9188-42b3-872c-5c5f5842462c",
  "Profile": "desktop-example"
}
```

```sh
dotnet bin/Release/net10.0/DesktopClient.dll "$DESKTOP_CLIENT_CONFIGURATION" --portable-init "$DESKTOP_PORTABLE_CONTEXT"
dotnet bin/Release/net10.0/DesktopClient.dll "$DESKTOP_CLIENT_CONFIGURATION" --portable-local "$DESKTOP_PORTABLE_CONTEXT"
```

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

每次登录建立八小时绝对会话期限，刷新和恢复沿用该截止点。PortableLocal 的退出码 3 也包括无可恢复会话。若返回 `session=reauthentication-required`，在同一个可核验上下文用 `login` 建立新会话。目录存在时 `--portable-init` 失败。缺失密钥、解密失败、上下文错配或权限不符时，应由这份样例数据的所有者检查，保留未知对象原件。

样例终身持有会话根的进程锁。恢复材料以 AES-GCM 加密，校验格式、根路径、安装 UUID、profile、Issuer、ClientId 和 Scope。Subject、Refresh Token 与原截止点一起写入加密记录。根密钥保存在同一用户专用目录，安全性由该 OS 账户与文件系统权限保障。同一用户的备份回滚、掉电持久性和产品 Native 迁移不在样例资格内。存储先发布交换中的状态，再调用远端；提交前进程中止时再次启动要求重认证。注销先提交持久撤销，再尝试清理记录和完成远端浏览器回调。若持久撤销未确认，样例仍报告注销失败且旧状态可能恢复。

## 样例测试

用上一节的隔离 NuGet 源从 Client 仓根运行下列命令。夹具生成合成凭据，并启动独立的 .NET 进程测试操作系统权限、锁和重启。可在 macOS、Windows、Linux 上分别执行。每个平台的独立输出才说明该平台实际执行过样例。

```sh
dotnet restore tests/DesktopClient.Sample.Tests/DesktopClient.Sample.Tests.csproj --configfile "$DESKTOP_NUGET_CONFIG"
dotnet test tests/DesktopClient.Sample.Tests/DesktopClient.Sample.Tests.csproj -c Release --no-restore \
  --logger 'trx;LogFileName=portable-session.trx' --results-directory "$DESKTOP_TEST_OUTPUT"
```
