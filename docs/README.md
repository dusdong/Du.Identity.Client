# 文档导航

机器客户端首版已在 DuckLake 正式采用。D1 桌面库与独立样例已实现，PocketTenant 的正式采用按产品候选验收。阶段状态由[路线图](product/roadmap.md)维护。

## 当前代码入口

2026-12-05 源码核对基线为文档专题 `9ac81038c0fa716403c4e060211f43829646f62a`，基于 Identity Workspace 当前固定的 `a3b5fbfd9c12b5d18ebd76dc3b046d4fe3672690`。专题的机器源码声明 `0.1.0-preview.6`，桌面源码声明 `0.1.0-preview.4`。GitHub `main` 在 `5f939381f6933f720b64d9aa537bae471fe34079` 将机器源码版本改为 `0.1.0-preview.8`。工作区采用仍按各自冻结原件，现有公共样例固定两份 `0.1.0-preview.2`。 [专题机器项目](../src/Du.Identity.Client/Du.Identity.Client.csproj) · [main 机器项目](https://github.com/dusdong/Du.Identity.Client/blob/5f939381f6933f720b64d9aa537bae471fe34079/src/Du.Identity.Client/Du.Identity.Client.csproj) · [Workspace 联调及采用](integration/identity-workspace.md)

| 主题 | 主文档 | 源码或配置证据 |
| --- | --- | --- |
| 技术栈 | [开发与消费](development/machine-client.md#技术栈与构建输入) | [`net10.0` 项目与版本](../src/Du.Identity.Client/Du.Identity.Client.csproj) |
| 结构 | [架构总览](architecture/overview.md) | [独立解决方案](../Du.Identity.Client.slnx) · [机器样例](../samples/MachineClient/Program.cs) · [桌面样例](../samples/DesktopClient/README.md) |
| 架构 | [令牌生命周期](architecture/client-lifecycle.md) | [机器令牌实现](../src/Du.Identity.Client/MachineTokenClient.cs) · [桌面会话协调](../src/Du.Identity.Client.Desktop/DesktopSessionCoordinator.cs) |
| 约定 | [维护约定](maintenance.md) | [结构化异常](../src/Du.Identity.Client/MachineAuthenticationException.cs) |
| 集成 | [DuckLake 接入](integration/ducklake.md) | [HTTP 认证入口](../src/Du.Identity.Client/MachineTokenClient.cs) · [PocketTenant 桌面接入](integration/pockettenant.md) |
| 测试 | [验收范围](quality/acceptance.md) | [MSTest 项目](../tests/Du.Identity.Client.Tests/Du.Identity.Client.Tests.csproj) · [Basic 用例](../tests/Du.Identity.Client.Tests/MachineTokenClientTests.cs) · [桌面库 xUnit](../tests/Du.Identity.Client.Desktop.Tests/Du.Identity.Client.Desktop.Tests.csproj) · [独立桌面样例测试](../samples/DesktopClient/README.md#样例测试) |
| 关注点 | [路线图](product/roadmap.md) | [凭据和会话存储边界](architecture/credential-storage.md) · [公共包配置](../src/Du.Identity.Client/Du.Identity.Client.csproj) |

本仓维护 .NET 机器取令牌及交互式 Desktop 登录 SDK。服务端认证、内嵌模块与标准 Host 由 Du.Identity 维护。独立服务成品由 Du.Identity.Workspace 组装验证。[项目入口](../README.md) · [独立成品与客户端联调](integration/identity-workspace.md)

## 推荐阅读顺序

1. [定位与范围](product/positioning-and-scope.md)：区分长期定位与机器客户端首版。
2. [ADR 0002](decisions/0002-ducklake-first-and-phased-client-scope.md)：理解改序原因和新的工作区分工。
3. [架构总览](architecture/overview.md)：查看阶段对应的项目与依赖方向。
4. [首版实施计划](development/first-implementation-plan.md)：从 DuckLake SDK 提取、回接，再采用到 Onboarding。
5. [验收约定](quality/acceptance.md)：分别查看机器客户端、桌面组件、样例与产品采用证据。

## 完整目录

| 分类 | 文档 | 内容责任 |
| --- | --- | --- |
| 产品 | [定位与范围](product/positioning-and-scope.md) | 长期目标、首版范围与产品边界 |
| 产品 | [路线图与状态](product/roadmap.md) | 当前状态、阶段出口和下一步 |
| 架构 | [架构总览](architecture/overview.md) | 机器与桌面项目、依赖关系和职责边界 |
| 架构 | [客户端生命周期](architecture/client-lifecycle.md) | 机器令牌生命周期、Desktop SDK 与交互式会话约束 |
| 架构 | [凭据与会话存储](architecture/credential-storage.md) | 机器凭据、会话后端、PortableLocal 与服务端边界 |
| 决策 | [ADR 0001：独立仓库与原消费安排](decisions/0001-independent-repository-and-consumption.md) | 独立仓库决定及原方案历史；实施顺序部分已被调整 |
| 决策 | [ADR 0002：DuckLake 优先与分阶段范围](decisions/0002-ducklake-first-and-phased-client-scope.md) | 当前主实施工作区、首版范围和改序理由 |
| 开发 | [首版实施计划](development/first-implementation-plan.md) | SDK 与 Onboarding 的提取、接入和交付 |
| 接入 | [Du.DuckLake.Workspace](integration/ducklake.md) | 首个产品，SDK 与 Onboarding 的实际采用 |
| 接入 | [PocketTenant](integration/pockettenant.md) | 桌面开发候选的源码地图、业务准入及正式验收范围 |
| 接入 | [Du.Identity.Workspace](integration/identity-workspace.md) | 按需要提供独立 Host 对照与服务侧回归 |
| 质量 | [验收约定](quality/acceptance.md) | 分阶段行为、平台声明和完成条件 |
| 参考 | [2026-12-01 源码研究索引](references/source-review-20261201.md) | 保留固定源码事实，附后续决策修订说明 |
| 维护 | [文档维护约定](maintenance.md) | 事实来源、状态和轻量更新规则 |

## 按工作角色查找

**机器客户端实现者**先读架构、实施计划和 DuckLake 接入页；基础 Client 不携带桌面监听器或产品业务依赖。

**桌面接入者**阅读生命周期、存储与 PocketTenant 指南。按已实现的桌面库、样例和产品接线定位证据，正式现场看相应消费者。

**审阅者**使用路线图确认阶段，用研究索引核对源码事实，再对照验收约定确认声明范围。文档、实现、采用和发布分别报告。

## 文档状态的含义

- **已确定**：用户已明确的仓库选择或已采纳的实施安排。
- **设计基线**：已采用的工程方案，尚需代码实现和验证。
- **已实现**：存在可定位的实现提交。
- **已采用**：消费方固定实际版本，并完成声明范围的接入与适用验收。

当前状态见[路线图](product/roadmap.md)。实现任务和正式采用按实际责任仓登记，docs 保留稳定设计与接入指引。

[返回项目首页](../README.md)
