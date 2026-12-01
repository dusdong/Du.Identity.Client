# 客户端架构与职责边界

状态：**设计基线，待实现验证**  
维护日期：2026-12-01

## 1. 目标与源码归属

Du.Identity.Client 负责可复用的身份消费能力：连接身份服务、完成客户端协议、管理客户端会话，并向产品提供清晰的接入边界。公共源码、组件测试和客户端契约由本仓唯一维护。PocketTenant 是首版实施主工作区和首个真实消费者；Du.Identity.Workspace 提供独立身份 Host 联调；DuckLake 提供第二个产品场景。

“在 PocketTenant 工作区实施”表示联合修改 Client 子仓与产品适配，不表示先把公共代码写进 PocketTenant 私有目录。各产品固定采用本仓的具体提交；增加 submodule 不会使所有消费者自动采用新实现。

本页描述计划结构。下列项目尚未创建，当前文档不构成可引用的 API、已发布包或产品采用证明。总体安排见[路线图](../product/roadmap.md)。

## 2. 已核对的实现基础

| 层次 | 已存在的职责 | 对首版的启示 |
| --- | --- | --- |
| Du.Identity 服务端 | 组合 ASP.NET Core Identity 与 OpenIddict，提供账号、协议端点、管理和服务端生命周期 | Client 通过公开协议消费，不访问身份数据库 |
| PocketTenant 桌面 | OIDC 登录、刷新、退出、浏览器回调、会话恢复和产品业务准入 | 从实际行为提取，保留产品判断 |
| PocketTenant Web.Admin | ASP.NET Core OIDC 初始登录，IdentityModel 协议刷新和业务用户投影 | 共享协议共性，保留 Web 宿主及产品投影 |
| DuckLake 客户端 | 独立服务消费、Client Credentials 请求、缓存和凭据读取 | 检验公共接口是否包含 PocketTenant 假设 |

主要依据为 PocketTenant 的[桌面协议实现](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentityProtocol.cs)、[Web 刷新实现](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Web.Admin/Infrastructure/Auth/WebIdentityProtocolClient.cs)，以及 Du.Identity 的[运行时注册](https://github.com/dusdong/Du.Identity/blob/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c/src/Du.Identity.Core/ServiceCollectionExtensions.cs)。固定来源与版本解释见[源码研究记录](../references/source-review-20261201.md)。

## 3. 首批项目与依赖方向

| 拟建项目 | 首批职责 | 依赖约束 |
| --- | --- | --- |
| `Du.Identity.Client` | 公共选项、协议结果、错误、令牌请求、刷新协调、会话机制与存储接口 | 不引用产品 SDK、UI、服务端 Core、EF Core 或 SQLite |
| `Du.Identity.Client.Desktop` | 系统浏览器、loopback 接收和桌面生命周期适配 | 引用 Client；桌面监听所需依赖留在本项目 |

以下为拟议的程序集依赖方向，箭头表示“引用”，不表示 HTTP 请求顺序。

```mermaid
flowchart TB
    P["PocketTenant 桌面适配"] --> D["Du.Identity.Client.Desktop"]
    W["Web 产品适配"] --> C["Du.Identity.Client"]
    M["机器客户端适配"] --> C
    D --> C
    C --> L["现有 OIDC / OAuth 客户端库"]
```

首版保留现有 Duende 协议实现；公共 API 使用本组件自己的必要类型，避免向产品暴露供应商专有请求和结果对象。该封装仍会分发相应依赖，不能描述为已经移除 Duende。以后评估 OpenIddict.Client 时，单独验证宿主、回调和状态处理变化，不同时维护两套协议后端。

现有 `Du.Identity.Core` 带有账号存储、EF Core、SQLite 和服务端协议依赖，不能作为客户端轻量契约层。[服务端 Core 项目](https://github.com/dusdong/Du.Identity/blob/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c/src/Du.Identity.Core/Du.Identity.Core.csproj)

## 4. 公共机制与产品策略

| 公共组件维护 | 产品显式提供或保留 |
| --- | --- |
| Discovery、协议端点约束、PKCE、state、nonce 和协议结果处理 | Issuer、ClientId、回调、允许的 scope 与端点策略 |
| 刷新、到期、会话恢复、注销及迟到结果隔离 | 登录、刷新、恢复后的业务准入判断 |
| 浏览器回调接收、取消、超时和监听释放 | 产品窗口、导航、提示文案、运行资源所有权 |
| 会话存储协议与后端接入边界 | 安装/profile 隔离上下文、路径和选定存储模式 |
| 机器取令牌、有限缓存和并发协调 | 受控凭据来源、允许的 scope、客户端认证方式 |
| 身份错误分类与脱敏事件 | 产品日志输出、业务审计及用户表达 |

PocketTenant 的实例权限、DuckLake 的资源授权和 Onboarding Saga 均留在对应产品。共享代码也不意味着共享账户库、服务实例、Issuer 或跨产品会话。普通协议消费者仍可使用其他语言和标准客户端；本仓提供可选的 .NET 公共实现。

现有桌面协议类调用 `PocketTenant.Admin.Sdk` 检查业务用户。提取时保留这一产品步骤，由产品适配层在协议成功后执行；公共库不得反向引用该 SDK。详细接线见[PocketTenant 接入](../integration/pockettenant.md)。

## 5. API 验证与客户端 SDK 的区别

资源 API 验证访问令牌，与客户端申请令牌是两个职责。PocketTenant 当前在内嵌宿主中调用 `OpenIddictValidationService`，随后执行控制面约束；DuckLake 使用独立身份服务和 JWT/OIDC 元数据验证。不能把 `UseLocalServer()` 变成所有消费者的要求。

首版保留产品的薄验证适配，提取确有重复的策略。以后若独立 API 需要共同验证模块，可建立轻量的 ASP.NET Core 验证项目；它不应使桌面 SDK 引入身份服务端。Web 专属 Cookie/票据集成也在实际共性稳定后再拆项目，不预先建立空模块。

## 6. 独立消费合同

客户端的普通启动和登录不读取 Git 状态、不执行身份服务初始化，也不要求调用方提供服务端源码目录。来源版本属于构建与采用信息，运行时需要的是协议配置和经过授权的凭据。库内不保存某个产品的固定端口、角色集合、首页地址或业务数据库标识。

公开配置按一次有效上下文使用；修改 Issuer、ClientId、profile 或隔离标识时，应由产品明确切换会话，不能让正在刷新的操作无声采用另一套配置。HTTP 资源、浏览器适配、时钟和存储的创建与释放责任需要在实现时写清楚，避免公共库重复创建宿主已拥有的常驻资源。

对外结果应能区分协议拒绝、取消、超时、持久化失败和产品拒绝，且不把原始令牌、服务端响应体或凭据写入默认字符串表示。产品可以据此给出自己的操作提示。日志脱敏不能依赖消费者记得逐处隐藏敏感字段。

组件测试和最小消费样例归本仓，可以连接明确指定的测试服务；真实服务组合仍由现有 Workspace 提供。首个独立 Host 场景用于发现组件的产品耦合，不能替代 PocketTenant 安装包中的浏览器和会话验收。后续 DuckLake 采用时，优先验证一个真实 Client Credentials 入口，再扩展其他能力。

## 7. 存储、平台与完成判断

协议操作、长期会话和存储后端分别建模。Native 与 PortableLocal 由产品显式装配，Client 不在内部根据操作系统强制选择 Keychain。服务端初始化秘密、签名与加密私钥、Data Protection 和 HTTPS 材料仍由服务端及宿主管理，详见[凭据存储](credential-storage.md)。

目标是 macOS、Windows、Linux 原生运行。组件测试应可独立执行；桌面接入需要真实浏览器和本机回调验证，不以 Docker、Kubernetes 或虚拟机作为部署前提。组件、独立 Host 联调、产品采用分别记录，不能用其中一项替代另一项。[会话生命周期](client-lifecycle.md)与[验收标准](../quality/acceptance.md)给出首版需要保留的行为。
