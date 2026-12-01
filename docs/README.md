# 文档导航

更新日期：2026-12-01。当前阶段为**文档基线，待实现**。

本目录整理项目定位、设计边界、首版计划、消费者接入与验证依据。当前文档描述准备建设的客户端组件；既有产品源码事实通过固定 Git 提交引用。实现进度只在[路线图](product/roadmap.md)集中维护。

## 推荐阅读顺序

1. [定位与范围](product/positioning-and-scope.md)：确认客户端、身份服务端和业务产品的职责。
2. [架构决策](decisions/0001-independent-repository-and-consumption.md)：理解独立仓库与三个工作区的分工。
3. [架构总览](architecture/overview.md)：查看拟建模块和依赖方向。
4. [首版实施计划](development/first-implementation-plan.md)：从 PocketTenant 的实际代码开始提取和接入。
5. [验收约定](quality/acceptance.md)：按实际声明的能力验证结果。

## 完整目录

| 分类 | 文档 | 内容责任 |
| --- | --- | --- |
| 产品 | [定位与范围](product/positioning-and-scope.md) | 目标、使用者、能力范围与产品边界 |
| 产品 | [路线图与状态](product/roadmap.md) | 当前交付状态、阶段安排、下一步 |
| 架构 | [架构总览](architecture/overview.md) | 项目布局、编译依赖、运行时协议关系 |
| 架构 | [客户端生命周期](architecture/client-lifecycle.md) | 登录、刷新、恢复、注销及并发约束 |
| 架构 | [凭据与会话存储](architecture/credential-storage.md) | 显式后端、PortableLocal、秘密分类与隔离 |
| 决策 | [独立仓库与消费安排](decisions/0001-independent-repository-and-consumption.md) | 已明确的仓库选择和首版设计取舍 |
| 开发 | [首版实施计划](development/first-implementation-plan.md) | 提取步骤、代码归属、交付出口 |
| 接入 | [PocketTenant](integration/pockettenant.md) | 首个真实消费者、提取地图与产品适配 |
| 接入 | [Du.Identity.Workspace](integration/identity-workspace.md) | 独立 Host 的中立协议联调 |
| 接入 | [Du.DuckLake.Workspace](integration/ducklake.md) | 第二消费者与机器客户端采用 |
| 质量 | [验收约定](quality/acceptance.md) | 必要行为、原生平台和证据范围 |
| 参考 | [2026-12-01 源码研究索引](references/source-review-20261201.md) | 固定源码、官方资料、已知边界 |
| 维护 | [文档维护约定](maintenance.md) | 命名、事实源、状态和更新规则 |

## 按工作角色查找

**组件实现者**重点读架构、生命周期和实施计划；公共修复与组件测试在本仓完成。

**产品接入者**先读对应 integration 文档；保留自身业务准入、配置、UI 和资源权限。采用新 Client 提交后，由产品验证受影响的实际流程。

**审阅者**使用路线图确认阶段，用研究索引核对代码事实，再对照验收约定确认声明范围。仓库初始化、组件可用、产品采用和发布是不同结果。

## 文档状态的含义

- **已确定**：用户已明确的仓库与目标选择。
- **设计基线**：本轮整理采用的工程方案，尚需代码实现和验证。
- **已实现**：存在可定位的代码提交。
- **已采用**：消费方固定该提交并完成声明范围的接入验证。

当前实际状态见[路线图](product/roadmap.md)，后续不要在多个页面重复维护任务完成计数。

[返回项目首页](../README.md)
