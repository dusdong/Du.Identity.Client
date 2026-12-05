# 路线图与当前状态

更新日期：2026-12-02。此页是本仓交付进度的统一入口。

## 当前状态

12 月 5 日，DuckLake 正式组合采用 SDK `0.1.0-preview.26` 与公共机器包 `0.1.0-preview.8`，适用的 W-R 与 W-A 各通过 18/18。D1 仍按 PocketTenant 固定候选核实桌面登录、会话持久化和业务准入。[当前组合](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md) · [机器客户端当前采用](../development/machine-client.md#ducklake-当前采用)

机器客户端首版 **M1 + M2 已完成**。M2 当轮的 DuckLake SDK `0.1.0-preview.23` 与 Onboarding 两个管理面正式采用公共 Client `0.1.0-preview.2`。M2 当轮 Workspace W-R 和 W-A 均通过 18/18，Barn Linux ARM64 和 macOS ARM64 客体均通过同包受信 HTTPS 验证。D1 已形成包含协议、浏览器和会话协调的 PocketTenant 开发包。 [M2 正式采用证据](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/README.md) · [M1 历史回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9b42f526806ea539e292605fe3c2d8443d88661c/docs/acceptance/machine-client-m1-formal/README.md) · [公开 API 与包输入](../development/machine-client.md)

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
| D1 桌面能力与 PocketTenant 跨产品采用 | 提取交互式协议、浏览器与持久会话并回接真实产品 | Client / Desktop + PocketTenant | 实际登录、业务准入、刷新、重启恢复、注销和声明平台流程通过 | 协议、浏览器与会话协调已进入开发组合，现场验收待对应候选 |

机器客户端首版的最小实现出口是 **M1 + M2**。M1 中公共提取与 SDK 回接按行为交替推进，不先完成所有抽象。M2 的 SDK/Onboarding 两个入口属于同一产品；D1 或其他产品实际采用后，才声明跨产品复用。

Web 首次登录、Cookie/票据和 API Bearer 验证保持各自宿主职责。后续只有出现明确共性时才安排相应扩展，不把 Web 全面改造作为进入 D1 的前置条件。

## 下一项工作

D1 按 PocketTenant 的实际接入验证交互式登录、桌面会话与跨产品复用。 [PocketTenant 接入](../integration/pockettenant.md)

## 与既有产品工作的衔接

DuckLake 新 Client 采用沿用其适用的组合验证要求。局部行为测试支持开发判断，不能代替声明正式采用所需的结果；也不为本次提取预设所有工作区全量升级或发布准备。

PocketTenant 原身份采用、现场候选和 PortableLocal 产品合同由其原计划维护。Client 改序不改变原工作包完成情况。PortableLocal 的设计、服务端后端和产品采用可与 M1/M2/D1 并行，客户端会话结果不代替服务端私钥或 HTTPS 改造。

## 更新本页时需要的信息

真实交付后记录 Client、消费者与身份服务的版本组合，说明实际平台、已通过范围和剩余事项。未执行直接标为未执行，不沿用其他仓库的历史通过数量。

行为标准维护在[验收约定](../quality/acceptance.md)，源码事实维护在[研究索引](../references/source-review-20261201.md)。进入实现后，具体执行任务由对应 OpenSpec change 维护，本页保留阶段状态并链接该变更。

[文档导航](../README.md)
