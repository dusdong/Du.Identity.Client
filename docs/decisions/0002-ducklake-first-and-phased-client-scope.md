# ADR 0002：以 DuckLake 为主实施工作区，按能力分阶段交付

日期：2026-12-02。

状态：**已接受为文档实施基线。** 用户已授权按本轮建议更新；运行实现、消费者采用及发布仍未开展。

## 1. 背景与依据

ADR 0001 采用独立 Client 仓，并以 PocketTenant 的现成桌面协议、浏览器和会话代码作为首版提取输入。该方案优先考虑桌面源码的完整性。

用户进一步指出 DuckLake 已基本稳定，PocketTenant 还有较多 OpenSpec 工作未完成，提出把 DuckLake 调整为主实施工作区和首个消费者。本次重新评估重视相关合同的收敛程度、改动的独立性和可验证性；任务数量本身不作为代码质量判断。

- DuckLake 已通过公开协议消费独立 Du.Identity Host，SDK 和 Onboarding 都有可提取的机器令牌入口。[独立服务边界](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/docs/architecture/independent-identity-service-consumption.md) · [SDK 提供器](https://github.com/dusdong/Du.DuckLake.Client/blob/5050e8576a9e4453d71378ae39e04d32c6f1357a/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs) · [Onboarding 提供器](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/src/Du.DuckLake.Onboarding/Adapters/OAuthClientCredentialsTokenProvider.cs)
- PocketTenant 当时的主计划仍有正式桌面验收与跨平台存储合同待收敛，公共提取会同时触及更多产品边界。[固定任务账本](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/openspec/changes/adopt-audited-identity-baseline-pockettenant/tasks.md)
- Client 仓目前仅有文档，尚无已发布 API 或已采用的运行组件，调整次序无需迁移存量消费者。[原文档基线](https://github.com/dusdong/Du.Identity.Client/tree/e8227b533600472ac7b95baa6afd0d1a5246f7af)

“DuckLake 更适合首阶段”指相关固定组合与边界更收敛。发布准备记录区分原受测组合与后续树；更新四个子仓的另一分支尚在还原阶段阻断，不能把旧通过结果赋予最新组合。[发布条件](https://github.com/dusdong/Du.DuckLake.Workspace/blob/7a0b928cef0c6b168bd316ac32086a0b6d17b5f2/docs/codebase/CONCERNS.md) · [升级组合记录](https://github.com/dusdong/Du.DuckLake.Workspace/blob/2cf7c9b2532cad2e2d5c16f1a5ac0fb85493b608/docs/acceptance/submodule-masters-20261201/README.md)

## 2. 决策

### 公共源码归属保持不变

Du.Identity.Client 独立维护公共源码、API、测试、样例和版本。Du.Identity 继续维护服务端；消费者负责产品适配和实际采用。无需新建另一个 Client.Workspace。

### DuckLake 承担首阶段实施与消费

Du.DuckLake.Workspace 负责联合开发与组合验证。M1 先提取 SDK 令牌提供器并回接，M2 再让 Onboarding 采用。公共代码从第一次修改起就进入 Client 仓，产品只保留必要适配。

SDK 与 Onboarding 是同一产品的两个调用位置，用来检验不同认证方式、凭据来源、scope 与缓存约束。跨产品采用需由 PocketTenant 或其他产品的实际接入证明。

### 首版聚焦机器客户端

第一阶段先建立 `Du.Identity.Client`，覆盖 Client Credentials 请求、有效期、缓存、并发、取消、错误和凭据接入。机器客户端首版出口为 M1 + M2。

D1 再按真实需求建立 Desktop 能力，与 PocketTenant 完成交互式登录、浏览器回调、Refresh Token 会话、恢复和注销的产品接入。Web 扩展按实际共性评估，不设为两阶段之间的强制任务。

### 验证按能力融入实施

Client 保留独立构建和隔离消费入口。M1/M2 使用 DuckLake 已有独立 Host 验证公开协议边界，Identity.Workspace 在需要时补充服务侧对照。无须为相同事实重复完成整个工作区验证。

三平台原生要求继续有效，按机器客户端与桌面能力分别声明。机器阶段通过不代表桌面浏览器或存储通过。正式产品采用仍按消费者适用要求为新组合取得证据。

### 协议库选择与产品策略分别处理

DuckLake 当前两个机器入口直接构造 HTTP 请求；不能把旧桌面方案中的“保留现用 Duende”当作机器路径事实。首个实现变更明确内部协议实现选择并保留已验证行为，PocketTenant 的 OidcClient 来源留给 D1。

公共 API 不反向依赖服务端 Core、身份数据库、业务 SDK 或桌面 UI。scope 策略、凭据读取授权、ResourceGrant、业务准入与 Onboarding Saga 仍由产品负责。

### PortableLocal 独立并行

服务端秘密、私钥、Data Protection、HTTPS 与 PocketTenant 会话后端有各自的产品工作。它们可与 Client 各阶段并行，不等待机器、Web 和 Desktop 全部完成。Client 不把系统密码库作为隐式必需后端。

## 3. 对 ADR 0001 的影响

| 原决定 | 当前处理 |
| --- | --- |
| 独立 Client 仓、源码归属、服务端和产品边界 | 继续有效 |
| PocketTenant 首工作区，DuckLake 第二产品 | 由本 ADR 的 DuckLake 优先安排替代 |
| 独立 Host 对照固定由 Identity.Workspace 承担 | 改为在对应阶段验证，优先复用满足要求的现有环境 |
| 首版保留 Duende / OidcClient 的桌面提取安排 | 限定为旧方案及 D1 来源；机器首版明确评估自己的协议实现 |
| 业务授权、存储选择显式保留，不预建空工作区 | 继续有效 |

原 ADR 正文保留，顶部标注部分替代关系。日期化源码研究仍解释当时事实，不通过改写历史来制造已完成的新采用。

## 4. 收益、代价与限制

| 影响 | 实施处理 |
| --- | --- |
| 首包改动集中，能直接用既有机器调用验证 | SDK 提取后立即回接，再用 Onboarding 约束检验接口 |
| 首版不覆盖用户桌面登录与持久会话 | 在 D1 保留完整要求，当前不宣称桌面能力完成 |
| 首产品可能带入机器客户端假设 | 保持依赖边界和隔离消费，后续用 PocketTenant 验证另一类消费者 |
| DuckLake 仍有升级和发布准备事项 | 明确固定输入，必要修复单独记录，不把全部升级绑到组件提取 |
| 工作区改序不会自动解除 Keychain 强依赖 | PortableLocal 产品工作并行推进，结果按各自范围确认 |

如果首要目标转为尽快交付 PocketTenant 的桌面能力，可以重新安排 D1 优先级；不因此把机器阶段的结果换算成桌面完成。

## 5. 文档落点

[路线图](../product/roadmap.md)维护当前阶段；[首版实施计划](../development/first-implementation-plan.md)维护 M1/M2 工程安排；[验收约定](../quality/acceptance.md)分别维护机器与桌面出口。具体执行任务在实现时进入相应 OpenSpec change，不新增第二套任务账本。

[ADR 0001](0001-independent-repository-and-consumption.md) · [文档导航](../README.md)
