# 路线图与当前状态

更新日期：2026-12-02。此页是本仓交付进度的统一入口。

## 当前状态

**文档基线已按 DuckLake 优先方案修订，运行实现尚未开始。** 本次调整主实施工作区、首版能力范围和验收安排；未创建运行项目、接入消费者或执行协议测试。

| 对象 | 当前状态 |
| --- | --- |
| 独立 Git 仓库和文档体系 | 已建立，已修订 DuckLake 优先安排 |
| `Du.Identity.Client` 基础项目、公共 API 与组件测试 | 待实现 |
| DuckLake SDK 与 Onboarding 接入 | 待实施 |
| 独立消费入口与独立 Host 验证 | 待执行，融入机器客户端阶段 |
| `Du.Identity.Client.Desktop` 与 PocketTenant 桌面采用 | 后续 D1，未开始 |
| Web 专属扩展 | 后续按实际共性评估 |
| 三平台原生能力验证 | 待执行，按机器与桌面能力分别声明 |
| NuGet、Release、Tag 或生产发布 | 未开展 |

其他仓库既有实现、原型和验收记录仅作为设计输入，不转记为 Client 的代码、测试或采用结果。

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
| M1 公共机制与 SDK 接入 | 提取机器令牌请求、有效期、缓存和并发机制，立即回接 SDK | Client 子仓 + DuckLake SDK，由 DuckLake Workspace 联合开发 | 独立构建与行为测试；SDK 保持接口和授权语义，完成真实取令牌及 API 调用 | 未开始 |
| M2 Onboarding 与机器客户端首版采用 | 用第二种调用约束检验公共实现，并完成首版组合采用 | Client + DuckLake Workspace / Onboarding | 凭据读取、认证方式、scope 和错误语义明确；独立消费成立，完成新组合适用的采用验证 | 未开始 |
| D1 桌面能力与 PocketTenant 跨产品采用 | 提取交互式协议、浏览器与持久会话并回接真实产品 | Client / Desktop + PocketTenant | 实际登录、业务准入、刷新、重启恢复、注销和声明平台流程通过 | 未开始 |

机器客户端首版的最小实现出口是 **M1 + M2**。M1 中公共提取与 SDK 回接按行为交替推进，不先完成所有抽象。M2 的 SDK/Onboarding 两个入口属于同一产品；D1 或其他产品实际采用后，才声明跨产品复用。

Web 首次登录、Cookie/票据和 API Bearer 验证保持各自宿主职责。后续只有出现明确共性时才安排相应扩展，不把 Web 全面改造作为进入 D1 的前置条件。

## 下一项工作

按[首版实施计划](../development/first-implementation-plan.md)建立明确的机器客户端实现变更，在 DuckLake 工作区选定固定组合，联合开发 Client 与 SDK 适配。公共代码从第一次修改起就写入独立 Client 仓，消费方固定实际采用提交。

起步时核对各仓远端、gitlink 和本地已有改动。研究中的固定提交用于解释来源；选择新组合时记录其实际输入。组件提取与无关子仓升级分别管理，原回执继续只证明原组合。

## 与既有产品工作的衔接

DuckLake 新 Client 采用沿用其适用的组合验证要求。局部行为测试支持开发判断，不能代替声明正式采用所需的结果；也不为本次提取预设所有工作区全量升级或发布准备。

PocketTenant 原身份采用、现场候选和 PortableLocal 产品合同由其原计划维护。Client 改序不改变原工作包完成情况。PortableLocal 的设计、服务端后端和产品采用可与 M1/M2/D1 并行，客户端会话结果不代替服务端私钥或 HTTPS 改造。

## 更新本页时需要的信息

真实交付后记录 Client、消费者与身份服务的版本组合，说明实际平台、已通过范围和剩余事项。未执行直接标为未执行，不沿用其他仓库的历史通过数量。

行为标准维护在[验收约定](../quality/acceptance.md)，源码事实维护在[研究索引](../references/source-review-20261201.md)。进入实现后，具体执行任务由对应 OpenSpec change 维护，本页保留阶段状态并链接该变更。

[文档导航](../README.md)
