# Du.Identity.Workspace 源码联调与实包验证

Workspace 管理开发 AppHost、固定组合与独立服务成品。客户端 SDK 的公共 API、样例、源码和包由 Du.Identity.Client 维护。

## 1. 当前开发与采用入口

| 你的任务 | 使用入口与证据 |
| --- | --- |
| 源码联调 | 按 [Workspace 开发指南](https://github.com/dusdong/Du.Identity.Workspace/blob/58cbe8f040f61b9574ad9575f63c173254ee0793/docs/architecture/client-joint-development.md)固定三仓输入并启动开发 AppHost。2026-12-04 的 macOS ARM64 Development 现场覆盖机器源码断点及 Desktop 源码浏览器登录、刷新和退出。 |
| 验证冻结原包 | 同一 macOS ARM64 Development 宿主还使用隔离源与缓存，验证机器原包 `0.1.0-preview.2` 和桌面原包 `0.1.0-preview.2` 的实际加载及协议路径。实际 SDK 版本、包和二进制摘要见[四条客户端路径](https://github.com/dusdong/Du.Identity.Workspace/blob/74a0b3c6f358952074fc38538134bd233a759a81/openspec/changes/archive/2026-12-04-refresh-three-repo-development-baseline/verification-clients.md)。 |
| 查看 Workspace 的正式包采用 | [统一采用入口](https://github.com/dusdong/Du.Identity.Workspace/blob/58cbe8f040f61b9574ad9575f63c173254ee0793/adoption/README.md)给出冻结原件、平台、适用场景和复核方式。其他工作区按自己的固定证据确认采用。 |
| 运行独立 Web 成品 | [Workspace 成品说明](https://github.com/dusdong/Du.Identity.Workspace/blob/58cbe8f040f61b9574ad9575f63c173254ee0793/docs/operations/independent-web-development.md)提供首次准备、启动与清理。2026-12-05 实测范围为 [`osx-arm64` Development 内部候选](https://github.com/dusdong/Du.Identity.Workspace/blob/58cbe8f040f61b9574ad9575f63c173254ee0793/docs/acceptance/independent-web-development-osx-arm64.md)。服务端过程与客户端实包资格各有回执。 |

工作区源码与正式采用的冻结原包可以来自不同候选。验证时以固定输入和实际加载记录确定版本。

## 2. 按阶段确定联调目标

M1/M2 需要证明隔离客户端能通过公开协议连接独立 Du.Identity Host，不依赖 DuckLake 或 PocketTenant 的业务模型、路径、UI 和身份数据库。Identity.Workspace 只补充实际存在的环境或协议覆盖缺口，不单独构造另一套产品采用前置条件。

| 场景 | 应观察到的结果 |
| --- | --- |
| M1：机器客户端 | 通过明确的服务地址、已登记 Client、凭据和 scope 获取可供目标 API 消费的 Access Token |
| M1：错误与并发 | 错误凭据、scope、无效响应、超时和取消被正确处理；缓存与并发行为符合选定合同 |
| M2：消费差异 | SDK 与 Onboarding 的认证方式、凭据来源和 exact scope 约束均保持明确 |
| M1/M2：隔离 | 独立样例不带入产品业务模型；不同身份上下文不串用缓存 |
| D1：交互对照 | 按新增范围补充授权码、S256、state/nonce、回调、用户刷新和退出等场景 |

以上场景用于规划新的组合检查。机器客户端到期后重新申请令牌。Desktop 还需分别验证协议 state、长期会话状态、重启恢复和注销。

## 3. 开发组合与运行边界

公共客户端项目应在自己的仓库内独立构建和测试。Workspace 可按现有固定源码方式引用 Client 候选，或消费由该候选构建的包；联调记录须说明本轮使用哪一种方式，避免把工作树中的另一份输出当作受测组件。

需要本工作区补充验证时，采用小型联调入口并复用已有独立服务组合。M1/M2 的入口只消费 Client 基础项目，执行机器取令牌及相关负例；D1 才按实际需要接入桌面项目、浏览器和 loopback。环境准备及客户端登记继续使用服务及工作区的受控入口。

运行时不要求连接者拥有身份服务源码、Aspire 或身份数据库。引用源码是开发装配方式，协议调用仍以服务公开契约为边界。共享组件不得反向依赖真实 Workspace。[工作区协作边界](https://github.com/dusdong/Du.Identity.Workspace/blob/f236d99193c91fdc0d4b9e1866b382688f83974f/AGENTS.md)

## 4. 输入和输出

联调输入应包含 Client 与服务端固定提交、隔离候选来源、实际操作系统、非秘密客户端配置、服务就绪及登记状态。M1/M2 记录认证方式、凭据来源和缓存上下文；D1 再补充回调和会话后端。实际密码、Client Secret、令牌与私钥不得写入仓库或共享报告。

输出保留足以复核的运行结果：各场景通过、失败或未执行，失败阶段，以及本次资源的终态。组件编译成功和旧服务端测试通过都不能替代新 Client 的实际协议结果；独立联调通过也不自动变成 DuckLake 或 PocketTenant 的正式采用。

三平台原生目标按阶段落实：M1/M2 验证机器客户端及实际依赖，D1 补充浏览器、回调和会话后端。Docker、虚拟机或平台编译结果不替代对应原生结果。独立 Host 联调也不能代替产品业务准入和安装生命周期验收。

## 5. 与另两个消费者的分工

DuckLake 提供 M1/M2 机器客户端首版闭环；本工作区按需补充独立服务对照；PocketTenant 在 D1 提供桌面能力与跨产品采用。各环境共享客户端源码，不共享未经声明的状态、安装目录或身份上下文。Web 按需后续实施，不构成这些阶段之间的强制关卡。

实施顺序见[首版实施计划](../development/first-implementation-plan.md)，公共边界见[架构总览](../architecture/overview.md)，验收分层见[验收范围](../quality/acceptance.md)。当前阶段见[路线图](../product/roadmap.md)，本轮读取的固定来源见[源码阅读记录](../references/source-review-20261201.md)。
