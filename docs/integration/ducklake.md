# DuckLake 第二消费者接入

> 状态：设计基线，待接入。维护日期：2026-12-01。

DuckLake 用来验证公共客户端能够服务另一个真实产品。首个接入切片优先选择现有 Client Credentials 路径；无需同时重构 Operator、Onboarding 和全部 SDK。公共实现归 Du.Identity.Client，业务权限及 Onboarding 流程继续由 DuckLake 拥有。

本接入是公共组件、PocketTenant 真实接入及独立 Host 对照之后的第二产品采用，不阻塞首条桌面闭环。只有本切片实际完成后，才可以记录“跨产品已采用”；本页的设计与旧 DuckLake 验收都不代表该状态。

## 1. 已核对的组合

本轮读取 Du.DuckLake.Workspace [`b4262e74`](https://github.com/dusdong/Du.DuckLake.Workspace/tree/b4262e748ef8e822e2600adce9afedbaf11231e2)。该组合固定服务端 `308121e34f7e1cbee6dfb3e0da4f7f42a5331b43`、Client SDK `5050e8576a9e4453d71378ae39e04d32c6f1357a` 和 Du.Identity `ad609e6ea66caaaca88c58cd33473561833803a4`。[当前组合说明](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/README.md)

Workspace 已通过子模块引用 Du.Identity，业务运行时通过 OIDC、JWT/JWKS 和受控 Admin API 消费独立身份服务。新 Client 的加入仍是待实施计划。[子模块声明](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/.gitmodules) · [独立服务消费](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/docs/architecture/independent-identity-service-consumption.md)

## 2. 两个现有取令牌入口

| 入口 | 已有机制 | 接入时需要保留的差异 |
| --- | --- | --- |
| SDK 的 [ClientCredentialsAccessTokenProvider](https://github.com/dusdong/Du.DuckLake.Client/blob/5050e8576a9e4453d71378ae39e04d32c6f1357a/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs) | HTTP Basic 客户端认证；scope 去空、去重和排序；按规范化 scope 缓存；并发合并；到期前重新取令牌 | 配置隔离、缓存有效期与并发行为、SDK 的访问令牌提供接口 |
| Onboarding 的 [OAuthClientCredentialsTokenProvider](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/src/Du.DuckLake.Onboarding/Adapters/OAuthClientCredentialsTokenProvider.cs) | 从 `ICredentialReader` 读取秘密；请求 scope 必须等于适配器配置；秘密放在请求体；逐次请求 | 凭据用途、scope 授权边界、认证方式和失败处理 |

两处共享 OAuth 客户端机制，但不能简单用其中一个整体替换另一个。第一版应统一底层协议请求与结果处理，再通过显式配置保留产品差异。响应字段和到期处理目前也存在差异；若要统一规则，应在实施变更中明确行为与影响，而不是在抽取时静默改变。

这里的“刷新缓存”表示重新执行 Client Credentials 获取 Access Token，不能与人类用户的 Refresh Token 流程混为一谈。机器客户端不应承担桌面浏览器、用户会话或 loopback 依赖。

## 3. 建议的第一个切片

优先选择 SDK 的访问令牌提供器作为接入点：由公共 Client 提供请求和通用缓存协调，SDK 保留符合自身接口的薄适配。先验证这一条路径，再决定 Onboarding 的采用范围。

公共接口应允许显式提供 Token Endpoint 或受控 Discovery、ClientId、凭据读取方式、scope 范围、客户端认证方式、超时和取消。参数来源仍由产品控制；公共库不得自行扩大 scope、选择另一套身份或在凭据缺失时回退。

共享缓存需要保持身份上下文隔离。当前 SDK 的缓存属于其提供器实例；抽取成可复用服务后，不能让不同 Issuer、Client 或凭据上下文因相同 scope 而共用缓存。秘密轮换或上下文替换后的缓存处理应有明确结果。

## 4. API 验证和 Web 登录的边界

DuckLake API 已使用 `AddJwtBearer()`，Operator 使用 `AddOpenIdConnect()` 和 PKCE；配置支持 public/confidential 模式。[认证注册](https://github.com/dusdong/Du.DuckLake/blob/308121e34f7e1cbee6dfb3e0da4f7f42a5331b43/src/Du.DuckLake.Api/Auth/DuckLakeAuthRegistration.cs)

这些是后续可评估的复用点，首个机器客户端切片不要求更换全部认证处理器。API 验证也不应因共享 Client 而被迫使用同进程 `UseLocalServer()`。DuckLake 的资源授权、角色判断和 Onboarding Saga 始终由产品实现。

## 5. 接入完成条件

| 范围 | 待验证结果 |
| --- | --- |
| 协议 | 正常取令牌可用，错误身份、scope、秘密和无效响应被明确处理 |
| 生命周期 | 缓存到期前正确重新申请，并发请求不会错误覆盖结果 |
| 隔离 | 不同身份配置和凭据上下文不串用缓存 |
| 产品行为 | 原有凭据来源、scope 边界和业务调用方式保持明确 |
| 依赖 | 机器客户端不引入 PocketTenant、Avalonia、桌面监听器或身份数据库 |

先记录本轮 Client、DuckLake SDK/Workspace 与服务端的实际固定组合，再报告受影响路径的结果。旧 DuckLake 采用证据保留原输入含义，不因新增公共库自动延伸；也不为这条切片先全面升级所有子仓。

实施顺序见[首版实施计划](../development/first-implementation-plan.md)，公共接口边界见[架构总览](../architecture/overview.md)，验证要求见[验收范围](../quality/acceptance.md)。接入状态统一记录在[路线图](../product/roadmap.md)，来源细节见[源码阅读记录](../references/source-review-20261201.md)。
