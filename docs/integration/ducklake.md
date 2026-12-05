# DuckLake 首版机器客户端接入

DuckLake SDK 和 Onboarding 已正式采用机器客户端首版。SDK 使用 Basic 认证，Onboarding 的 Identity Admin 与 DuckLake Provisioner 使用逐次表单认证。 [固定源码与包](../development/machine-client.md#m2-正式采用) · [正式采用回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/README.md)

归档后正式采用记录可从 DuckLake Workspace `0b3685bc` 回读。该修订的服务来源声明固定独立服务 `10a2676d`。SDK 和 Onboarding 使用公共客户端取令牌，资源 API 自行验证 JWT 并执行资源授权。各项资格对应其原固定组合。 [服务采用输入](https://github.com/dusdong/Du.DuckLake.Workspace/blob/0b3685bc942495d378bb55f9bde3aae4a764d428/eng/identity-service-adoption.json) · [归档后同包验收](https://github.com/dusdong/Du.DuckLake.Workspace/blob/0b3685bc942495d378bb55f9bde3aae4a764d428/docs/acceptance/machine-client-m2-postarchive-20261202/README.md)

Du.DuckLake.Workspace 是第一版的主实施工作区，DuckLake 是首个产品消费者。公共源码、测试和公开 API 从第一天归独立 Du.Identity.Client 仓库；工作区负责实际接入和组合验证。先接 SDK 的 Client Credentials 提供器，再接 Onboarding 的提供器，按 [ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md) 分阶段实施。

SDK 和 Onboarding 是 DuckLake 的两个调用点。跨产品采用待 PocketTenant 或其他产品完成实际接入后确认。下文第 1–3 节保留接入前的固定源码观察与实施安排。

2026-12-05 的 DuckLake 本地五仓候选 `4d16ffcb714d740ebb576ae858d0f531aefa844a` 固定服务 `ff5d803` 与 Client `5f93938`，通过 SDK 固定源还原机器 preview.8 与 SDK preview.26。两份包的配对结果见 SDK 固定证据，组合采用仍按当轮 DuckLake 回执记录。GitHub `master` 当日为 `0b3685bc`，其签名保留组合与 M2 原件继续按前述交付解释。[SDK 固定发布回执](https://github.com/dusdong/Du.DuckLake.Client/blob/dce8be4c3fd806ebf2d4c5f4c73c17cf00914972/docs/releases/ducklake-client-0.1.0-preview.26.md)

### PostBody 开发回归

`Du.Identity.Client 0.1.0-preview.4` 的开发候选采用有界正文和严格字段解析。Onboarding 仍按次读取两个管理面的凭据、按照适配器配置顺序提交 scope，并保留缺失有效期默认 300 秒、零或负数至少 1 秒的策略。DuckLake SDK 自己的机器入口仍使用 Basic。开发回归用隔离副本中的原消费者源码精确引用此包，公开采用对象仍以首版固定记录为准。

### 公共集成边界

客户端使用受信 HTTPS 与标准 OAuth/OIDC。机器库用调用方提供的 HTTP 工厂；Desktop 使用 Discovery、系统浏览器和 loopback 回调。基础机器库将 Basic 缓存限定在实例和 scope，按次表单调用把策略交由宿主。Desktop 存储接口由产品实现，独立样例的 PortableLocal 只管理自己的会话目录。SDK 暴露脱敏错误和状态，代理、服务端 SQLite、TLS 信任和实际业务审计由提供服务与运行环境的各方负责。

- 证据见 [机器协议](../../src/Du.Identity.Client/MachineTokenClient.cs)、[桌面协议](../../src/Du.Identity.Client.Desktop/DesktopOidcClient.cs)、[桌面日志](../../src/Du.Identity.Client.Desktop/DesktopIdentityLog.cs)、[凭据存储职责](../architecture/credential-storage.md)、[Identity Workspace 独立 Host](identity-workspace.md)、[PocketTenant 内嵌消费](pockettenant.md)。

## 1. 已核对的组合

本轮源码分析使用旧组合 Du.DuckLake.Workspace [`b4262e74`](https://github.com/dusdong/Du.DuckLake.Workspace/tree/b4262e748ef8e822e2600adce9afedbaf11231e2)，固定服务端 `308121e34f7e1cbee6dfb3e0da4f7f42a5331b43`、Client SDK `5050e8576a9e4453d71378ae39e04d32c6f1357a` 和 Du.Identity `ad609e6ea66caaaca88c58cd33473561833803a4`。[旧组合说明](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/README.md)

该旧组合已通过子模块引用 Du.Identity，业务运行时通过 OIDC、JWT/JWKS 和受控 Admin API 消费独立身份服务。当时公共 Client 仍处于接入规划。 [子模块声明](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/.gitmodules) · [独立服务消费](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/docs/architecture/independent-identity-service-consumption.md)

12 月 1 日的发布条件复核保留了旧受测组合的通过事实，同时确认变动后的树不能直接套用原正式采用结果；另一个四子仓升级候选停在依赖还原阶段，尚未完成后续构建、测试和采用。[发布条件复核](https://github.com/dusdong/Du.DuckLake.Workspace/blob/7a0b928cef0c6b168bd316ac32086a0b6d17b5f2/docs/codebase/CONCERNS.md) · [升级候选还原阻断](https://github.com/dusdong/Du.DuckLake.Workspace/blob/2cf7c9b2532cad2e2d5c16f1a5ac0fb85493b608/docs/acceptance/submodule-masters-20261201/README.md)

新 Client 应选择并记录隔离候选输入。全子仓升级、发布或重跑全部旧工作区测试不作为实现开工前置；宣布 DuckLake 正式采用时，仍按消费者实际要求验证选定组合。

## 2. 接入前的两个取令牌入口

| 入口 | 已有机制 | 接入时需要保留的差异 |
| --- | --- | --- |
| SDK 的 [ClientCredentialsAccessTokenProvider](https://github.com/dusdong/Du.DuckLake.Client/blob/5050e8576a9e4453d71378ae39e04d32c6f1357a/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs) | HTTP Basic 客户端认证；scope 去空、去重和排序；按规范化 scope 缓存；并发合并；到期前重新取令牌 | 配置隔离、缓存有效期与并发行为、SDK 的访问令牌提供接口 |
| Onboarding 的 [OAuthClientCredentialsTokenProvider](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/src/Du.DuckLake.Onboarding/Adapters/OAuthClientCredentialsTokenProvider.cs) | 从 `ICredentialReader` 读取秘密；请求 scope 必须等于适配器配置；秘密放在请求体；逐次请求 | 凭据用途、scope 授权边界、认证方式和失败处理 |

这两个提供器都是手写 HTTP 请求与响应处理，并非已经使用 Duende。第一阶段不能以“保留现用 Duende”为理由假定其依赖；是否引入协议库应按实际实现需要明确。

两处共享 OAuth 客户端机制，但不能简单用其中一个整体替换另一个。应统一底层请求与结果处理，通过显式配置保留认证方式、凭据来源、scope 边界、缓存和错误差异。响应字段与到期处理规则若需统一，应在实施变更中明确影响。

这里的“刷新缓存”表示重新执行 Client Credentials 获取 Access Token，不能与人类用户的 Refresh Token 流程混为一谈。机器客户端不应承担桌面浏览器、用户会话或 loopback 依赖。

## 3. M1 与 M2 原定实施顺序

| 阶段 | 实施内容 | 本阶段出口 |
| --- | --- | --- |
| M1 | 建立 `Du.Identity.Client` 基础项目，提取公共机器客户端机制，接入 SDK 提供器 | 独立构建与组件测试、SDK 实际调用，以及隔离客户端连接独立 Host 的验证 |
| M2 | 让 Onboarding 使用同一公共机制，保留自己的凭据读取与 exact scope 约束 | 两个调用点的实际行为及新组合采用结果明确，完成机器客户端首版 |
| D1 | 后续增加桌面能力并接入 PocketTenant | 完成桌面产品流程后，记录跨产品采用 |

SDK 保留符合自身访问令牌接口的薄适配，Onboarding 保留凭据和业务流程适配。首阶段只有 Client 基础项目；桌面项目、系统浏览器和用户会话在 D1 实施，Web 按需安排后续范围。

公共接口应允许显式提供 Token Endpoint 或受控 Discovery、ClientId、凭据读取方式、scope 范围、客户端认证方式、超时和取消。参数来源仍由产品控制；公共库不得自行扩大 scope、选择另一套身份或在凭据缺失时回退。

共享缓存需要保持身份上下文隔离。当前 SDK 的缓存属于其提供器实例；抽取成可复用服务后，不能让不同 Issuer、Client 或凭据上下文因相同 scope 而共用缓存。秘密轮换或上下文替换后的缓存处理应有明确结果。

## 4. API 验证和 Web 登录的边界

DuckLake API 已使用 `AddJwtBearer()`，Operator 使用 `AddOpenIdConnect()` 和 PKCE；配置支持 public/confidential 模式。[认证注册](https://github.com/dusdong/Du.DuckLake/blob/308121e34f7e1cbee6dfb3e0da4f7f42a5331b43/src/Du.DuckLake.Api/Auth/DuckLakeAuthRegistration.cs)

这些是后续可评估的复用点，M1/M2 不重构 Web 登录、API 验证或 Onboarding Saga。API 不因共享 Client 而改成同进程 `UseLocalServer()`；机器客户端秘密只在获授权的服务端/本机执行环境读取，不下发到 WASM 或浏览器。业务资源授权继续由 DuckLake 实现。

## 5. 接入完成条件

| 范围 | 待验证结果 |
| --- | --- |
| 协议 | 正常取令牌可用，错误身份、scope、秘密和无效响应被明确处理 |
| 生命周期 | 缓存到期前正确重新申请，并发请求不会错误覆盖结果 |
| 隔离 | 不同身份配置和凭据上下文不串用缓存 |
| 产品行为 | 原有凭据来源、scope 边界和业务调用方式保持明确 |
| 依赖 | 机器客户端不引入 PocketTenant、Avalonia、桌面监听器或身份数据库 |

在 M1/M2 中复用 DuckLake 已有独立身份 Host，并运行不依赖 DuckLake 业务模型的隔离 Client 样例。该场景足以覆盖独立协议消费时，无需再强制重跑整套 Du.Identity.Workspace。

记录本轮 Client、DuckLake SDK/Workspace 与服务端的实际固定组合，再报告受影响路径及正式采用结果。旧组合通过不等于新 Client 已采用，当前文档也不计为实现或测试完成。

实施顺序见[首版实施计划](../development/first-implementation-plan.md)，公共接口边界见[架构总览](../architecture/overview.md)，验证要求见[验收范围](../quality/acceptance.md)。接入状态统一记录在[路线图](../product/roadmap.md)，来源细节见[源码阅读记录](../references/source-review-20261201.md)。
