# 文档导航

更新日期：2026-12-02。**机器客户端首版已在 DuckLake 正式采用，D1 待实施。**

本目录维护项目定位、公共设计、分阶段实施、消费者接入与验证依据。当前方案以 DuckLake 为主实施工作区，首版聚焦机器客户端；PocketTenant 负责后续桌面产品接入。实现进度只在[路线图](product/roadmap.md)集中维护。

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
| 架构 | [架构总览](architecture/overview.md) | 计划项目、依赖关系和职责边界 |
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
