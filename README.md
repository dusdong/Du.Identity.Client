# Du.Identity.Client

为 .NET 应用提供 OAuth 2.0 / OpenID Connect 客户端能力。接入方提供可信服务配置，负责业务准入、应用界面以及凭据和会话存储。

## 从这里开始

| 你的任务 | 阅读入口 |
| --- | --- |
| 机器程序获取令牌 | [`Du.Identity.Client` 机器客户端](docs/development/machine-client.md)，支持 Basic 和 PostBody。DuckLake SDK 和 Onboarding 正式采用的版本及范围见 [M2 冻结包与采用记录](docs/development/machine-client.md#m2-正式采用)。 |
| 桌面业务应用登录 | [`Du.Identity.Client.Desktop` 样例](samples/DesktopClient/README.md)用于浏览器交互登录、回调、刷新、注销和会话协调。[PocketTenant 开发回接](docs/integration/pockettenant.md)展示产品接线。 |
| 联调源码或复核冻结实包 | [Identity.Workspace](docs/integration/identity-workspace.md)列出源代码与实包的两种开发路径及采用证据。 |
| 提供或运行身份服务 | [Du.Identity](https://github.com/dusdong/Du.Identity)维护服务端契约、内嵌模块和标准 Host 源码。[Du.Identity.Workspace](https://github.com/dusdong/Du.Identity.Workspace/blob/58cbe8f040f61b9574ad9575f63c173254ee0793/README.md)提供开发 AppHost、独立成品运行说明及平台验收。身份服务桌面托盘是 Workspace 规划的操作员入口。 |
| 了解组件职责与分阶段范围 | [定位与范围](docs/product/positioning-and-scope.md) |
| 查看当前进度与下一步 | [路线图与状态](docs/product/roadmap.md) |
| 理解为什么改为 DuckLake 优先 | [ADR 0002](docs/decisions/0002-ducklake-first-and-phased-client-scope.md) |
| 查看机器客户端首版的实施安排 | [首版实施计划](docs/development/first-implementation-plan.md) |
| 理解模块与依赖方向 | [架构总览](docs/architecture/overview.md) |
| 接入具体工作区 | [DuckLake](docs/integration/ducklake.md) · [PocketTenant](docs/integration/pockettenant.md) · [Identity.Workspace](docs/integration/identity-workspace.md) |
| 查阅全部文档与维护规则 | [docs 导航](docs/README.md) · [文档维护约定](docs/maintenance.md) |

## 首版安排

- **Du.DuckLake.Workspace** 是主实施工作区，DuckLake 是首个产品消费者。公共代码从第一次修改起就写入独立 Client 仓。
- **DuckLake SDK** 和 **Onboarding** 使用同一公共 Client Credentials 实现，各自保留凭据来源、认证方式、scope 约束和到期策略。
- **`Du.Identity.Client`** 已通过独立构建与隔离包消费验证。正式采用固定公共包 `0.1.0-preview.2` 和 SDK `0.1.0-preview.23`。 [固定输入与包摘要](docs/development/machine-client.md#m2-正式采用)
- **PocketTenant** 在本地开发候选的实际桌面入口回接 `Du.Identity.Client.Desktop` 开发包。 [桌面接入](docs/integration/pockettenant.md)
- **Du.Identity.Workspace** 按需要提供独立身份服务对照与回归。DuckLake 现有独立 Host 能满足验证时，直接复用其环境。

DuckLake SDK 与 Onboarding 是同一产品中的两个调用位置；跨产品采用需在 PocketTenant 或其他产品真实接入后确认。Web 专属扩展按实际共性评估，不设为机器客户端与桌面阶段之间的必经任务。

第一阶段保留 DuckLake 已验证的协议行为，内部协议库选择由实现明确评估。桌面包沿用 PocketTenant 已使用的 Duende OidcClient。独立仓库决定仍有效，实施顺序与首版范围由 [ADR 0002](docs/decisions/0002-ducklake-first-and-phased-client-scope.md)调整。

## 与 PortableLocal 的关系

PortableLocal 的服务端设计和 PocketTenant 产品采用可以独立并行推进，不必等待机器客户端、Web 或 Desktop 全部完成。机器客户端首版先明确凭据提供与令牌缓存边界；长期用户会话存储在对应阶段实施。

身份初始化秘密、OIDC 服务端私钥、Data Protection 密钥环和 HTTPS 私钥仍由相应服务与产品负责。详见[凭据与会话存储](docs/architecture/credential-storage.md)。

维护日期：2026-12-05。历史源码依据见[研究索引](docs/references/source-review-20261201.md)。
