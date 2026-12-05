# 客户端架构与职责边界

状态：**DuckLake 已正式采用机器客户端首版。D1 的 Desktop SDK 和独立样例已实现，PocketTenant 已有本地开发回接。**

维护日期：2026-12-05

## 1. 目标与源码归属

Du.Identity.Client 负责可复用的身份消费能力。公共源码、组件测试和客户端契约由本仓唯一维护。**Du.DuckLake.Workspace 是主实施工作区，DuckLake 是首个产品消费者**：先提取 SDK 的 Client Credentials 公共机制，再接入 Onboarding。PocketTenant D1 的公共 Desktop 项目承接协议、浏览器及会话协调，产品接入以锁定的开发实包验证。

“在 DuckLake 工作区实施”表示联合修改 Client 子仓与产品适配，公共代码直接写在本仓。各产品固定采用本仓的具体提交；增加 submodule 不会使所有消费者自动采用新实现。独立 Host 与隔离消费入口的验证融入实际接入；DuckLake 环境已经满足时，无需再重复整套 Du.Identity.Workspace 验证。

SDK 的 Basic 认证和 Onboarding 的按次表单认证都已正式采用公共组件。公开类型、固定配置和包消费入口见[机器客户端](../development/machine-client.md)，阶段状态见[路线图](../product/roadmap.md)。

## 2. 首版提取前的实现基础

| 层次 | 已存在的职责 | 对首版的启示 |
| --- | --- | --- |
| Du.Identity 服务端 | 组合 ASP.NET Core Identity 与 OpenIddict，提供账号、协议端点、管理和服务端生命周期 | Client 通过公开协议消费，不访问身份数据库 |
| DuckLake SDK | 自行通过 HTTP 请求 Client Credentials，包含缓存和并发协调 | M1 首个提取输入和实际接入 |
| DuckLake Onboarding | 受控凭据读取、严格 scope 约束及另一套 HTTP 请求 | M2 第二条机器客户端路径，保留产品策略 |
| PocketTenant 桌面 | OIDC 登录、刷新、退出、浏览器回调、会话恢复和产品业务准入 | D1 从实际行为提取，保留产品判断 |
| PocketTenant Web.Admin | ASP.NET Core OIDC 初始登录，IdentityModel 协议刷新和业务用户投影 | 后续按真实共性评估，不作为机器首版前置条件 |

首版输入为 DuckLake 的[SDK 令牌提供器](https://github.com/dusdong/Du.DuckLake.Client/blob/5050e8576a9e4453d71378ae39e04d32c6f1357a/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs)与[Onboarding 提供器](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/src/Du.DuckLake.Onboarding/Adapters/OAuthClientCredentialsTokenProvider.cs)。PocketTenant 的[桌面协议](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentityProtocol.cs)和[Web 刷新](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Web.Admin/Infrastructure/Auth/WebIdentityProtocolClient.cs)保留为提取前的研究输入。固定来源与版本解释见[源码研究记录](../references/source-review-20261201.md)。

## 3. 当前工程与依赖方向

| 项目 | 职责 | 依赖约束 |
| --- | --- | --- |
| `Du.Identity.Client` | M1/M2 的公共选项、凭据接入、Client Credentials 请求、缓存、并发协调和错误处理 | 不引用产品 SDK、UI、服务端 Core、EF Core 或 SQLite |
| `Du.Identity.Client.Desktop` | OIDC 登录、刷新、注销、浏览器回调及会话协调 | 使用 Duende OIDC、JWT 校验和 ASP.NET Core loopback，无产品 SDK、UI、持久化或服务端依赖 |

桌面包独立于机器包。应用实现凭据存储并绑定其配置上下文。Web 集成按后续实际共性评估，不设置必须先完成的中间阶段。

实际源码中，DuckLake 两个适配都使用公共机器入口，机器库以 .NET `HttpClient` 发送协议请求并解析 JSON。D1 继续使用 PocketTenant 的 Duende OidcClient。两套 SDK 各有公开类型与协议实现。项目间依赖从 csproj 检查，跨进程请求从[客户端生命周期](client-lifecycle.md)追踪。

`src/` 中项目与程序集同名，`tests/` 有机器、桌面与独立样例测试项目。机器与桌面消费入口分别是 `samples/MachineClient/Program.cs` 和 `samples/DesktopClient/Program.cs`。后者显式选择内存会话或 PortableLocal 适配。`eng/` 存放包归档目标与成品规范化脚本，`docs/` 维护设计、接入、验收及固定历史。

- 证据见 [解决方案](../../Du.Identity.Client.slnx)、[机器实现](../../src/Du.Identity.Client/MachineTokenClient.cs)、[桌面实现](../../src/Du.Identity.Client.Desktop/DesktopOidcClient.cs)、[机器样例](../../samples/MachineClient/Program.cs)、[桌面样例](../../samples/DesktopClient/Program.cs)、[归档脚本](../../eng/normalize-desktop-package.py)。

现有 `Du.Identity.Core` 带有账号存储、EF Core、SQLite 和服务端协议依赖，不能作为客户端轻量契约层。[服务端 Core 项目](https://github.com/dusdong/Du.Identity/blob/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c/src/Du.Identity.Core/Du.Identity.Core.csproj)

## 4. 公共机制与产品策略

| 适用阶段 | 公共组件维护 | 产品显式提供或保留 |
| --- | --- | --- |
| M1/M2 | 机器取令牌、有效期、有限缓存和并发协调 | 受控凭据来源、允许的 scope、客户端认证方式 |
| M1/M2，后续复用 | 协议配置约束、错误分类与脱敏事件 | 可信服务地址、产品日志输出和业务审计 |
| D1 | Discovery、PKCE、state、nonce 和协议结果处理 | Issuer、ClientId、回调与允许的 scope |
| D1 第一步 | OIDC 刷新、退出和已兑换后的取消语义 | 登录和刷新后的业务准入判断 |
| D1 第二步 | 刷新互斥、操作代次、撤销、恢复和本地提交协调 | profile、安装绑定、物理租约、凭据后端及 UI |
| D1 | 浏览器回调、取消、超时和监听释放 | 产品窗口、导航、文案和运行资源所有权 |
| D1 第二步 | 可注入的会话存储接口及绑定检查 | 安装/profile 隔离上下文、路径和存储模式 |

PocketTenant 的实例权限、DuckLake 的资源授权和 Onboarding Saga 均留在对应产品。共享代码也不意味着共享账户库、服务实例、Issuer 或跨产品会话。普通协议消费者仍可使用其他语言和标准客户端；本仓提供可选的 .NET 公共实现。

PocketTenant 适配层在公共协议成功后调用 `PocketTenant.Admin.Sdk` 检查业务用户，由产品决定是否建立会话。详细接线见[PocketTenant 接入](../integration/pockettenant.md)。

## 5. API 验证与客户端 SDK 的区别

资源 API 验证访问令牌，与客户端申请令牌是两个职责。PocketTenant 当前在内嵌宿主中调用 `OpenIddictValidationService`，随后执行控制面约束；DuckLake 使用独立身份服务和 JWT/OIDC 元数据验证。不能把 `UseLocalServer()` 变成所有消费者的要求。

首版不提取各产品整套认证和资源 API 验证。以后若独立 API 需要共同验证模块，可按实际共性建立轻量项目；它不应使客户端引入身份服务端。Web 专属 Cookie/票据集成也在实际共性稳定后评估。

## 6. 独立消费合同

客户端的普通运行不读取 Git 状态、不执行身份服务初始化，也不要求调用方提供服务端源码目录。来源版本属于构建与采用信息，运行时需要的是协议配置和经过授权的凭据。库内不保存某个产品的固定端口、角色集合、首页地址或业务数据库标识。

公开配置按明确的客户端上下文使用；机器令牌缓存不得跨越不同服务、客户端身份或授权范围。配置或凭据发生变化时，旧请求不能无声写入新上下文。HTTP 资源和时钟的创建与释放责任需写清楚；D1 中浏览器回调与会话协调由 Desktop SDK 交付，profile 与实际存储由产品装配。

M1/M2 的结果应能区分协议拒绝、取消、超时和凭据读取失败；D1 再处理长期会话持久化失败及产品业务准入拒绝。原始令牌、服务端响应体和凭据不写入默认字符串表示。产品据此给出操作提示，日志脱敏不依赖消费者逐处隐藏敏感字段。

组件测试和最小消费样例归本仓，真实服务组合由现有 Workspace 提供。隔离消费入口连接明确版本的独立 Host，融入 M1/M2 用于发现产品耦合；DuckLake 环境满足时不重复整套 Identity.Workspace 验证，也不另设强制中间门。D1 的 PocketTenant 浏览器和会话行为仍按实际采用验证。

## 7. 存储、平台与完成判断

机器凭据提供与令牌缓存、单次交互协议状态、长期用户会话分别建模。基础 Client 不强制 Keychain；D1 的 Native 与 PortableLocal 后端由产品显式装配。PortableLocal 的服务端和 PocketTenant 采用可以独立并行，不等待机器、Web、桌面能力全部完成。服务端初始化秘密、签名与加密私钥、Data Protection 和 HTTPS 材料仍由服务端及宿主管理，详见[凭据存储](credential-storage.md)。

目标是 macOS、Windows、Linux 原生运行。机器客户端的实际平台覆盖见[固定采用结果](../development/machine-client.md#m2-正式采用)。D1 的真实浏览器、回调和长期会话按各自行为另行验证。 [客户端生命周期](client-lifecycle.md) · [验收标准](../quality/acceptance.md)
