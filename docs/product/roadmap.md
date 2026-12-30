# 路线图与当前状态

2026-12-12 治理复核。Client 唯一维护公共 SDK API、包、测试与样例。Du.Identity.Workspace 统筹公共路线、需求、推荐、兼容及受控分发。Du.Identity 负责协议、标准 Host 和迁移。各产品负责业务准入与实际采用。[Workspace 治理专题近期计划](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/goal/identity-product-delivery-plan.md#后续路线与准入) · [Du.Identity 治理专题 ADR 0012](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/decisions/0012-du-identity-product-delivery-responsibilities.md)

## 当前状态

[统一机器候选](../development/sdk-delivery.md#统一机器候选)已由提供方冻结并完成本机离线验收。订单与报表分别授权，Workspace 独立接收和组合验证另核。

## 历史组合快照

| 组合或来源 | 回读结果 |
| --- | --- |
| Client `main` 源码 | 基线 `c1ff4418ca9a43b5aea77b70fc0e6d0a33d70e2d` 声明机器 `0.1.0-preview.8`、桌面 `0.1.0-preview.4`。该基线的两个样例各自精确依赖 `[0.1.0-preview.2]`。[基线快照](https://github.com/dusdong/Du.Identity.Client/tree/c1ff4418ca9a43b5aea77b70fc0e6d0a33d70e2d) |
| 内部验证候选 | 机器 `.9`、桌面 `.5` 已通过同机接收和 Development Host 验证，见[冻结清单](../development/sdk-candidates.md)和[验收范围](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#本机独立接收与兼容交接)。[机器项目](../../src/Du.Identity.Client/Du.Identity.Client.csproj) · [桌面项目](../../src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj) · [机器样例依赖](../../samples/MachineClient/MachineClient.csproj) · [桌面样例依赖](../../samples/DesktopClient/DesktopClient.csproj) |
| Du.Identity.Workspace 固定开发组合及冻结原包 | 2026-12-12 P1 使用受测 Workspace `38a123f` 和 Client `c1ff441`，回执为 `42cec54`。macOS ARM64 同一 Development Host 验证机器 `.8`、桌面 `.4` 源码及两份 `.2` 原包。旧组合 `a3b5fbf` 的机器 `.6` 和桌面 `.4` 以及 schema 7/8 正式采用保留各自回执。[新旧组合与正式采用](../integration/identity-workspace.md) |
| DuckLake 五仓正式采用 | `9662472db2caacea83e224a8408b49036ccc8e44` 采用 DuckLake SDK `0.1.0-preview.26` 与机器 `0.1.0-preview.8` 原包，Client 包源码为 `5f939381`，适用的 W-R 与 W-A 各通过 18/18。该原包 README 仍讲首版 `.2`。Windows 独立机器 `.8` 待验，NTFS 存储现场单独记录。[五仓采用](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md) · [原包及平台证据](../development/machine-client.md#ducklake-当前采用) |
| PocketTenant D1 | 桌面 SDK 与独立样例已实现，开发包已有本地产品回接，正式现场与实际采用待产品回执。Client `.7` 增强注销与刷新令牌撤销留在专题。主线已有显式本地退出和浏览器注销。[开发回接与专题](../integration/pockettenant.md) |

## 历史阶段与验收出口

[ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md)和[首版实施计划](../development/first-implementation-plan.md)中的 DuckLake 主实施工作区安排适用于 M1/M2 首版。现行公共路线和版本治理由 Du.Identity.Workspace 统筹。

| 阶段 | 出口与实际状态 |
| --- | --- |
| D0 文档基线 | 确立独立仓、源码归属与首版范围。[ADR 0001](../decisions/0001-independent-repository-and-consumption.md) · [ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md) |
| M1 公共机器机制与 SDK 接入 | Du.DuckLake.Workspace 承担首版联合实施。提取机器取令牌、缓存和并发并回接 SDK，真实取令牌与 API 调用进入正式采用组合。[M1 历史回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9b42f526806ea539e292605fe3c2d8443d88661c/docs/acceptance/machine-client-m1-formal/README.md) |
| M2 Onboarding 与机器首版采用 | DuckLake SDK `0.1.0-preview.23` 和 Onboarding 两个管理面当轮采用公共机器 `0.1.0-preview.2`，当轮 W-R、W-A 各 18/18，Barn Linux ARM64 与 macOS ARM64 客体完成同包受信 HTTPS 验证。[M2 首版回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/README.md) |
| D1 桌面与跨产品采用 | 产品候选需验证登录、准入、刷新、恢复、注销和声明的平台路径。PocketTenant 正式结果待验。[验收范围](../quality/acceptance.md#4-d1桌面库样例与产品会话) |

M1 + M2 为机器首版出口。SDK 与 Onboarding 属于同一产品。Web Cookie、票据和 API Bearer 验证由各自宿主负责，公共扩展按实际共性评估。PortableLocal 的服务端和消费方验证可分别推进。

## 下一项工作

按 [Workspace 发行矩阵](https://github.com/dusdong/Du.Identity.Workspace/blob/065cc865f239003ab247965f4e43fd3f2fba5a19/docs/operations/identity-product-release.md#可查验的交付与兼容范围) 跟踪其他目标平台、产品获取权限及消费方回读。采用、推荐和发布分别按回执更新。PocketTenant 原采用计划及暂停项按产品和 Du.Identity.Workspace 的[既有专题记录](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/goal/identity-product-delivery-plan.md#5-d--处理一处已有证据的跨仓耦合)管理。

[文档导航](../README.md) · [版本与交付](../development/sdk-delivery.md)
