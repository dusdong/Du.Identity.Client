# 定位与范围

维护日期：2026-12-02。状态：设计基线，待实现验证。

## 1. 产品定位

Du.Identity.Client 是独立维护的 .NET 客户端公共组件，统一多个产品消费 OAuth 2.0 / OpenID Connect 身份服务时需要的公共机制。长期覆盖机器客户端、交互式登录和客户端会话，按真实消费者分阶段建设。

首版面向当前 .NET 10 产品环境，由 Du.DuckLake.Workspace 联合实施，先服务 DuckLake SDK 与 Onboarding 的机器客户端路径。目标为 macOS、Windows、Linux 原生运行；不把 Docker、Kubernetes 或虚拟机作为运行或验收前提，不新增 .NET 6/8 或其他 UI 框架支持承诺。

Client 与 Du.Identity 服务端分别维护代码和版本。共享代码不意味着共享账号、数据库、Issuer 或登录会话；不同消费者仍按自己的身份配置隔离。普通协议消费者可以使用其他语言或客户端库，无须引用本组件。

当前实施决定见 [ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md)，历史源码事实见[研究索引](../references/source-review-20261201.md)。

## 2. 要解决的问题

DuckLake SDK 与 Onboarding 接入前分别维护机器取令牌流程。首版统一公共协议处理，保留两处不同的凭据、scope、认证方式与缓存约束。PocketTenant 提供后续桌面登录、浏览器回调、用户刷新会话和持久化的提取输入。

公共组件要达到三个结果：

1. 通用机制由一个仓库维护，消费方明确固定版本采用。
2. 组件可以独立构建和测试，不以服务端、身份数据库或某个业务产品作为运行依赖。
3. 提取时保留实际协议和产品行为，以真实接入确认复用价值。

## 3. 使用者与能力阶段

| 使用者 | 本轮定位 | 继续由其拥有的内容 |
| --- | --- | --- |
| DuckLake SDK | M1 首个接入点：机器取令牌、缓存和并发协调 | SDK 公开接口、业务 API、允许的 scope 与客户端配置 |
| DuckLake Onboarding | M2 同一产品内的第二个调用位置 | 凭据读取、exact scope 约束、错误映射与接入 Saga |
| PocketTenant 桌面 | D1 后续桌面主要消费者 | 产品 UI、profile、业务准入与运行生命周期 |
| Web 产品 | 按实际重复代码评估后续扩展 | OIDC/Cookie 装配、业务身份投影与导航 |
| Du.Identity.Workspace | 统筹公共路线与需求，组织兼容验证、推荐及受控分发 | 固定开发组合、开发 AppHost 和联合验收 |

阶段状态以[路线图](roadmap.md)为准。SDK 和 Onboarding 都属于 DuckLake，不能据此声明两个产品已采用。

## 4. 机器客户端首版范围

第一阶段先建立 `Du.Identity.Client` 基础项目及必要的组件测试和隔离消费入口，提供：

- Token Endpoint、ClientId、scope 等必要配置与明确的凭据提供边界。
- Client Credentials 请求、响应处理和当前调用者需要的客户端认证方式。
- 访问令牌有效期、有限缓存及并发获取协调，保持身份配置隔离。
- 取消、超时、协议与传输错误，以及不泄漏秘密的诊断信息。
- SDK 薄适配与 Onboarding 的实际采用，连接独立身份服务并调用真实 API。

机器访问令牌到期后重新执行 Client Credentials 请求，不引入用户 Refresh Token 会话。第一阶段不实现长期用户会话持久化；机器秘密由受控宿主提供，令牌缓存的边界和清理语义必须明确。

`Du.Identity.Client.Desktop` 已在 D1 提供浏览器回调及会话协调。Web 专属扩展按真实共性评估。

DuckLake 两个机器入口已采用使用 BCL `HttpClient` 和 `System.Text.Json` 的公共协议实现。桌面 SDK 采用 `Duende.IdentityModel.OidcClient`，产品负责其业务准入与所选会话后端。 [机器客户端用法与正式采用](../development/machine-client.md)

## 5. 公共机制与产品判断

| 事项 | 公共组件责任 | 消费方责任 |
| --- | --- | --- |
| 协议配置 | 校验必要配置并执行明确的端点策略 | 提供端点、ClientId、允许的 scope 和客户端认证方式 |
| 凭据 | 使用显式提供的凭据并避免泄漏 | 凭据存储、读取授权、用途隔离与轮换安排 |
| 机器令牌 | 请求、响应、有效期、缓存与并发协调 | 业务 API 调用及业务授权 |
| 交互会话（D1） | 登录、刷新、恢复、注销和迟到结果处理 | 业务准入、安装/profile、UI 和所选会话后端 |
| HTTP 与诊断 | 取消、错误分类、秘密脱敏及明确的资源生命周期 | 宿主装配、产品审计和用户表达 |

基础 Client 不引用 PocketTenant SDK、DuckLake 业务 SDK、业务模型、Avalonia、Du.Identity 服务端 Core、EF Core 或身份数据库。产品对协议成功后的授权判断继续保留。

## 6. 服务端、API 与存储边界

Du.Identity 继续拥有账号、密码、角色和客户端登记、令牌签发、身份数据库、签名和加密材料。资源 API 的访问令牌验证由资源服务负责，不因引入客户端库强制改为 `UseLocalServer()`。

PocketTenant 实例权限、DuckLake ResourceGrant 与 Onboarding Saga 留在产品。PocketEngine/PocketBase 租户认证不因本组件建设自动迁移。

PortableLocal 的服务端工作和 PocketTenant 产品采用可以并行推进，不必等待 Client 各阶段完成。完整解除 Keychain 强依赖涉及初始化秘密、私钥、Data Protection、TLS 和实际会话接入，机器客户端首版不能代替这些结果。详见[存储边界](../architecture/credential-storage.md)。

## 7. 成功标准

机器客户端首版完成 M1 与 M2：公共组件可独立构建和测试，DuckLake SDK 与 Onboarding 固定并采用公共实现，独立 Host 与真实 API 路径按声明范围验证，消费者适用的正式采用要求得到满足。未验证的平台和路径明确列出。

D1 完成后，才根据 PocketTenant 的真实接入结果扩大桌面与跨产品声明。NuGet、Release 与生产交付分别记录，不由源码接入自动推导。

[文档导航](../README.md) · [首版实施计划](../development/first-implementation-plan.md)
