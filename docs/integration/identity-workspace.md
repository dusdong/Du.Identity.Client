# Du.Identity.Workspace 独立服务联调

> 状态：设计基线，待接入。维护日期：2026-12-01。

Du.Identity.Workspace 在第一版中提供独立身份 Host 联调环境，用来验证公共客户端离开 PocketTenant 后仍可使用。公共客户端源码、组件测试和版本归属 Du.Identity.Client；Workspace 只承担环境组合与相应联调记录。

## 1. 当前事实与采用边界

本轮核对的 Workspace 为 [`f236d991`](https://github.com/dusdong/Du.Identity.Workspace/tree/f236d99193c91fdc0d4b9e1866b382688f83974f)。其 README 说明：工作区负责开发 AppHost、组合与验收，通过 `components/Du.Identity` 固定服务源码，当前采用记录绑定服务 `3bdf51e056f320117256ae4d6a780d286b040faf`。[工作区说明](https://github.com/dusdong/Du.Identity.Workspace/blob/f236d99193c91fdc0d4b9e1866b382688f83974f/README.md) · [子模块声明](https://github.com/dusdong/Du.Identity.Workspace/blob/f236d99193c91fdc0d4b9e1866b382688f83974f/.gitmodules)

该服务版本与 PocketTenant、DuckLake 本轮核对的输入不同。实施时须明确客户端提交、服务端提交及实际配置；已有 Workspace 通过记录仅证明原组合，不能作为新 Client 的验证结果。

本页计划不要求先全面升级 Workspace。若当前固定服务缺少首版需要的登记能力，应明确选择并验证相应服务候选，不能通过直接修改身份数据库、放宽回调校验或隐式重建来补齐。

## 2. 最小联调目标

第一版需要验证的是：一个不引用 PocketTenant SDK、业务模型、路径或 UI 的客户端，能通过公开协议连接独立 Du.Identity Host。

| 场景 | 应观察到的结果 |
| --- | --- |
| 显式配置 | 从受控输入取得 Issuer、ClientId、scope 和精确回调，错误配置明确拒绝 |
| 交互登录 | 使用已登记 public Client，完成授权码与 S256 PKCE；客户端不持有 Client Secret |
| 协议校验 | 错误 Issuer、state、nonce、回调或无效令牌被拒绝 |
| 刷新 | 刷新结果保持同一身份上下文，明确处理失效和取消 |
| 退出 | 本地注销与远端结束会话分别记录，远端失败不能恢复已清除的本地会话 |
| 清理 | 关闭客户端后，回调监听器和本次拥有的运行资源正确释放 |

上述内容是待执行的验证要求。协议 state 的防重放状态与长期 Refresh Token 会话存储应分别处理，不能把一次登录成功等同于重启恢复成功。

## 3. 拟议组合方式

公共客户端项目应在自己的仓库内独立构建和测试。Workspace 可按现有固定源码方式引用 Client 候选，或消费由该候选构建的包；联调记录须说明本轮使用哪一种方式，避免把工作树中的另一份输出当作受测组件。

建议只增加一个小型联调入口，复用已有独立身份服务组合。入口负责启动客户端交互、展示安全状态和结束运行，不再建设完整产品桌面壳。浏览器与 loopback 适配由计划中的 `Du.Identity.Client.Desktop` 提供；环境准备及身份客户端登记继续由服务及工作区的受控入口负责。

运行时不要求连接者拥有身份服务源码、Aspire 或身份数据库。引用源码是开发装配方式，协议调用仍以服务公开契约为边界。共享组件不得反向依赖真实 Workspace。[工作区协作边界](https://github.com/dusdong/Du.Identity.Workspace/blob/f236d99193c91fdc0d4b9e1866b382688f83974f/AGENTS.md)

## 4. 输入和输出

联调输入应包含：Client 与服务端固定提交、非秘密客户端配置、实际操作系统、回调方式、选定会话后端，以及服务就绪和客户端登记状态。实际密码、Client Secret、令牌与私钥不得写入仓库或共享报告。

输出保留足以复核的运行结果：各场景通过、失败或未执行，失败发生在哪个阶段，以及监听器和临时对象的终态。组件编译成功、原服务端测试通过或浏览器已经打开，都不能替代本轮协议结果。

三平台原生要求覆盖真实使用的浏览器、回调和后端；Docker、虚拟机或平台编译结果不替代相应的原生产品结果。此处的独立 Host 联调也不能替代 PocketTenant 的业务准入和安装生命周期验收。

## 5. 与另两个消费者的分工

PocketTenant 提供第一条真实桌面产品流程；本工作区提供独立服务对照；DuckLake 再提供另一产品的机器客户端场景。三者共享客户端源码，不共享未经声明的状态、安装目录或会话身份。

实施顺序见[首版实施计划](../development/first-implementation-plan.md)，公共边界见[架构总览](../architecture/overview.md)，验收分层见[验收范围](../quality/acceptance.md)。当前阶段见[路线图](../product/roadmap.md)，本轮读取的固定来源见[源码阅读记录](../references/source-review-20261201.md)。
