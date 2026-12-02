# Du.Identity.Workspace 按需独立服务联调

> 状态：设计基线，联调按阶段需要安排；本轮未运行代码测试。维护日期：2026-12-02。

Du.Identity.Workspace 可提供独立身份 Host 对照环境。机器客户端首版由 DuckLake 的 M1/M2 组织实施，独立 Host 验证与隔离 Client 样例直接融入该阶段；DuckLake 现有独立 Host 已覆盖所需场景时，无需强制重复整套 Identity.Workspace。公共源码、组件测试和公开 API 始终归 Du.Identity.Client。[阶段调整决策](../decisions/0002-ducklake-first-and-phased-client-scope.md)

## 1. 当前事实与采用边界

本轮核对的 Workspace 为 [`f236d991`](https://github.com/dusdong/Du.Identity.Workspace/tree/f236d99193c91fdc0d4b9e1866b382688f83974f)。其 README 说明：工作区负责开发 AppHost、组合与验收，通过 `components/Du.Identity` 固定服务源码，当前采用记录绑定服务 `3bdf51e056f320117256ae4d6a780d286b040faf`。[工作区说明](https://github.com/dusdong/Du.Identity.Workspace/blob/f236d99193c91fdc0d4b9e1866b382688f83974f/README.md) · [子模块声明](https://github.com/dusdong/Du.Identity.Workspace/blob/f236d99193c91fdc0d4b9e1866b382688f83974f/.gitmodules)

该服务版本与 PocketTenant、DuckLake 本轮核对的输入不同。实施时须明确客户端提交、服务端提交及实际配置；已有 Workspace 通过记录仅证明原组合，不能作为新 Client 的验证结果。

本页计划不要求先全面升级 Workspace。若当前固定服务缺少首版需要的登记能力，应明确选择并验证相应服务候选，不能通过直接修改身份数据库、放宽回调校验或隐式重建来补齐。

## 2. 按阶段确定联调目标

M1/M2 需要证明隔离客户端能通过公开协议连接独立 Du.Identity Host，不依赖 DuckLake 或 PocketTenant 的业务模型、路径、UI 和身份数据库。Identity.Workspace 只补充实际存在的环境或协议覆盖缺口，不单独构造另一套产品采用前置条件。

| 场景 | 应观察到的结果 |
| --- | --- |
| M1：机器客户端 | 通过明确的服务地址、已登记 Client、凭据和 scope 获取可供目标 API 消费的 Access Token |
| M1：错误与并发 | 错误凭据、scope、无效响应、超时和取消被正确处理；缓存与并发行为符合选定合同 |
| M2：消费差异 | SDK 与 Onboarding 的认证方式、凭据来源和 exact scope 约束均保持明确 |
| M1/M2：隔离 | 独立样例不带入产品业务模型；不同身份上下文不串用缓存 |
| D1：交互对照 | 按新增范围补充授权码、S256、state/nonce、回调、用户刷新和退出等场景 |

上述内容均为待执行要求。机器客户端到期后重新申请令牌，不需要桌面浏览器或用户 Refresh Token 会话。D1 实施时，再分别验证协议 state 与长期会话状态；一次登录成功不能替代重启恢复和注销验证。

## 3. 拟议组合方式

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
