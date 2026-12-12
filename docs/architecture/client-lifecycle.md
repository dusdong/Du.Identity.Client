# 客户端令牌与会话生命周期

**DuckLake 已正式采用机器客户端首版。D1 的 Desktop SDK 与独立样例已实现，PocketTenant 本地开发候选已回接，正式产品验收按消费方候选取证。**

2026-12-12 复核。

## 1. 设计依据与对象边界

机器客户端首版涵盖 M1 公共机制与 SDK 接入，以及 M2 Onboarding 与机器客户端首版采用。D1 的 SDK 提供交互登录、回调、刷新、退出与会话协调。独立控制台样例演示内存会话和显式 PortableLocal。PocketTenant 候选 B 已在本地消费专题回接冻结开发包。Du.Identity.Workspace 的三平台非生产桌面采用和 PocketTenant 的正式产品验收各有受测输入。[Desktop SDK](../../src/Du.Identity.Client.Desktop/README.md) · [独立样例](../../samples/DesktopClient/README.md) · [PocketTenant 接入](../integration/pockettenant.md) · [Du.Identity.Workspace 联调与采用](../integration/identity-workspace.md)

机器实现提取自 DuckLake 的[SDK 令牌提供器](https://github.com/dusdong/Du.DuckLake.Client/blob/5050e8576a9e4453d71378ae39e04d32c6f1357a/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs)和[Onboarding 提供器](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/src/Du.DuckLake.Onboarding/Adapters/OAuthClientCredentialsTokenProvider.cs)。第 3–8 节保留 D1 的行为设计与验收条件，适用于桌面组件、独立样例及声明采用范围的产品。机器阶段按 M1/M2 的条件判断。

D1 的原始研究输入来自 PocketTenant 的协议、会话状态机和持久化实现。 [协议实现](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentityProtocol.cs) · [会话状态机](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentitySession.cs) · [持久化协议](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/Hosting/PocketTenant.Lifecycle/DesktopSessions/NativeDesktopSessionStore.cs)

需要区分四类状态：

- **机器凭据与令牌缓存**：受控读取 Client Secret，按客户端配置和 scope 申请、缓存访问令牌，不是用户登录会话。
- **单次交互协议状态**：一次登录的 state、nonce、PKCE verifier 和回调关联，操作完成或取消后终止。
- **长期客户端会话**：主体、访问令牌、刷新令牌、有效期和恢复所需信息，按明确后端保存。
- **产品业务状态**：业务用户是否有效、资源权限、当前 profile 和产品 UI，由消费者维护。

D1 用于隔离异步操作的“会话操作代次”与安装/profile 的资源代次不同。切换、注销或销毁操作实例后，旧操作的结果不得写回新会话。

## 2. M1/M2：机器客户端令牌生命周期

SDK 的 `ClientCredentialsAccessTokenProvider` 使用公共 Basic 路径处理请求、响应、到期和并发。Onboarding 通过公共表单路径发送每次请求，产品适配器负责读取凭据、校验精确 scope 并计算绝对到期时间。两个入口的业务授权均由产品负责。 [机器客户端正式采用](../development/machine-client.md#m2-正式采用)

机器客户端行为包括：

- 从产品提供的受控入口取得凭据，按当前客户端配置向可信服务请求令牌。
- 保留 SDK 的 scope 规范化、到期前重取和并发合并语义；保留 Onboarding 的严格 scope 校验。不同策略不能在合并时被无意放宽。
- 缓存仅属于明确的服务、客户端身份和授权范围；配置或凭据变化后，旧请求结果不得混入新上下文。
- 令牌过期后重新执行 Client Credentials 申请，不引入用户 Refresh Token、浏览器或长期登录恢复。
- 明确处理取消、超时、协议拒绝和无效响应，错误及默认字符串表示不泄露凭据、令牌和原始响应。
- 获取新令牌不授权公共库自动重放任意业务请求；资源 API 继续执行自己的业务授权。

隔离消费入口连接明确版本的独立 Host，融入 M1/M2 的实际接入；DuckLake 环境满足时无需重复整套 Du.Identity.Workspace 验证。首版出口按 M1 + M2 判断，不要求先通过下面的 D1 桌面场景。

## 3. D1：登录

1. 产品提供可信 Issuer、ClientId、精确回调、scope、隔离上下文和浏览器适配。
2. 公共客户端取得并检查协议元数据，创建一次性的关联状态，按 Code + S256 PKCE 发起登录。
3. 桌面适配接收本次回调，检查地址、关联状态、期限和单次消费条件；取消和超时终止本次操作。
4. 协议库处理响应并验证身份结果。ID Token 的签名、Issuer、Audience、nonce 等校验与访问令牌的资源服务端验证分别承担责任；不能将“解析出 JWT 字段”视为认证成功。
5. 产品检查业务准入。PocketTenant 的业务用户检查应在本步骤保留，不能因为公共协议成功而跳过。
6. 仅在操作仍属于当前上下文且业务准入通过时，提交并对产品公开会话。

桌面 public Client 不持有客户端秘密。Web confidential 和机器客户端使用各自受控凭据入口，不能通过一个隐含模式将秘密交给桌面应用。身份结果、凭据和原始协议响应不进入普通日志或 UI 调试输出。

## 4. D1：浏览器与回调生命周期

桌面模块的 `DesktopLoopbackBrowser` 使用 Kestrel 提供 loopback 回调。监听器、取消源和浏览器操作随本次交互管理。接收器只处理本次允许的路径和有限请求，拒绝错误关联、重复回调以及非预期响应形式。监听失败不能显示为登录成功。

loopback 的本机 HTTP 回调与身份服务的 HTTPS Issuer 是不同用途。保留产品约定的精确回调，不把它扩展为任意地址，也不关闭 HTTPS 证书校验。产品提供返回提示文案，公共组件不硬编码 PocketTenant 导航。早期实现来源见[PocketTenant 浏览器接收器](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopLoopbackBrowser.cs)。

正常完成、取消、超时、窗口关闭和应用退出都应释放对应监听资源。可恢复的产品会话与一次登录监听器分别处理；关闭监听器不能被解释为远端退出成功。

## 5. D1：刷新与并发

刷新以当前会话和隔离上下文为边界。同一会话需要协调并发请求，避免多个调用方同时消费可轮换的刷新令牌。`DesktopSessionCoordinator` 实现串行刷新、持久化协调和操作代次检查。

刷新过程须满足：

- 发起前记录会话操作代次、Issuer、ClientId 和 Subject。
- 校验协议结果及主体连续性，再执行产品业务准入。
- 提交前重新确认上下文仍然有效；注销、切 profile 或销毁之后返回的结果丢弃。
- 按协议结果更新访问令牌和刷新令牌，保持产品允许的绝对会话期限。
- 受保护持久化与内存状态保持可解释的提交顺序；写入失败不得宣称已完成可恢复保存。

机器 Client Credentials 的到期续用是重新申请访问令牌，不与用户 Refresh Token 会话混为一体。缓存只能在明确的客户端配置和授权范围内共享。产品 API 调用也不能因获取新令牌而被公共库不加区分地自动重放。

## 6. D1：重启恢复

恢复从显式存储后端读取候选会话，并检查产品/安装隔离、profile、Issuer、ClientId、Subject 和期限。不同上下文之间不得仅凭相同邮箱或文件名恢复。

读取和解密成功只说明持久化数据可用。公共客户端仍需完成适用的令牌刷新或有效性处理，产品重新执行业务准入后，才公开恢复成功。服务暂时不可达时不直接进入已授权状态；是否保留受保护材料用于后续重试，应区别于永久失效和已注销状态。

缺失根密钥、存储损坏、撤销标记、上下文不匹配和无法确认的持久化状态必须给出明确结果。普通恢复不得自动创建新根密钥、初始化身份服务、重建账号或猜测另一个 profile。[存储契约](credential-storage.md)

## 7. D1：注销、关闭与迟到结果

注销首先使本机当前会话不可用并隔离旧异步操作；随后按明确顺序持久化注销状态和清理会话材料，再处理适用的远端退出。清理和远端退出分别报告结果，远端失败不得恢复本机授权态。

如果持久化注销失败，必须报告未完成的部分，不能同时承诺“下次启动绝不会恢复”。实现应提供可验证的失败关闭处理，使未确认状态不会静默当作有效会话。PocketTenant 原有的撤销标记、分片清理及操作代次机制是该设计的研究输入。

正常关闭应用可以按产品合同保留恢复材料，但须停止当前操作和监听资源。显式注销与正常关闭具有不同含义。本地注销也不等于撤销所有设备、所有客户端或所有已签发访问令牌；远端会话与令牌失效仍遵循服务端契约。

当前主线的 `InvalidateAsync` 发起本地失效和存储清理，`SignOutAsync` 在本地清理后发起浏览器注销。退出回调验证精确地址与 state。PocketTenant `.7` 专题另外验证刷新令牌撤销及独立结果，状态见[产品接入](../integration/pockettenant.md#专题-preview7-的增强注销)。[本地协调](../../src/Du.Identity.Client.Desktop/DesktopSessionCoordinator.cs) · [浏览器协议](../../src/Du.Identity.Client.Desktop/DesktopOidcClient.cs)

## 8. D1：必须保留的行为检查

| 场景 | 可观察结果 |
| --- | --- |
| 错误 state、nonce、Issuer 或回调 | 本次登录拒绝，无可用会话 |
| 同一会话并发刷新 | 协调请求，只有仍有效的结果可以提交 |
| 刷新途中注销或切换 profile | 迟到结果不能恢复旧身份或覆盖新状态 |
| 令牌刷新成功，业务用户已禁用 | 产品拒绝业务准入 |
| 正常关闭后重启 | 在隔离、期限及业务检查通过后恢复 |
| 注销后重启 | 已完成的注销状态不能恢复为授权会话 |
| 回调取消、超时或进程退出 | 释放对应监听，不遗留可接受旧响应的入口 |

上表用于 D1 的三平台原生桌面接入。M1/M2 按机器客户端范围验证，详见[验收标准](../quality/acceptance.md)。产品 API 按每次访问执行自身业务授权。组件、样例、开发回接和正式产品现场分别按实际输入登记。阶段状态见[路线图](../product/roadmap.md)与[ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md)，桌面接入见[PocketTenant 指南](../integration/pockettenant.md)。

## 源码入口与数据流

机器 Basic 调用从 `MachineTokenClient.GetAccessTokenAsync` 进入，以固定 Client 上下文与标准化 scope 选缓存槽。有效期不足时在该槽内协调并发，经 `HttpClient` 走公开令牌端点并解析响应。PostBody 按次取凭据并发送，产品处理是否重试和有效期策略。

Desktop 登录通过 `DesktopOidcClient`、系统浏览器和精确 loopback 路径返回，协议结果先校验，再由 `DesktopSessionCoordinator` 通过注入的协议、时钟和存储协调发布。协调器分别串行化刷新和持久化，代次避免注销后的旧结果提交。样例的 PortableLocal 承担文件和进程租约，业务准入由宿主提供。

- 证据见 [机器实现](../../src/Du.Identity.Client/MachineTokenClient.cs)、[桌面协议](../../src/Du.Identity.Client.Desktop/DesktopOidcClient.cs)、[回调](../../src/Du.Identity.Client.Desktop/DesktopLoopbackBrowser.cs)、[会话协调](../../src/Du.Identity.Client.Desktop/DesktopSessionCoordinator.cs)、[存储接口](../../src/Du.Identity.Client.Desktop/DesktopSessionContracts.cs)、[样例存储](../../samples/DesktopClient/PortableSessionStorage.cs)。
