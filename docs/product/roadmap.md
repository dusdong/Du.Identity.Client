# 路线图与当前状态

更新日期：2026-12-05。此页是本仓交付进度的统一入口。

## 当前状态

机器客户端首版 **M1 + M2 已完成**。DuckLake SDK `0.1.0-preview.23` 与 Onboarding 两个管理面正式采用公共 Client `0.1.0-preview.2`。本轮 Workspace W-R 和 W-A 均通过 18/18，Barn Linux ARM64 和 macOS ARM64 客体均通过同包受信 HTTPS 验证。D1 已在 PocketTenant 本地候选 B 回接 Desktop 登录与会话 SDK。产品正式采用继续以对应候选的验收回执为准。 [M2 正式采用证据](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/README.md) · [M1 历史回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9b42f526806ea539e292605fe3c2d8443d88661c/docs/acceptance/machine-client-m1-formal/README.md) · [公开 API 与包输入](../development/machine-client.md)

Workspace 在 2026-12-04 验证机器、桌面源码和冻结实包，另有三平台非生产桌面采用记录。具体版本和适用范围见[工作区联调与采用](../integration/identity-workspace.md)。

## 当前实施基线

- 公共源码、组件测试、契约和版本归独立 Client 仓。
- Du.DuckLake.Workspace 为主实施工作区，DuckLake 为首个产品消费者。
- 先提取并回接 SDK 的机器令牌机制，再让 Onboarding 采用同一公共实现。
- 第一阶段只建立所需基础 Client 项目；桌面能力由 D1 与 PocketTenant 一起推进。
- 独立 Host 和隔离消费验证融入相关阶段。DuckLake 环境满足要求时直接复用，Identity.Workspace 按需要提供对照。
- PortableLocal 的服务端和产品工作可以独立并行，不等待 Client 各阶段全部完成。

本次变更依据 [ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md)。[ADR 0001](../decisions/0001-independent-repository-and-consumption.md)中的独立仓库决定继续有效，其原执行顺序保留为历史。

## 阶段安排

| 阶段 | 目标 | 主要位置 | 可观察出口 | 状态 |
| --- | --- | --- | --- | --- |
| D0 文档基线 | 明确当前范围、职责和后续能力 | Client 仓 | 导航、设计和实施安排一致，历史决策可追溯 | 已完成 |
| M1 公共机制与 SDK 接入 | 提取机器令牌请求、有效期、缓存和并发机制，立即回接 SDK | Client 子仓 + DuckLake SDK，由 DuckLake Workspace 联合开发 | 独立构建与行为测试；SDK 保持接口和授权语义，完成真实取令牌及 API 调用 | 已完成，SDK 已正式采用 |
| M2 Onboarding 与机器客户端首版采用 | 用第二种调用约束检验公共实现，并完成首版组合采用 | Client + DuckLake Workspace / Onboarding | 凭据读取、认证方式、scope 和错误语义明确；独立消费成立，完成新组合适用的采用验证 | 已完成，DuckLake 两个入口已正式采用 |
| D1 桌面能力与 PocketTenant 跨产品采用 | 提取交互式协议、浏览器与持久会话并回接真实产品 | Client / Desktop + PocketTenant | 实际登录、业务准入、刷新、重启恢复、注销和声明平台流程通过 | 本地候选已回接，正式现场待对应候选 |

机器客户端首版的最小实现出口是 **M1 + M2**。M1 中公共提取与 SDK 回接按行为交替推进，不先完成所有抽象。M2 的 SDK/Onboarding 两个入口属于同一产品；D1 或其他产品实际采用后，才声明跨产品复用。

Web 首次登录、Cookie/票据和 API Bearer 验证保持各自宿主职责。后续只有出现明确共性时才安排相应扩展，不把 Web 全面改造作为进入 D1 的前置条件。

## 下一项工作

D1 按 PocketTenant 的实际接入验证交互式登录、桌面会话与跨产品复用。 [PocketTenant 接入](../integration/pockettenant.md)

## 与既有产品工作的衔接

DuckLake 新 Client 采用沿用其适用的组合验证要求。局部行为测试支持开发判断，不能代替声明正式采用所需的结果；也不为本次提取预设所有工作区全量升级或发布准备。

PocketTenant 原身份采用、现场候选和 PortableLocal 产品合同由其原计划维护。Client 改序不改变原工作包完成情况。PortableLocal 的设计、服务端后端和产品采用可与 M1/M2/D1 并行，客户端会话结果不代替服务端私钥或 HTTPS 改造。

## 维护关注点

- 同名预览版本的来源和摘要须随实际候选核对。专题 `9ac81038` 当前版本、GitHub `main` 的机器 preview.8 与 Workspace 冻结原包各有身份。组件行为通过、源代码联调和产品现场分别由[验证索引](../quality/acceptance.md)及[各消费者回执](../integration/identity-workspace.md)确定。
- Basic 缓存与刷新门闩按客户端实例和 scope 划分。Desktop 协调器按代次提交，产品仍负责跨进程持久化与租约。当前组件回执主要覆盖功能和隔离。[TODO] 没有本仓实际规模的吞吐量测量可引用。[生命周期](../architecture/client-lifecycle.md)
- 该基线下，`src/` 和 `samples/` 的追踪 C# 运行源码未发现 `TODO` / `FIXME` / `HACK` 词标记。`tests/` 的追踪 C# 测试另查亦未发现标记。测试缺口按受测范围记录，Workspace 的机器原包已有三端非生产实测；DuckLake M2 原记录中的 Windows 机器令牌与 NTFS 后端是不同覆盖项。PocketTenant 产品的原生正式现场以对应候选为准。[M2 回执](../development/machine-client.md#m2-正式采用) · [PocketTenant](../integration/pockettenant.md)

### 近 90 天变动

取 `9ac81038c0fa716403c4e060211f43829646f62a` 可见路径历史，2026-09-07 至 2026-12-05（Asia/Shanghai，含首尾）。每个提交对同一路径计一次。

| 路径 | 次数 | 关注原因 |
| --- | ---: | --- |
| `README.md` 与 `docs/development/machine-client.md` | 各 10 | 检查开发与冻结采用用语。 |
| `docs/product/roadmap.md` | 8 | 检查阶段状态、受测范围和来源。 |
| `src/Du.Identity.Client/Du.Identity.Client.csproj` | 6 | 机器源码与包版本。 |
| `src/Du.Identity.Client/MachineTokenClient.cs` | 4 | 同一实现内的两种策略与错误行为。 |

[扫描记录](../.codebase-scan.txt)来自该提交的 `git archive` 临时导出及同仓 Git 历史。项目、NuGet、MSTest、VSTest/xUnit 及样例入口已经人工核对。

- 证据见 [机器项目](../../src/Du.Identity.Client/Du.Identity.Client.csproj) · [机器实现](../../src/Du.Identity.Client/MachineTokenClient.cs) · [测试矩阵](../quality/acceptance.md#当前源码验证入口)

## 更新本页时需要的信息

真实交付后记录 Client、消费者与身份服务的版本组合，说明实际平台、已通过范围和剩余事项。未执行直接标为未执行，不沿用其他仓库的历史通过数量。

行为标准维护在[验收约定](../quality/acceptance.md)，源码事实维护在[研究索引](../references/source-review-20261201.md)。进入实现后，具体执行任务由对应 OpenSpec change 维护，本页保留阶段状态并链接该变更。

[文档导航](../README.md)
