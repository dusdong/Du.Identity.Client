# 机器客户端开发与消费

当前开发和验证只用[统一机器候选](sdk-delivery.md#统一机器候选)对应的最新有效源码与最新候选。下文旧版打包及采用记录只供追溯。

目标框架为 .NET 10。M1 的提取输入为 DuckLake SDK `f2f2c7699766a704160053746a56a213e8f777e0`，对应公共包 `0.1.0-preview.1`。M2 的公共包 `0.1.0-preview.2` 增加逐次表单认证，已随 SDK 和 Onboarding 完成正式组合采用。协议使用 BCL HttpClient 和 System.Text.Json。

## 技术栈与构建输入

机器和 Desktop SDK 目标为 C# / `net10.0`。机器库使用 .NET 的 `HttpClient`、JSON 和并发原语。Desktop 包直接依赖 Duende.IdentityModel.OidcClient 7.1.0、System.IdentityModel.Tokens.Jwt 8.22.0 和 ASP.NET Core 共享框架。源码通过各项目 NuGet 引用与 `Du.Identity.Client.slnx` 构建。桌面样例持有自己的 NuGet 锁文件，机器与桌面样例各自声明精确包版本。

独立检出没有根 `global.json`。统一本地源码入口为仓根的 `dotnet build Du.Identity.Client.slnx -c Release`，测试矩阵见[验收范围](../quality/acceptance.md#当前源码验证入口)。包归档经仓内 MSBuild 目标与 Python 工具处理。运行地址、ClientId、scope、凭据或桌面端点由调用方输入，样例读公开配置并通过受控输入交付敏感内容。

[解决方案](../../Du.Identity.Client.slnx)、[机器项目](../../src/Du.Identity.Client/Du.Identity.Client.csproj)、[Desktop 项目](../../src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj)、[打包目标](../../eng/PackArchive.targets)、[桌面锁](../../samples/DesktopClient/packages.lock.json)。

## 固定身份与 Basic

```csharp
using Du.Identity.Client;

using var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
var client = new MachineTokenClient(() => new HttpClient(handler, disposeHandler: false),
    tokenEndpoint, clientId, clientSecret, TimeSpan.FromMinutes(1));
var token = await client.GetAccessTokenAsync(["ducklake.provision"], cancellationToken);
```

宿主提供 HTTPS 端点、身份和秘密。工厂为每次取令牌创建可释放的 HttpClient，可以复用底层 handler。实例绑定构造时的配置，轮换凭据或更换端点时替换整个实例。每个实例按规范化 scope 缓存，独立等待者可取消。首次请求失败后释放等待者，下次可重新获取。进入提前到期窗口时重新发送 Basic client_credentials 请求。MachineAccessToken 提供 Value 和 ExpiresAt；业务层自行决定授权、请求发送和重试。

长驻的 `MachineTokenClient` 实例适合复用配置中固定的 scope 集合。`GetAccessTokenAsync` 会丢弃空白项，去除首尾空白，再按 ordinal 去重和排序。同一集合共用一个令牌缓存项和刷新门。每个新键都会建立缓存项并随实例保留，令牌到期只触发刷新。避免把每次业务请求产生的任意 scope 组合传给长驻实例。DuckLake SDK 的默认 Provider 在每个 DI 容器内是单例，内部持有一个 `MachineTokenClient`，其 Bearer handler 从 `IOptions<DuckLakeClientOptions>.Value.Scopes` 传入这一容器配置的一个固定集合。公共命令行样例从本次参数读取一个集合，每次运行仅获取一次令牌。

MachineAuthenticationException 提供可空的 StatusCode、Error 和 ErrorDescription。超时转换为认证异常，调用方取消传播 OperationCanceledException。标准 OAuth 拒绝码可读，端点提供的描述统一替换为 [REDACTED]。宿主不得记录请求凭据或令牌。

### Basic 成功响应字段错误

2026-12-03 的 macOS .NET 10 内存 handler 探查使用本页 M2 冻结的公共包 `0.1.0-preview.2`。当成功响应含带非法 Unicode 转义的 `access_token` 和整数有效期时，Basic 抛出 `InvalidOperationException`，PostBody 抛出 `MachineAuthenticationException`。SDK `0.1.0-preview.23` 对公共认证异常的适配可从 M2 源码核对。 [M2 SDK 适配器](https://github.com/dusdong/Du.DuckLake.Client/blob/d4ea089929fb41f7b7f53bb83ecab1c5ab14419c/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs)

`0.1.0-preview.3` 源码将 Basic 成功响应中的 `access_token` 或 `expires_in` 解码失败转换为 `MachineAuthenticationException`。异常使用固定消息和实际 HTTP 状态，`Error`、`ErrorDescription` 及 `InnerException` 均为空。Basic 支持正且有限的数字和数字字符串有效期，受绝对到期上界限制。响应字段无效时释放刷新门，下一次同 scope 请求重新取令牌。PostBody 的输入及有效期约定见下节。

`MachineTokenClientTests.Invalid_response_is_structured_and_does_not_enter_cache` 覆盖两个字段的解码失败、状态、安全字段、脱敏和同一实例同 scope 的恢复。`Client_factory_failure_is_propagated` 验证调用方工厂抛出的 `InvalidOperationException` 原样传播。macOS .NET 10 Release 源码测试 44 项通过，覆盖正常、拒绝、调用方取消、超时、并发及 PostBody。 [Basic 测试入口](../../tests/Du.Identity.Client.Tests/MachineTokenClientTests.cs) · [PostBody 测试入口](../../tests/Du.Identity.Client.Tests/PostBodyTokenTests.cs)

源码通过并另获授权后，按[交付规则](sdk-delivery.md)从确切修订产生新预发布原件。在临时目录复制测试项目及用例，将副本中的 `ProjectReference` 改为精确版本的 `Du.Identity.Client` 包引用。显式将公共包 ID 映射到临时源，其他测试依赖沿用允许的依赖源。用 `dotnet restore --configfile` 指定该配置，分配新缓存并停用 HTTP 缓存。按下方的摘要校验方式比较安装包与新候选，再运行已还原的测试项目，复用同一个内存 handler 用例。冻结包样例的版本、摘要与历史结果继续用于 M2。公共原件的仓库、提交、包 ID、版本和 SHA-256 交给 DuckLake SDK 候选按实际传递依赖验证。跨仓任务在 SDK 的 `normalize-basic-token-response-errors` OpenSpec 维护。

## 逐次读取凭据与表单认证

```csharp
var response = await MachineTokenClient.RequestWithPostBodyAsync(
    httpClient, tokenEndpoint, clientId, currentClientSecret, configuredScopes, cancellationToken);
```

每次调用使用调用方提供的凭据，以 `client_secret_post` 提交并保留 scope 顺序。调用方提供禁用自动重定向且没有默认 Authorization 的 HttpClient，负责传输、凭据来源、scope 准入和客户端释放。调用之间没有缓存或并发合并。

从 `0.1.0-preview.4` 开始，PostBody 只读取最多 65,537 字节；成功正文最大为 65,536 字节，顶层字段必须唯一。访问令牌 `Value` 保持原样，`ExpiresInSeconds` 保留原始整数，缺失时为 `null`。可选 `TokenType` 和 `Scope` 存在时必须为字符串。只通过 `HasRefreshToken` 报告 `refresh_token` 字段是否存在，字段值不返回。DuckLake 按原规则使用可选秒数；PocketTenant 另外校验令牌、Bearer、scope、正有效期和 refresh_token 字段缺失。

普通 PostBody 重载接收成功 HTTP 状态；PocketTenant 使用传入 `HttpStatusCode.OK` 的重载，在读取正文前拒绝其他状态。解析、HTTP 拒绝、网络和超时错误均使用脱敏的 `MachineAuthenticationException`。HTTP 拒绝只报告状态，调用方取消保留取消语义。Basic 缓存入口继续采用原有效期和认证规则。

PocketTenant 候选 B 的两份已验收开发包从本仓固定提交的普通 Git 归档重建。归档内的机器包 README 保留最初打包的字节。针对这两份开发包，程序集和 NuGet 内嵌的源码元数据继续使用原打包基线 `6f66088797ae2a06335424b8bcb178a10a849c50`。实际冻结的源码提交与打包基线分别由产品来源记录登记。

调用前将 `client_root` 指向解开的归档，将 `candidate` 指向新建的仓外私有绝对目录。机器包用 .NET SDK 10.0.404，桌面包用 .NET SDK 10.0.401。可通过各自的 `global.json` 确定命令执行目录的 SDK。检查 `dotnet --version` 后运行相应的打包命令。

```bash
base=6f66088797ae2a06335424b8bcb178a10a849c50
machine=Du.Identity.Client.0.1.0-preview.4.nupkg
desktop=Du.Identity.Client.Desktop.0.1.0-preview.2.nupkg
mkdir "$candidate/feed"

# SDK 10.0.404
dotnet pack "$client_root/src/Du.Identity.Client/Du.Identity.Client.csproj" -c Release \
  -p:UseArtifactsOutput=true "-p:ArtifactsPath=$candidate/machine" \
  -p:ContinuousIntegrationBuild=true \
  "-p:CustomBeforeMicrosoftCommonTargets=$client_root/eng/PackArchive.targets" \
  "-p:ArchiveRoot=$client_root" "-p:SourceRevisionId=$base" "-p:RepositoryCommit=$base" \
  "-p:PathMap=$client_root=/_/source%2C$candidate/machine=/_/build" -o "$candidate/machine-raw"

# SDK 10.0.401
dotnet pack "$client_root/src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj" -c Release \
  -warnaserror -p:UseArtifactsOutput=true "-p:ArtifactsPath=$candidate/desktop" \
  "-p:CustomBeforeMicrosoftCommonTargets=$client_root/eng/PackArchive.targets" \
  "-p:ArchiveRoot=$client_root" "-p:SourceRevisionId=$base" "-p:RepositoryCommit=$base" \
  "-p:PathMap=$candidate/desktop=/_/build" -o "$candidate/desktop-raw"

python3 -B "$client_root/eng/normalize-desktop-package.py" --package-id Du.Identity.Client \
  "$candidate/machine-raw/$machine" "$candidate/feed/$machine"
python3 -B "$client_root/eng/normalize-desktop-package.py" \
  "$candidate/desktop-raw/$desktop" "$candidate/feed/$desktop"
shasum -a 256 "$candidate/feed/$machine" "$candidate/feed/$desktop"
```

机器包的 SHA-256 为 `3dc41d194a1d05a2a34b05badcdf2945a128a39c1dbfefe3978ef54cf186bff8`，桌面包为 `d3980150cf2218fa36e6a52fef7bdd7a8a2dfe3cc11906ba3df986e5e7b27bf8`。

### 公共包许可

自机器包 `0.1.0-preview.6`、桌面包 `0.1.0-preview.4` 起，两个客户端项目的自有代码使用 MIT 许可。两个项目通过 `PackageLicenseExpression` 声明 `MIT`，并各自在 NuGet 包的根目录携带同一份 [LICENSE](../../src/LICENSE)。第三方依赖沿其各自的许可及版权声明。打包后可检查两份 `.nuspec` 的许可表达式，并与源码逐字节核对包内 `LICENSE`。

## DuckLake 当前采用

12 月 5 日正式组合固定机器包 `0.1.0-preview.8`（本仓 `5f939381f6933f720b64d9aa537bae471fe34079`），原件 SHA-256 为 `095318bd14f11ea62d86b2fdaff6ccc34b005fa7c9a958b7417a9f7f57677920`。SDK `0.1.0-preview.26` 使用该包的精确引用，Du.DuckLake.Workspace 选择 macOS 的 SDK `package` 原件。GitHub 的 Linux ARM64 SDK 场次使用自己的选包回执。PocketTenant 候选使用的 `preview.6` 和 `preview.7` 按各自来源保留。[SDK 输入声明](https://github.com/dusdong/Du.DuckLake.Client/blob/dce8be4c3fd806ebf2d4c5f4c73c17cf00914972/eng/identity-client-input.json) · [Du.DuckLake.Workspace 正式采用](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md) · [配对选包](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/sdk-package-selection.json)

[TODO] Windows 机器令牌仍待独立验证。12 月 5 日 Windows ARM64 的 69 项适用测试覆盖 ControlStore 与 NTFS。桌面包的登录、系统回调和会话存储由 PocketTenant 等实际消费者验收。

## M2 正式采用

DuckLake SDK 延续 Basic 认证、scope 规范化和缓存。Onboarding 的 Identity Admin 与 DuckLake Provisioner 使用同一个公共表单接口，各自按次读取对应凭据并校验精确 scope 集合。两个管理面按配置顺序发送 scope，收到响应后由 Onboarding 根据有效期计算绝对到期时间。

| 冻结包 | 打包源码提交 | SHA-256 |
| --- | --- | --- |
| `Du.Identity.Client 0.1.0-preview.2` | `d5abbc769c8f74a3308d4e7c0c00138f623c70c5` | `4586f1bff675599fd8d23f99689d5e0e406655a25423c22dbe4c26478177c74b` |
| `Du.DuckLake.Client 0.1.0-preview.23` | `d4ea089929fb41f7b7f53bb83ecab1c5ab14419c` | `a52417ce898290c4fa0b92aff423b86ef0fd61c9ccc4a35f3d2a1f0cae69d1bc` |

SDK 包精确依赖公共包 `[0.1.0-preview.2]`。Workspace 的 gitlink 固定两份打包源码，隔离安装核对两份原始包的字节。SDK 的独立交付回执保存在后续提交 `d7c293c6c2745b09403fe164f4f6006fee0d8350`。 [SDK 独立交付回执](https://github.com/dusdong/Du.DuckLake.Client/blob/d7c293c6c2745b09403fe164f4f6006fee0d8350/docs/releases/ducklake-client-0.1.0-preview.23.md)

正式 W-R 与 W-A 均通过 18/18，Onboarding 专项通过 83/83。受测 Workspace 检查点为 `f91fbcf732894471cf5a1fbd997c2c5c79a17393`，正式证据提交为 `7d89b20dbcba6fdcd811aa2738146533fca1bee0`，默认分支采用回执见 `3efa6028aa36a9e4e958596b0245d07c3aff9c55`。 [正式验收与采用证据](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/README.md) · [正式采用声明](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/eng/identity-service-adoption.json)

Barn Linux ARM64 和 macOS ARM64 客体各通过公共源码 34/34 和受信 HTTPS 5/5，并核对两份安装包摘要。Windows NTFS 的 69 个适用用例用于正式 W-A 的独立平台校验。Windows 机器令牌路径仍待独立验证。 [Barn 平台回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-candidate/README.md#barn) · [独立原件等价性](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/independent-input-equivalence.json)

## M1 正式采用

DuckLake SDK `0.1.0-preview.22` 已正式采用独立公共包 `Du.Identity.Client 0.1.0-preview.1`，复用下节记录的公共包原件。受测 Workspace 为 `fd1c857bfaa017aef4306f107f14339be6f80c25`，W-R 18/18、适用源码测试 1124/1124，W-A 回读 18/18。固定组合的 SDK 经受信 HTTPS 向真实 Identity Host 取令牌，再调用 DuckLake API，双 Origin 用例通过 1/1。[正式验收与采用证据](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9b42f526806ea539e292605fe3c2d8443d88661c/docs/acceptance/machine-client-m1-formal/README.md)

Barn Linux ARM64 和 macOS ARM64 客体各通过公共源码测试 10/10 和 HTTPS 机器令牌测试 2/2，两份安装包均与正式采用原件一致。Windows NTFS 回执用于 W-A 的独立平台覆盖。[Barn 平台原始回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9b42f526806ea539e292605fe3c2d8443d88661c/docs/acceptance/machine-client-m1-review-fix/barn/evidence.json)

## 2026-12-02 初版候选回读

| 输入 | 实际版本或提交 |
| --- | --- |
| 公共库打包源码 | `ef90ae5aae1867ad3e5c9ebd0e62b3ae391d3034` |
| 公共库包 SHA-256 | `93fdee3c836fb308aa09b97504105ccc6bb399e6f0fd630bc6899979c235f755` |
| 首个消费 SDK | `2c455a40d43ed13088a6e03bcbd0ae69b969998b` |
| Identity Host | `c7ff8d0a0e3dc727853e8905f002bd469a825620` |
| Workspace 受测输入 | `01a2dc594e794f21845cbf0fe3728f4944a41d2d` |

物理 macOS ARM64 的独立测试通过 10/10。Linux ARM64 容器在无外网环境中通过 10/10，并从隔离源安装此包，以容器内临时受信 CA 完成 HTTPS 取令牌。SDK 经真实 Identity Host 调用 DuckLake Provisioning API 通过 1/1。Linux、Windows 物理机结果待补。此文档回填在打包之后。

[Workspace 初版候选记录](https://github.com/dusdong/Du.DuckLake.Workspace/blob/13efe88f9e5ace736733d84f31fb9ab3d53866e3/docs/acceptance/machine-client-m1/README.md)
