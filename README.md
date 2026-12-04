# Du.Identity.Client

为 .NET 产品提供可复用的 OAuth 2.0 / OpenID Connect 客户端能力，按机器客户端、交互式登录与桌面会话分阶段建设。

机器客户端首版（M1 + M2）已在 DuckLake SDK 与 Onboarding 正式采用。SDK 使用 Basic 认证和令牌缓存，Onboarding 两个管理面按次读取凭据并使用表单认证。D1 已形成 PocketTenant 桌面协议、浏览器、会话协调和产品接入的开发包。 [M2 正式采用证据](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/README.md) · [使用与验证](docs/development/machine-client.md) · [阶段状态](docs/product/roadmap.md)

源码主仓：[dusdong/Du.Identity.Client](https://github.com/dusdong/Du.Identity.Client)。公共源码、组件测试和客户端契约归本仓；Du.Identity 继续维护身份服务端，双方通过公开协议协作。

## 从这里开始

| 你的任务 | 阅读入口 |
| --- | --- |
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
- **PocketTenant** 从实际桌面入口使用独立的 `Du.Identity.Client.Desktop` 开发包。 [桌面接入](docs/integration/pockettenant.md)
- **Du.Identity.Workspace** 按需要提供独立身份服务对照与回归。DuckLake 现有独立 Host 能满足验证时，直接复用其环境。

DuckLake SDK 与 Onboarding 是同一产品中的两个调用位置；跨产品采用需在 PocketTenant 或其他产品真实接入后确认。Web 专属扩展按实际共性评估，不设为机器客户端与桌面阶段之间的必经任务。

第一阶段保留 DuckLake 已验证的协议行为，内部协议库选择由实现明确评估。桌面包沿用 PocketTenant 已使用的 Duende OidcClient。独立仓库决定仍有效，实施顺序与首版范围由 [ADR 0002](docs/decisions/0002-ducklake-first-and-phased-client-scope.md)调整。

## 与 PortableLocal 的关系

PortableLocal 的服务端设计和 PocketTenant 产品采用可以独立并行推进，不必等待机器客户端、Web 或 Desktop 全部完成。机器客户端首版先明确凭据提供与令牌缓存边界；长期用户会话存储在对应阶段实施。

身份初始化秘密、OIDC 服务端私钥、Data Protection 密钥环和 HTTPS 私钥仍由相应服务与产品负责。详见[凭据与会话存储](docs/architecture/credential-storage.md)。

维护日期：2026-12-03。历史源码依据与本次修订说明见[研究索引](docs/references/source-review-20261201.md)。
