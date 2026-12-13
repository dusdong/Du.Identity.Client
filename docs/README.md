# 文档导航

公共 SDK 的定位、源码、接入与验收从这里查找。当前组合与历史采用见[路线图](product/roadmap.md)，版本验证和维护交接见[公共 SDK 交付](development/sdk-delivery.md)。

| 任务 | 入口 |
| --- | --- |
| 选择公共能力 | [定位与范围](product/positioning-and-scope.md) · [架构总览](architecture/overview.md) |
| 开发或消费机器库 | [开发与消费](development/machine-client.md) · [机器样例](../samples/MachineClient/Program.cs) · [机器令牌实现](../src/Du.Identity.Client/MachineTokenClient.cs) |
| 接入桌面登录或会话 | [桌面样例](../samples/DesktopClient/README.md) · [客户端生命周期](architecture/client-lifecycle.md) · [凭据与会话存储](architecture/credential-storage.md) · [会话协调器](../src/Du.Identity.Client.Desktop/DesktopSessionCoordinator.cs) |
| 核对项目与测试 | [解决方案](../Du.Identity.Client.slnx) · [机器项目](../src/Du.Identity.Client/Du.Identity.Client.csproj) · [桌面项目](../src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj) · [验收范围](quality/acceptance.md) |
| 确认实际接入 | [DuckLake](integration/ducklake.md) · [Du.Identity.Workspace](integration/identity-workspace.md) · [PocketTenant](integration/pockettenant.md) |
| 查阅历史选择 | [ADR 0001 独立仓库与原消费安排](decisions/0001-independent-repository-and-consumption.md) · [ADR 0002 DuckLake M1/M2 首版实施](decisions/0002-ducklake-first-and-phased-client-scope.md) · [M1/M2 首版实施计划](development/first-implementation-plan.md) · [源码研究索引](references/source-review-20261201.md) |
| 维护文档和发行候选 | [文档维护约定](maintenance.md) · [SDK 版本与交付](development/sdk-delivery.md) · [稳定规范](../openspec/specs/public-sdk-delivery/spec.md) · [治理归档](../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/proposal.md) |

[返回项目首页](../README.md)
