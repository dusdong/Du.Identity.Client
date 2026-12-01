# 源码调研与事实边界（2026-12-01）

日期：2026-12-01。状态：**调研记录与设计输入；Du.Identity.Client 实现和消费者采用待验证。**

本文说明本次文档所依据的源码。固定提交链接用于复核当时的行为，不代表所有仓库当前采用同一版本。实施安排见[首版计划](../development/first-implementation-plan.md)，当前阶段以[路线图](../product/roadmap.md)为准。

## 1. 已核对的仓库输入

| 输入 | 固定来源 | 如何解释 |
|---|---|---|
| PocketTenant 产品开发基线 | [f692de74](https://github.com/dusdong/PocketTenant/tree/f692de74f42c2bebbafb5561464c34200e9b399c) | 本文主要客户端代码来源；Du.Identity gitlink 为 `bad807fe` |
| PocketTenant 源码调研后继候选 | [fec0cdf5](https://github.com/dusdong/PocketTenant/tree/fec0cdf5c3e8e642bb15c3f714ae36496dc2c18c) | 包含前轮改进与独立存储原型；父仓仍固定 Identity `bad807fe` |
| PocketTenant 实际固定的身份组件 | [bad807fe](https://github.com/dusdong/Du.Identity/tree/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c) | 判断产品已消费身份行为的依据 |
| Du.Identity 调研时的 master | [d40be98a](https://github.com/dusdong/Du.Identity/tree/d40be98ac74fa820d7272c82a3aa3acdc15c7a52) | 用于核对仓库结构、产品定位和模块职责；不能替代 PocketTenant 的 gitlink |
| Identity 角色刷新修复候选 | [b5c40f2d](https://github.com/dusdong/Du.Identity/commit/b5c40f2dddac425e9411d2fef06976b6783271bb) | 独立开发候选；不能据此宣称上述 PocketTenant 基线已采用修复 |
| Du.Identity.Workspace | [f236d991](https://github.com/dusdong/Du.Identity.Workspace/tree/f236d99193c91fdc0d4b9e1866b382688f83974f) | 开发组合与验收宿主；该输入固定 Identity `3bdf51e` |
| Du.DuckLake.Workspace | [b4262e74](https://github.com/dusdong/Du.DuckLake.Workspace/tree/b4262e748ef8e822e2600adce9afedbaf11231e2) | 第二产品组合；该输入固定 Identity `ad609e6e`、Server `308121e3`、Client `5050e857` |

本轮新建的是 Du.Identity.Client 文档体系。既有服务、产品或原型的测试结果不转记为新客户端已通过；未来采用需记录实际 Client、服务端和消费方提交。

## 2. PocketTenant 的客户端实现

### 2.1 已使用的框架

| 路径 | 受查实现 | 来源 |
|---|---|---|
| 桌面交互登录与刷新 | `Duende.IdentityModel.OidcClient`，由产品管理浏览器调用与回调 | [DesktopIdentityProtocol.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentityProtocol.cs) |
| Web 初次登录 | ASP.NET Core `AddOpenIdConnect()`、Code 与 PKCE | [WebIdentityAuthentication.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Web.Admin/Infrastructure/Auth/WebIdentityAuthentication.cs) |
| Web 令牌刷新 | `Duende.IdentityModel.Client.RequestRefreshTokenAsync()` | [WebIdentityProtocolClient.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Web.Admin/Infrastructure/Auth/WebIdentityProtocolClient.cs) |
| API 访问令牌验证 | `OpenIddictValidationService`，随后约束产品 Issuer、Subject 与 Audience | [IdentityControlPlaneTokenValidator.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Api/Security/IdentityControlPlaneTokenValidator.cs) |

PocketTenant 的[版本声明](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/Directory.Packages.props)固定 `Duende.IdentityModel 8.1.0`、`Duende.IdentityModel.OidcClient 7.1.0`、`Microsoft.AspNetCore.Authentication.OpenIdConnect 10.0.12`。这些是受查产品的采用版本，不是上游最新版本声明。

### 2.2 应保留的行为与产品边界

- [DesktopIdentitySession.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentitySession.cs)：刷新协调、会话恢复，以及注销后的迟到结果隔离。
- [DesktopLoopbackBrowser.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopLoopbackBrowser.cs)：系统浏览器、回调接收和监听器生命周期。
- [NativeDesktopSessionStore.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/Hosting/PocketTenant.Lifecycle/DesktopSessions/NativeDesktopSessionStore.cs)：持久化顺序、撤销标记及存储隔离。
- [ControlPlaneSubjectResolver.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Infrastructure/Security/ControlPlaneSubjectResolver.cs)：产品按 `issuer + subject` 关联业务用户并判断实例权限，应继续由 PocketTenant 拥有。

桌面与 Web 的协议实现都包含业务用户检查。提取公共代码时应将该检查留在产品适配层，并保留登录、刷新和恢复后的调用要求，不能只移动文件后删除产品依赖。

## 3. Du.Identity 与第二消费者

Du.Identity 的[运行时注册](https://github.com/dusdong/Du.Identity/blob/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c/src/Du.Identity.Core/ServiceCollectionExtensions.cs)使用 OpenIddict 服务端与本地验证；[版本声明](https://github.com/dusdong/Du.Identity/blob/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c/Directory.Packages.props)固定 OpenIddict `7.7.0`。它的[Core 项目](https://github.com/dusdong/Du.Identity/blob/d40be98ac74fa820d7272c82a3aa3acdc15c7a52/src/Du.Identity.Core/Du.Identity.Core.csproj)同时依赖账号、EF Core、SQLite 和服务端能力，不适合作为公共客户端的轻量依赖。

[Du.Identity PRD](https://github.com/dusdong/Du.Identity/blob/d40be98ac74fa820d7272c82a3aa3acdc15c7a52/docs/product/PRD.md)明确身份与业务授权分离，并允许普通消费者只通过标准协议接入。新的 .NET Client 是可选公共实现，不应使其他语言或其他协议库必须引入本仓。

DuckLake 的[独立身份服务消费说明](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/docs/architecture/independent-identity-service-consumption.md)与[认证注册](https://github.com/dusdong/Du.DuckLake/blob/308121e34f7e1cbee6dfb3e0da4f7f42a5331b43/src/Du.DuckLake.Api/Auth/DuckLakeAuthRegistration.cs)证明其使用独立 Host、JWT/OIDC 和产品授权。

两处机器客户端代码值得收敛，但差异必须保留：

- [SDK Token Provider](https://github.com/dusdong/Du.DuckLake.Client/blob/5050e8576a9e4453d71378ae39e04d32c6f1357a/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs)使用 Basic 客户端认证，并具有 scope 缓存和并发合并。
- [Onboarding Token Provider](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/src/Du.DuckLake.Onboarding/Adapters/OAuthClientCredentialsTokenProvider.cs)从凭据读取器取 Secret，限定请求 scope，使用表单客户端认证。

## 4. 上游依据与初版选型

| 一手来源 | 本次采用的事实 |
|---|---|
| [Duende OIDC Client 文档](https://docs.duendesoftware.com/identitymodel-oidcclient/) | 面向原生应用的 OIDC 客户端；采用 Apache 2.0 |
| [Duende 开源产品说明](https://duendesoftware.com/products/opensource) | 客户端可以连接符合协议的提供方，不要求 Duende IdentityServer |
| [OidcClient 7.1.0 许可证](https://github.com/DuendeSoftware/foss/blob/imoc-7.1.0/LICENSE) | 用于核对受查版本的上游许可；不替本仓选择发布许可证 |
| [OpenIddict 系统集成文档](https://documentation.openiddict.com/integrations/operating-systems) | 客户端系统集成需要管理宿主、浏览器与回调生命周期 |
| [OpenIddict 7.7 固定配置实现](https://github.com/openiddict/openiddict-core/blob/bb594ac4bcfc827612d90ba04c399a24b371bf38/src/OpenIddict.Client.SystemIntegration/OpenIddictClientSystemIntegrationConfiguration.cs) | 默认客户端地址、认证模式和监听器配置具有平台差异，并允许显式配置 |

官网页面读取日期为 2026-12-01，后续可能变化；不能把官网示例的新版本写成产品已采用版本。初版保留现有 Duende 协议实现，将公共化与协议库替换分开验证。更换为 OpenIddict.Client 不会自动完成长期会话持久化，也不会自动解除产品 Keychain 依赖。

## 5. 后续更新方法

实现者先核对实际消费方 gitlink，再更新受影响事实与固定来源。新测试记录进入[验收说明](../quality/acceptance.md)约定的证据位置，阶段变化只更新[路线图](../product/roadmap.md)；不要用分支名、旧回执或文档计划代替实际采用结果。
