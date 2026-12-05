# 文档导航

2026-12-05 核对。**机器客户端首版已在 DuckLake 正式采用，D1 桌面库与独立样例已实现，PocketTenant 正式采用按产品候选验收。**

本目录维护项目定位、公共设计、分阶段实施、消费者接入与验证依据。当前方案以 DuckLake 为主实施工作区，首版聚焦机器客户端；PocketTenant 负责后续桌面产品接入。实现进度只在[路线图](product/roadmap.md)集中维护。

## 当前代码入口

12 月 5 日 DuckLake Workspace 正式采用固定公共客户端 `5f939381`，组合使用机器包 `0.1.0-preview.8`。M2 当轮固定 `d5abbc76` 与机器包 `0.1.0-preview.2`。桌面能力继续由 PocketTenant 候选独立验证。[机器客户端固定版本](development/machine-client.md#ducklake-当前采用) · [Workspace 正式采用](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md) · [产品路线图](product/roadmap.md) · [样例的精确包依赖](../samples/DesktopClient/DesktopClient.csproj)

| 主题 | 主文档 | 源码或配置证据 |
| --- | --- | --- |
| 技术栈 | [开发与消费](development/machine-client.md) · [Basic 成功响应字段错误](development/machine-client.md#basic-成功响应字段错误) | [`net10.0` 项目与版本](../src/Du.Identity.Client/Du.Identity.Client.csproj) |
| 结构 | [架构总览](architecture/overview.md) | [独立解决方案](../Du.Identity.Client.slnx) · [机器样例](../samples/MachineClient/Program.cs) · [桌面样例](../samples/DesktopClient/README.md) |
| 架构 | [令牌生命周期](architecture/client-lifecycle.md) | [机器令牌实现](../src/Du.Identity.Client/MachineTokenClient.cs) · [桌面会话协调](../src/Du.Identity.Client.Desktop/DesktopSessionCoordinator.cs) |
| 约定 | [维护约定](maintenance.md) | [结构化异常](../src/Du.Identity.Client/MachineAuthenticationException.cs) |
| 集成 | [DuckLake 接入](integration/ducklake.md) | [HTTP 认证入口](../src/Du.Identity.Client/MachineTokenClient.cs) · [PocketTenant 桌面接入](integration/pockettenant.md) |
| 测试 | [验收范围](quality/acceptance.md) | [MSTest 项目](../tests/Du.Identity.Client.Tests/Du.Identity.Client.Tests.csproj) · [Basic 用例](../tests/Du.Identity.Client.Tests/MachineTokenClientTests.cs) · [桌面库 xUnit](../tests/Du.Identity.Client.Desktop.Tests/Du.Identity.Client.Desktop.Tests.csproj) · [独立桌面样例测试](../samples/DesktopClient/README.md#样例测试) |
| 关注点 | [路线图](product/roadmap.md) | [凭据和后续会话边界](architecture/credential-storage.md) · [公共包配置](../src/Du.Identity.Client/Du.Identity.Client.csproj) |

机器库运行依赖 .NET 平台，凭据由宿主管理。Basic 在单个凭据上下文中按 Scope 缓存和刷新，PostBody 逐次请求并交由产品处理。桌面库使用 Duende OidcClient、JWT 验证与 ASP.NET Core loopback，宿主负责会话存储和业务准入。[机器库项目](../src/Du.Identity.Client/Du.Identity.Client.csproj) · [桌面库项目](../src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj) · [会话存储职责](architecture/credential-storage.md)

截至 `5f939381`，2026-09-07 至 2026-12-05（Asia/Shanghai）的手写生产源码路径中，`MachineTokenClient.cs` 变更 4 次。每个提交对同一路径计一次。此前窗口 2026-09-05 至 2026-12-03 按 `a739477` 统计为 3 次。[机器令牌实现](../src/Du.Identity.Client/MachineTokenClient.cs)

Windows 机器令牌待核验项与 NTFS 存储现场分开登记。[当前平台范围](development/machine-client.md#ducklake-当前采用)

独立 pack 命令由[开发与消费](development/machine-client.md)维护。本次复核的提交 `5f939381` 声明机器包 `0.1.0-preview.8`、桌面包 `0.1.0-preview.4`，两者均采用 MIT 许可。历史冻结包的许可证元数据以各自原件为准。SDK 采用新包时需更新精确依赖并重新验证同包消费。根 README 随机器包交付，其中的 `preview.2` / SDK `preview.23` 保留 M2 首版身份。当前源码导航由本文维护。[机器包项目](https://github.com/dusdong/Du.Identity.Client/blob/5f939381f6933f720b64d9aa537bae471fe34079/src/Du.Identity.Client/Du.Identity.Client.csproj) · [桌面包项目](https://github.com/dusdong/Du.Identity.Client/blob/5f939381f6933f720b64d9aa537bae471fe34079/src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj) · [实际组合边界](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md)

## 推荐阅读顺序

1. [定位与范围](product/positioning-and-scope.md)：区分长期定位与机器客户端首版。
2. [ADR 0002](decisions/0002-ducklake-first-and-phased-client-scope.md)：理解改序原因和新的工作区分工。
3. [架构总览](architecture/overview.md)：查看阶段对应的项目与依赖方向。
4. [首版实施计划](development/first-implementation-plan.md)：从 DuckLake SDK 提取、回接，再采用到 Onboarding。
5. [验收约定](quality/acceptance.md)：按机器客户端与后续桌面能力分别确认结果。

## 完整目录

| 分类 | 文档 | 内容责任 |
| --- | --- | --- |
| 产品 | [定位与范围](product/positioning-and-scope.md) | 长期目标、首版范围与产品边界 |
| 产品 | [路线图与状态](product/roadmap.md) | 当前状态、阶段出口和下一步 |
| 架构 | [架构总览](architecture/overview.md) | 机器与桌面项目、依赖关系和职责边界 |
| 架构 | [客户端生命周期](architecture/client-lifecycle.md) | 机器令牌生命周期与后续交互式会话约束 |
| 架构 | [凭据与会话存储](architecture/credential-storage.md) | 机器凭据、会话后端、PortableLocal 与服务端边界 |
| 决策 | [ADR 0001：独立仓库与原消费安排](decisions/0001-independent-repository-and-consumption.md) | 独立仓库决定及原方案历史；实施顺序部分已被调整 |
| 决策 | [ADR 0002：DuckLake 优先与分阶段范围](decisions/0002-ducklake-first-and-phased-client-scope.md) | 当前主实施工作区、首版范围和改序理由 |
| 开发 | [首版实施计划](development/first-implementation-plan.md) | SDK 与 Onboarding 的提取、接入和交付 |
| 接入 | [Du.DuckLake.Workspace](integration/ducklake.md) | 首个产品，SDK 与 Onboarding 的实际采用 |
| 接入 | [PocketTenant](integration/pockettenant.md) | 后续桌面阶段的源码地图、业务准入与产品接入 |
| 接入 | [Du.Identity.Workspace](integration/identity-workspace.md) | 按需要提供独立 Host 对照与服务侧回归 |
| 质量 | [验收约定](quality/acceptance.md) | 分阶段行为、平台声明和完成条件 |
| 参考 | [2026-12-01 源码研究索引](references/source-review-20261201.md) | 保留固定源码事实，附后续决策修订说明 |
| 维护 | [文档维护约定](maintenance.md) | 事实来源、状态和轻量更新规则 |

## 按工作角色查找

**机器客户端实现者**先读架构、实施计划和 DuckLake 接入页；基础 Client 不携带桌面监听器或产品业务依赖。

**桌面接入者**阅读生命周期、存储与 PocketTenant 指南。这些行为继续作为后续阶段输入，不要求机器客户端首版先完成。

**审阅者**使用路线图确认阶段，用研究索引核对源码事实，再对照验收约定确认声明范围。文档、实现、采用和发布分别报告。

## 文档状态的含义

- **已确定**：用户已明确的仓库选择或已采纳的实施安排。
- **设计基线**：已采用的工程方案，尚需代码实现和验证。
- **已实现**：存在可定位的实现提交。
- **已采用**：消费方固定实际版本，并完成声明范围的接入与适用验收。

当前状态见[路线图](product/roadmap.md)。具体实现进入 OpenSpec 后，由对应 change 维护执行任务，docs 保留稳定设计与接入指引，不另建完成清单。

[返回项目首页](../README.md)
