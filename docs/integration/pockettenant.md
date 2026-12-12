# PocketTenant 桌面开发回接与跨产品采用

2026-12-12 治理复核。

PocketTenant 候选 B 已在本地消费专题的实际桌面入口回接 `Du.Identity.Client.Desktop 0.1.0-preview.2`。该候选的安装包与锁文件可用于说明开发接线。PocketTenant 负责装配、业务准入、UI 和凭据绑定。 [开发包重建与摘要](../development/machine-client.md#逐次读取凭据与表单认证) · [阶段调整决策](../decisions/0002-ducklake-first-and-phased-client-scope.md)

GitHub 身份专题 `8e64c9f5` 可查服务内嵌代码及第 7 包正式现场 0/4。SDK 回接及其局部测试属于本地开发候选。默认分支采用、正式现场和 Production 以对应产品回执为准。 [内嵌装配](https://github.com/dusdong/PocketTenant/blob/8e64c9f5b99a5af4b0542242e8f51164de51d02d/src/PocketTenant.Api/Security/EmbeddedIdentityServices.cs#L20-L61) · [正式现场任务](https://github.com/dusdong/PocketTenant/blob/8e64c9f5b99a5af4b0542242e8f51164de51d02d/openspec/changes/adopt-audited-identity-baseline-pockettenant/tasks.md#L5-L13)

## 专题 preview.7 的增强注销

Client 专题 `codex/pockettenant-n1-candidate-e` 的 `1b534c1` 将机器和桌面都声明为 `0.1.0-preview.7`，桌面新增刷新令牌撤销及本地、撤销与浏览器三个阶段的可观察结果。截至本轮核对，该专题未进入 Client `main`。主线已提供显式本地退出和浏览器注销，其接口及回执分别确认。PocketTenant 正式现场与采用继续由产品账本确认。[Client 专题说明](https://github.com/dusdong/Du.Identity.Client/blob/1b534c1f6ced7b72cc0749efbd8134d20e6412b8/src/Du.Identity.Client.Desktop/README.md) · [主线本地退出和浏览器注销](../architecture/client-lifecycle.md#7-d1注销关闭与迟到结果)

## 1. 实施输入

候选 B 的开发接线始于本地产品工作树 `fadbe081d25217ffe840dd291fcd049532d18236`，它登记的 N2 消费者为 `e6c5ef3c1802ea67e8372639859bdbfe2b713c80`。后续本地产品提交 `f4c85af8bc` 固定候选 B 两份包、桌面项目引用、锁文件和控制器接线。产品 Du.Identity 服务固定为 `082072b09c964616baa9e51bddf9218e0908e32e`，共同 Framework 为 `287bb3136fba7b25aaa83a1688c8377d7dbec464`。本仓基线为 `6f66088797ae2a06335424b8bcb178a10a849c50`。下表的旧提交链接用于定位原型。开发候选的实包摘要、运行命令和结果随产品本批交接登记。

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

## 3. D1 接入

1. 产品的 `DesktopIdentityController` 构造 `DesktopIdentityProtocol` 适配层。适配层把产品上已校验的 Issuer、ClientId、scope、三个预期端点和两个回调传给 `DesktopOidcClient`，把本机 HTTPS 策略传给协议，把现有产品提示传给 `DesktopLoopbackBrowser`。
2. 公共包验证 discovery、授权码和 PKCE、签名、issuer、audience、nonce、回调及 state。刷新和注销复用公共协议。协议返回成功即代表已完成刷新兑换；产品在准入取消时据此重新认证。
3. PocketTenant 使用本次令牌调用 Admin SDK 的 `/api/users/me`，仅允许活跃 Human 且 issuer/subject 匹配。产品继续持有 profile、物理租约、实际存储和 UI。
4. 实际控制器通过 `DesktopSessionCoordinator` 串行刷新、按代次提交与撤销。`BoundDesktopSessionStorage` 校验产品的 issuer、client、profile 和隔离键，再把会话凭据映射到原存储格式。
5. 本地开发包由产品的 `app/nuget` 和 NuGet 锁文件提供。独立重建用新源、相同 SDK 与固定路径映射，并由产品通过 `PocketTenantDesktopIdentityPackageSource` 指定。恢复步骤详见 PocketTenant 的 `docs/desktop/build.md`。

## 4. D1 接入验证

产品主流程为：登录、调用业务 API、刷新、退出应用、重启恢复、注销、再次启动不恢复。定向验证同时覆盖错误回调、取消、超时、并发刷新、切换 profile 和注销后的迟到响应。

| 边界 | 接受条件 |
| --- | --- |
| 产品授权 | 身份协议成功但业务准入失败时，不建立可用产品会话 |
| 生命周期 | 注销或切换隔离上下文后，旧请求不能提交会话 |
| 持久化 | 同一受控上下文可恢复，不同安装/profile/Issuer/Client/Subject 不串用 |
| 原生适配 | 按 macOS、Windows、Linux 分别记录浏览器、回调和选定后端的实际结果 |
| 依赖 | Client 独立构建不需要 PocketTenant、身份数据库或桌面 UI |

验证沿用已有有效行为测试，并补充抽取边界。公共组件通过与 PocketTenant 实际采用通过分别记录；不因本次提取重写历史候选的结论。

Client 独立构建与组件测试继续适用；独立 Host 对照按 D1 新增的交互行为补充受影响场景。M1/M2 的 DuckLake SDK 与 Onboarding 属于同一产品，D1 完成 PocketTenant 实际采用后才形成跨产品采用证据。机器客户端首版无需等待本阶段全部桌面流程完成。

## 5. 与 PortableLocal 的衔接

存储后端由产品显式选择，公共会话机制不在内部隐式强制 Keychain。PortableLocal 接入需覆盖完整的保存、恢复、注销和隔离行为；客户端通过并不代表服务端初始化秘密、OIDC 私钥、Data Protection 或 HTTPS 私钥已完成改造。

PocketTenant 主计划中的 PortableLocal 产品合同和实现可以独立并行，不必等待 M1/M2 或全部 D1 公共化完成。PocketTenant 按已选定的存储合同装配公共会话接口，后端选择、恢复与故障结果由产品候选分别验证。

下一步见[首版实施计划](../development/first-implementation-plan.md)与[验收范围](../quality/acceptance.md)。公共边界见[架构总览](../architecture/overview.md)，阶段状态只在[路线图](../product/roadmap.md)维护，固定来源见[源码阅读记录](../references/source-review-20261201.md)。
