# 机器客户端开发与消费

目标框架为 .NET 10。M1 的提取输入为 DuckLake SDK `f2f2c7699766a704160053746a56a213e8f777e0`，对应公共包 `0.1.0-preview.1`。M2 的公共包 `0.1.0-preview.2` 增加逐次表单认证，已随 SDK 和 Onboarding 完成正式组合采用。协议使用 BCL HttpClient 和 System.Text.Json。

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

源码通过后，沿用下方本地打包和隔离还原入口，从确切修订产生新预发布原件。在临时目录复制测试项目及用例，将副本中的 `ProjectReference` 改为精确版本的 `Du.Identity.Client` 包引用。显式将公共包 ID 映射到临时源，其他测试依赖沿用允许的依赖源。用 `dotnet restore --configfile` 指定该配置，分配新缓存并停用 HTTP 缓存。按下方的摘要校验方式比较安装包与新候选，再运行已还原的测试项目，复用同一个内存 handler 用例。冻结包样例的版本、摘要与历史结果继续用于 M2。公共原件的仓库、提交、包 ID、版本和 SHA-256 交给 DuckLake SDK 候选按实际传递依赖验证。跨仓任务在 SDK 的 `normalize-basic-token-response-errors` OpenSpec 维护。

## 逐次读取凭据与表单认证

```csharp
var response = await MachineTokenClient.RequestWithPostBodyAsync(
    httpClient, tokenEndpoint, clientId, currentClientSecret, configuredScopes, cancellationToken);
```

传入配置为禁用自动重定向且没有默认 Authorization 的 HttpClient，由宿主负责传输、凭据来源、scope 集合校验和客户端释放。每次调用都会以 `client_secret_post` 请求令牌，保留传入的 scope 顺序，不缓存或合并调用。结果的 `Value` 是原始令牌，`ExpiresInSeconds` 保留响应中的整型秒数，缺失时为 `null`。由消费方决定如何使用这些秒数。缺失或空白令牌、无效有效期、端点拒绝、网络失败和超时均使用脱敏的 `MachineAuthenticationException`。HTTP 拒绝仅报告状态码。调用方取消继续传播取消语义。

当端点约定使用 `client_secret_post` 且调用方需要按次传入凭据时，使用此静态入口。DuckLake Onboarding 在一次命令运行中为两个管理面各创建一个 Provider，每次取令牌时读取该管理面的凭据。Identity Admin 校验由 `identity.admin.clients.read` 和 `identity.admin.clients.write` 组成的一个固定集合，DuckLake Provisioner 校验由 `ducklake.provision` 组成的一个固定集合。公共样例的 `--post-body` 模式也只调用此入口一次。

如需限制收到响应头之后的读取时间，为整个调用设置带截止时间的取消令牌。

## 独立验证

### 本地源码开发

从独立仓根构建或运行组件测试。本地 pack 可检查当前源码的产物和版本布局，输出放在独立的开发包目录。

```sh
dotnet test Du.Identity.Client.slnx -c Release
dotnet pack src/Du.Identity.Client -c Release -o artifacts/dev-feed
```

### 隔离消费 M2 冻结包

M2 使用 `Du.Identity.Client 0.1.0-preview.2`，打包源码为 `d5abbc769c8f74a3308d4e7c0c00138f623c70c5`，冻结 SHA-256 为 `4586f1bff675599fd8d23f99689d5e0e406655a25423c22dbe4c26478177c74b`。从本轮归档后验收保全原件取得，或取 SDK 固定打包提交随仓保存的逐字节副本。两种来源均按同一摘要验收。冻结交付使用原件字节，本地重打的同版本包仅用于开发。[归档后固定组合](https://github.com/dusdong/Du.DuckLake.Workspace/blob/5cf7edc3d3ec661a47cd3cecae18004b69a23520/docs/acceptance/machine-client-m2-postarchive-20261202/README.md) · [SDK 固定树中的公共包副本](https://github.com/dusdong/Du.DuckLake.Client/blob/d4ea089929fb41f7b7f53bb83ecab1c5ab14419c/tests/fixtures/frozen-identity-client/Du.Identity.Client.0.1.0-preview.2.nupkg)

从独立仓根执行。将 `frozen_identity_client` 设为已取得原件的路径。样例项目精确引用 `[0.1.0-preview.2]`，下列命令使用新建本地源和缓存，分别校验源文件和实际还原的包。 实际样例将 `identity.invalid` 和示例身份替换为已获授权的测试端点和注册项，由宿主提供 `MACHINE_CLIENT_SECRET`。成功输出仅包含有效期。[样例项目](../../samples/MachineClient/MachineClient.csproj)

```sh
(
  set -eu
  preview_test_root="$(mktemp -d)"
  trap 'rm -rf -- "$preview_test_root"' EXIT
  mkdir "$preview_test_root/feed"
  package_name='Du.Identity.Client.0.1.0-preview.2.nupkg'
  expected_sha256='4586f1bff675599fd8d23f99689d5e0e406655a25423c22dbe4c26478177c74b'
  cp "$frozen_identity_client" "$preview_test_root/feed/$package_name"
  printf '%s  %s\n' "$expected_sha256" "$preview_test_root/feed/$package_name" | shasum -a 256 -c
  dotnet restore samples/MachineClient --source "$preview_test_root/feed" --packages "$preview_test_root/cache" --no-http-cache
  installed="$preview_test_root/cache/du.identity.client/0.1.0-preview.2/du.identity.client.0.1.0-preview.2.nupkg"
  printf '%s  %s\n' "$expected_sha256" "$installed" | shasum -a 256 -c
  dotnet run --project samples/MachineClient --no-restore -- https://identity.invalid/connect/token example-client example.read
  dotnet run --project samples/MachineClient --no-restore -- --post-body https://identity.invalid/connect/token example-client example.read
)
```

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
