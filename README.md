# Du.Identity.Client

为 .NET 产品提供可复用的 OAuth 2.0 / OpenID Connect 客户端、桌面登录与会话生命周期能力。

**当前状态：文档基线已建立，客户端实现尚未开始。** 本仓尚未提供可用程序集、NuGet 包或发布版本。文档中的项目、接口与消费路径均为规划，实际实现和采用状态统一记录在[路线图](docs/product/roadmap.md)。

源码主仓：[dusdong/Du.Identity.Client](https://github.com/dusdong/Du.Identity.Client)。本仓独立维护客户端公共实现；Du.Identity 继续维护身份服务端。两者通过标准协议协作，客户端不访问身份数据库。

## 从这里开始

| 你的任务 | 阅读入口 |
| --- | --- |
| 了解组件做什么、哪些事情由产品负责 | [定位与范围](docs/product/positioning-and-scope.md) |
| 查看当前进度与下一步 | [路线图与状态](docs/product/roadmap.md) |
| 开始首版实现 | [首版实施计划](docs/development/first-implementation-plan.md) |
| 理解模块、运行时与依赖方向 | [架构总览](docs/architecture/overview.md) |
| 接入具体产品 | [PocketTenant](docs/integration/pockettenant.md) · [Identity.Workspace](docs/integration/identity-workspace.md) · [DuckLake](docs/integration/ducklake.md) |
| 查阅全部文档与维护规则 | [docs 导航](docs/README.md) · [文档维护约定](docs/maintenance.md) |

## 首版安排

- 公共源码、组件测试和客户端契约归本仓。
- 在 **PocketTenant 工作区**联合开发，把本仓作为拟新增的 `components/Du.Identity.Client` 子模块，完成首个真实产品接入。
- 由 **Du.Identity.Workspace** 提供最小的独立身份 Host 联调，验证客户端可以离开 PocketTenant 使用。
- **Du.DuckLake.Workspace** 随后提供第二个产品场景，优先采用一条 Client Credentials 路径。

计划先建立 `Du.Identity.Client` 和 `Du.Identity.Client.Desktop` 两个 .NET 项目。首批保留现有 Duende 客户端协议实现；业务用户映射、实例权限、产品 UI 和安装生命周期留在各产品。选择依据见[架构决策](docs/decisions/0001-independent-repository-and-consumption.md)。

## 与 PortableLocal 的关系

客户端将通过显式存储边界支持会话后端选择。客户端公共化与 PortableLocal 可以协同推进；身份初始化、OIDC 服务端私钥、Data Protection 密钥环和 HTTPS 私钥仍由相应服务与产品负责。不能以 Client 完成代替整个产品解除 Keychain 强依赖。详见[凭据与会话存储](docs/architecture/credential-storage.md)。

本轮整理日期：2026-12-01。源码依据与版本边界见[研究索引](docs/references/source-review-20261201.md)。
