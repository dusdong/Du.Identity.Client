# PocketTenant 首个产品接入

> 状态：设计基线，待接入。维护日期：2026-12-01。

PocketTenant 是 Du.Identity.Client 第一版的主实施工作区和首个真实消费者。公共实现从第一天直接写入独立 Client 仓库；PocketTenant 负责装配、业务准入和实际产品流程。本文中的新增子模块与项目均为计划，尚未构成已完成的采用。

## 1. 已核对的输入

本轮阅读基线为 PocketTenant [`f692de74`](https://github.com/dusdong/PocketTenant/tree/f692de74f42c2bebbafb5561464c34200e9b399c)，其身份组件输入为 Du.Identity [`bad807fe`](https://github.com/dusdong/Du.Identity/tree/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c)。后续源码评审候选 [`fec0cdf5`](https://github.com/dusdong/PocketTenant/commit/fec0cdf5c3e8e642bb15c3f714ae36496dc2c18c) 是另一个输入；实施前应明确采用哪一组提交。

现有桌面代码已经包含协议登录、浏览器回调、刷新和会话管理。产品正式验收仍按原候选记账，不能把已有实现或旧测试结果直接计为新 Client 的通过证据。[产品任务账本](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/openspec/changes/adopt-audited-identity-baseline-pockettenant/tasks.md)

## 2. 代码提取地图

以下路径均相对于 PocketTenant 仓库。

| 现有入口 | 适合进入公共组件的内容 | 继续由产品负责的内容 |
| --- | --- | --- |
| [DesktopIdentityProtocol.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentityProtocol.cs) | Discovery、PKCE、state/nonce、协议结果校验、刷新和 Subject 连续性 | 调用 Admin SDK 查询业务用户及判断访问资格 |
| [DesktopLoopbackBrowser.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopLoopbackBrowser.cs) | 浏览器交互、loopback 请求约束、单次回调、取消和监听释放 | 产品提示文案、宿主生命周期接线 |
| [DesktopIdentitySession.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentitySession.cs) | 刷新协调、会话状态、恢复和注销后的迟到结果隔离 | 产品会话接受条件与状态展示 |
| [NativeDesktopSessionStore.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/Hosting/PocketTenant.Lifecycle/DesktopSessions/NativeDesktopSessionStore.cs) | 会话持久化协议及可注入存储边界 | 安装/profile 归属、维护检查和后端选择 |
| [DesktopIdentityController.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/PocketTenant.Desktop/Features/Identity/DesktopIdentityController.cs) | 通过公共接口发起身份操作 | 服务运行状态、profile、产品路径、UI 事件与用户反馈 |
| [WebIdentityProtocolClient.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Web.Admin/Infrastructure/Auth/WebIdentityProtocolClient.cs) | 令牌请求与通用结果校验 | `GetBusinessUserAsync` 及产品用户判断 |
| [WebIdentityAuthentication.cs](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/PocketTenant.Web.Admin/Infrastructure/Auth/WebIdentityAuthentication.cs) | 已确认重复的协议配置策略 | 业务 Claims 投影、Cookie/UI 接线、页面跳转 |

不能原样搬走整个协议类。当前桌面和 Web 代码都在协议成功之后查询 PocketTenant 业务用户；抽取后，登录、刷新和恢复仍须经过产品的业务准入，才能进入可用会话状态。

## 3. 拟议接入方式

1. 在 PocketTenant 工作区新增 `components/Du.Identity.Client` 子模块，远端为本独立仓库。
2. 公共源码写入 Client 子仓；首批引用计划中的 `Du.Identity.Client` 与 `Du.Identity.Client.Desktop` 项目。
3. PocketTenant 通过薄适配层提供 Issuer、ClientId、scope、精确回调、隔离上下文、存储后端和业务准入。
4. 公共实现提交并远端可达后，父仓用 gitlink 固定实际采用版本，记录本轮 Client 与服务端的组合。

公共客户端不得引用 PocketTenant SDK、Avalonia、产品路径或身份服务端 Core。首批保留现用 Duende 协议实现，避免同时改变提取边界和协议引擎。Web 首次登录仍可由 ASP.NET Core OIDC 处理器负责；优先复用已确认的请求和校验逻辑。[当前依赖](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/src/Directory.Packages.props)

## 4. 接入验证

产品主流程为：登录、调用业务 API、刷新、退出应用、重启恢复、注销、再次启动不恢复。定向验证同时覆盖错误回调、取消、超时、并发刷新、切换 profile 和注销后的迟到响应。

| 边界 | 接受条件 |
| --- | --- |
| 产品授权 | 身份协议成功但业务准入失败时，不建立可用产品会话 |
| 生命周期 | 注销或切换隔离上下文后，旧请求不能提交会话 |
| 持久化 | 同一受控上下文可恢复，不同安装/profile/Issuer/Client/Subject 不串用 |
| 原生适配 | 按 macOS、Windows、Linux 分别记录浏览器、回调和选定后端的实际结果 |
| 依赖 | Client 独立构建不需要 PocketTenant、身份数据库或桌面 UI |

验证沿用已有有效行为测试，并补充抽取边界。公共组件通过与 PocketTenant 实际采用通过分别记录；不因本次提取重写历史候选的结论。

首版最小实现出口还包括 Client 仓库独立构建与测试，以及一条独立身份 Host 对照场景。DuckLake 的第二产品采用紧接着推进，不作为这条桌面闭环的前置条件；完成之前不能宣称公共组件已经跨产品采用。

## 5. 与 PortableLocal 的衔接

存储后端由产品显式选择，公共会话机制不在内部隐式强制 Keychain。PortableLocal 接入需覆盖完整的保存、恢复、注销和隔离行为；客户端通过并不代表服务端初始化秘密、OIDC 私钥、Data Protection 或 HTTPS 私钥已完成改造。

下一步见[首版实施计划](../development/first-implementation-plan.md)与[验收范围](../quality/acceptance.md)。公共边界见[架构总览](../architecture/overview.md)，阶段状态只在[路线图](../product/roadmap.md)维护，固定来源见[源码阅读记录](../references/source-review-20261201.md)。
