# 客户端验收范围与完成标准

2026-12-12 复核。本页维护阶段验收与证据入口。

按 [ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md)，Du.DuckLake.Workspace 是机器客户端首版的主实施工作区。阶段为 D0 文档、M1 公共机制与 SDK 接入、M2 Onboarding 与机器客户端首版采用、D1 桌面能力与 PocketTenant 跨产品采用。**首版出口是 M1 + M2**。当前状态仅在[路线图](../product/roadmap.md)维护，执行安排见[首版实施计划](../development/first-implementation-plan.md)。

DuckLake 已完成机器客户端首版正式采用。早期服务、SDK、产品与 PortableLocal 原型的证据继续绑定各自的原输入。 [M2 正式采用证据](https://github.com/dusdong/Du.DuckLake.Workspace/blob/3efa6028aa36a9e4e958596b0245d07c3aff9c55/docs/acceptance/machine-client-m2-formal/README.md)

## 1. 验证分工

| 位置 | 验证职责 | 验证通过后可支持的结论 |
|---|---|---|
| Du.Identity.Client 仓库 | 公共机制测试、依赖检查、独立 Client 示例 | 基础组件可独立构建、测试和通过协议消费服务 |
| Du.DuckLake.Workspace / SDK | M1 提取并回接 `ClientCredentialsAccessTokenProvider`，使用真实 API 验证 | 首个产品的 SDK 已采用公共机制 |
| Du.DuckLake.Workspace / Onboarding | M2 适配其凭据读取、scope 与认证方式，验证实际受影响路径 | 同一产品的另一消费入口采用完成，机器客户端首版闭环成立 |
| Du.Identity.Workspace | 统筹联合验收、兼容、版本推荐与受控分发 | 开发组合、原包回执与各消费者采用分别记录 |
| PocketTenant | D1 桌面登录、会话、存储与业务准入接入 | 相应桌面产品候选的能力与正式采用范围得到验证 |

机器阶段的独立 Host 与独立 Client 示例可以复用 DuckLake 已有的独立身份服务，并明确实际受测版本；无需另外强制运行整个 Du.Identity.Workspace。组件测试不要求检出或启动完整 DuckLake 产品图，真实 API 验证则使用相应产品环境。SDK 与 Onboarding 都属于 DuckLake，不能据两个入口通过就称为跨产品采用。

## 2. M1：公共机制与 SDK 接入

先对照 SDK 的现有行为提取公共请求与缓存机制，再回接原 SDK 接口。以下用例按受影响范围执行；具体测试名称与命令由实现提供，不预先记录通过数量。

| 范围 | 必要场景 | 可观察的通过条件 |
|---|---|---|
| 配置与端点 | 显式 Token Endpoint 或受控 Discovery、客户端身份、允许的 scope；缺失或错误配置 | 使用选定身份与端点，错误配置明确拒绝，不自动选择另一套配置 |
| 凭据 | 正常读取、缺失、读取失败、凭据上下文替换 | 仅使用约定来源；缺失或错误凭据不产生成功结果，不尝试其他来源 |
| 客户端认证 | SDK 当前使用的 HTTP Basic；错误认证材料；受控切换认证方式 | 请求符合显式配置，不静默从 Basic 切为 PostBody 或反向切换 |
| scope | 去空、去重、排序；不同 scope 集合；不允许的 scope | 保留 SDK 已约定的规范化与授权边界，不扩大权限；缓存只在正确上下文中复用 |
| 响应与有效期 | 正常响应；空 Token、无效 JSON、缺失或非法 `expires_in`；到期前重新申请 | 保留 SDK 已约定的有效期要求；不能因解析失败产生伪成功或延长可用期限 |
| 取消与超时 | 调用者取消、HTTP 超时、网络失败，包含等待并发门的请求 | 取消和错误按约定返回，释放等待/请求资源；失败不能写入有效 Token 缓存 |
| 并发与缓存 | 同一身份和 scope 并发申请；失败后重试；可用 Token 命中 | 保留并发合并和到期判断，只有有效结果可提交，不用失败结果污染可用状态 |
| 缓存隔离 | Issuer/端点、Client、scope、凭据上下文不同，或运行中替换配置 | 不因相同 scope 字符串而跨身份命中缓存；替换后的旧结果不能覆盖新上下文 |
| 错误与日志 | OAuth 错误、非成功 HTTP、服务端返回含敏感输入的错误文本 | 对外结果与诊断不包含 Secret、Token、认证头或原始敏感负载 |
| 实际消费 | 使用获得的 Token 调用所声明的 DuckLake API；无权访问的身份或 scope | 正常调用成功，权限由资源 API 按产品规则判断；公共库不以解析 Token 代替授权，也不擅自重放业务操作 |

SDK 的访问令牌提供接口及业务 API 行为由 SDK/产品适配保持。原实现中缓存归属某个提供器实例；抽取成公共服务后，不能把实例内的 scope 缓存直接变成缺少身份隔离的全局缓存。

## 3. M2：Onboarding 适配与机器首版出口

Onboarding 的 Identity Admin 和 DuckLake Provisioner 已接入公共表单认证。产品适配器分别读取两个管理面的凭据、执行精确 scope 集合校验并保留自己的到期策略。

| 范围 | 必要场景 | 可观察的通过条件 |
|---|---|---|
| 凭据用途 | 从 `ICredentialReader` 等产品入口读取指定凭据，读取失败或用途不匹配 | 产品掌握凭据来源和用途；公共库不扩大读取范围 |
| 精确 scope | 请求集合与配置相同、不同及含重复项 | 保留本入口的明确集合规则，不能因 SDK 规范化逻辑而放宽 Onboarding 的授权限制 |
| 认证方式 | 显式 PostBody 请求及错误凭据 | 按本入口配置发送，不被公共层默认 Basic 覆盖 |
| 有效期差异 | 缺失、非法或极短 `expires_in` | 在实现变更中明确现有默认值/修正规则保留或调整的决定，并验证变化；不能在提取时静默套用另一入口行为 |
| 请求和缓存策略 | 连续请求、两套凭据与一次换密 | 每次读取对应凭据并发送请求，保留配置 scope 顺序和调用方取消语义 |
| 产品路径 | 受影响的实际 Onboarding 操作、失败返回和重试路径 | 原业务约束与可诊断结果保留；不扩大为重写整个 Saga 或全部产品验收 |

首版的[独立机器样例](../../samples/MachineClient/Program.cs)只引用基础 Client。验收连接明确版本的独立 Du.Identity Host，检查机器取令牌及适用场景。该示例不能引用 DuckLake SDK、产品模型、身份数据库或同进程 `UseLocalServer()`。可复用 DuckLake 的服务组合与受控配置。

M1 + M2 可交付需要：基础组件独立构建和测试；SDK 与 Onboarding 的声明路径实际采用；独立 Client/Host 对照成立；所声明平台的机器能力有实际结果。这里只确认机器客户端首版，不包含浏览器登录、长期用户会话或跨产品桌面采用。

声明 DuckLake 正式采用时，还应按其现有适用流程为选定的新组合取得采用结果。局部组件或接入测试用于开发判断，不能替代该组合要求的正式验证；无需因此新增其他工作区的全量验收门槛。

当前采用组合的公共包、SDK 包、源码提交与平台证据集中登记在[DuckLake 当前采用](../development/machine-client.md#ducklake-当前采用)。M2 首版证据按原输入保留。

## 4. D1：桌面库、样例与产品会话

D1 由公共桌面库实现协议、浏览器回调和会话协调，PocketTenant 在实际产品入口验证宿主存储、业务准入及声明平台。独立控制台样例和组件测试各有入口。[桌面项目](../../src/Du.Identity.Client.Desktop/Du.Identity.Client.Desktop.csproj) · [样例测试](../../samples/DesktopClient/README.md#仓内样例测试) · [产品接入](../integration/pockettenant.md)

| 范围 | 必要场景 | 可观察的通过条件 |
|---|---|---|
| 交互协议 | Code + S256；错误 state、nonce、Issuer、精确回调；重复或超时回调 | 错误输入被拒绝，不能提交会话；完成、取消与超时后释放监听 |
| 令牌用途 | 需要客户端验证的 ID Token 出现错误签名、Audience、期限或 Subject | 拒绝错误身份材料；不把解析 Access Token 当作资源访问授权 |
| 刷新与迟到结果 | 并发刷新、Subject 变化；登录/刷新中注销或切 profile | 协调刷新并校验身份连续性；旧结果不能发布或持久化为新会话 |
| 恢复与隔离 | 正常退出后跨进程恢复；过期、损坏、撤销、缺失记录或错误上下文 | 仅接受同一产品/安装、profile、Issuer、ClientId、Subject 内的有效会话；不自动重建秘密掩盖故障 |
| 持久化故障 | 保存、替换、撤销、删除中断或失败 | 重启状态符合提交与撤销语义；完整注销后不因遗留分片恢复，未完成部分明确报告 |
| 注销与关闭 | 本地清除、远端退出失败、正常关闭应用 | 显式注销与正常关闭分开；远端失败不能恢复本地身份，关闭可按合同保留恢复材料 |
| 产品准入 | 登录、刷新、恢复时业务用户禁用、绑定缺失或权限撤销 | PocketTenant 保留业务准入检查，不把协议成功直接当作产品访问授权 |
| 日志与错误 | 登录、刷新、回调和存储故障 | 不输出密码、Secret、Token、私钥或原始敏感负载 |

D1 状态转换见[客户端生命周期](../architecture/client-lifecycle.md)，存储见[凭据与会话](../architecture/credential-storage.md)。分别记录组件、独立样例、Du.Identity.Workspace 非生产采用、PocketTenant 本地开发回接和正式产品现场。[Du.Identity.Workspace 采用](../integration/identity-workspace.md) · [PocketTenant 证据范围](../integration/pockettenant.md)

### 当前源码验证入口

`Du.Identity.Client.slnx` 包含机器库 MSTest 4.5.3 和桌面库 xUnit 2.9.3 测试。桌面库和样例的适配器是 VSTest。2026-12-04 的 Du.Identity.Workspace 三仓验收固定 Client `a3b5fbf`，macOS ARM64 Release 机器库 61 项、桌面库 44 项通过，零失败、零跳过。[组件回执](https://github.com/dusdong/Du.Identity.Workspace/blob/74a0b3c6f358952074fc38538134bd233a759a81/openspec/changes/archive/2026-12-04-refresh-three-repo-development-baseline/verification-components.md)

独立控制台的跨进程恢复测试位于另一个项目，按其锁定包和隔离 NuGet 源执行。[解决方案](../../Du.Identity.Client.slnx) · [机器测试项目](../../tests/Du.Identity.Client.Tests/Du.Identity.Client.Tests.csproj) · [桌面测试项目](../../tests/Du.Identity.Client.Desktop.Tests/Du.Identity.Client.Desktop.Tests.csproj) · [样例测试入口](../../samples/DesktopClient/README.md#仓内样例测试)

机器测试以注入的 HTTP handler 和时钟检查认证、缓存、并发和错误返回。桌面组件用协议、时钟和存储替身验证操作代次，loopback 测试直接验证回调生命周期。样例测试用隔离 NuGet 源的冻结包，启动 .NET 子进程验证权限、进程锁和会话恢复。仓内测试项目和样例入口未见覆盖率百分比门禁。

- 证据见 [机器断言](../../tests/Du.Identity.Client.Tests/MachineTokenClientTests.cs)、[桌面断言](../../tests/Du.Identity.Client.Desktop.Tests/DesktopSessionCoordinatorTests.cs)、[loopback 测试](../../tests/Du.Identity.Client.Desktop.Tests/DesktopLoopbackTests.cs)、[样例夹具](../../tests/DesktopClient.Sample.Tests/Fixture.cs)、[样例验证命令](../../samples/DesktopClient/README.md#仓内样例测试)。

### SDK 交付资格

按[交付规则](../development/sdk-delivery.md#独立安装验证)验证获准获取、原件 SHA-256、nuspec、包内 README、公共样例引用、适用锁、还原图和实际加载资产。仅验最新有效源码及最新候选。订单与报表使用同一机器原包，分别核对授权、实际 Host、调用方、业务结果和清理。同版换字节、资料错版、实际加载来源不符、未授权或缺依赖时登记拒绝。该范围继续待验，原包与原回执保留。

桌面主线验证显式本地失效、持久清理、浏览器注销、错误回调和迟到结果拒绝。PocketTenant `.7` 专题的刷新令牌远端撤销及分阶段结果按该专题和实际 Host 单独验证。[主线行为](../architecture/client-lifecycle.md#7-d1注销关闭与迟到结果) · [PocketTenant 专题](../integration/pockettenant.md#专题-preview7-的增强注销)

## 5. 平台与 PortableLocal 按能力验证

声明 macOS、Windows、Linux 支持时，分别验证所声明能力的本机实际流程。M1/M2 验证机器请求、凭据来源、超时取消、缓存并发及 API 调用；D1 再验证系统浏览器、回调、刷新、退出应用、重启恢复、注销及再次启动不恢复。平台记录包含实际 Client、服务端、消费者版本和本轮后端；编译成功不等于原生流程通过。

不引入 Docker、Kubernetes 或虚拟机作为交付前提，也不要求为了相同事实重复多套截图或无关工作区全量运行。

PortableLocal 可与 M1、M2、D1 并行推进，不因机器优先而推迟设计或已有工作。按本轮实际采用的用途验证：

- 后端由宿主显式选择，失败不隐式切回 Native、明文或临时密钥。
- 机器阶段若通过 PortableLocal 提供凭据，验证该读取/生命周期合同；D1 的长期会话恢复与撤销仍需单独验证。
- 根密钥缺失时拒绝打开已有密文，不自动生成替代密钥；权限和 ACL 按平台检查。
- 根密钥与密文同目录的文件系统保护不等同硬件不可导出密钥；存储迁移仅在明确范围内执行，不在普通启动时自动发生。

身份服务端初始化、OIDC 签名/加密私钥、Data Protection 和 HTTPS 私钥不属于 Client 机器首包。完整解除产品 Keychain 强依赖需要相关服务与产品各自的实际结果。

## 6. 依赖、证据与完成判断

基础 Client 与 Desktop 已分别建立独立项目。公共库和独立消费示例不依赖 DuckLake/PocketTenant 业务模型或 SDK、Avalonia、服务端 Core、EF Core 或身份数据库。桌面依赖集中在可选的 Desktop 模块，机器客户端只负责非交互认证。公共实现、组件测试由本仓维护；产品保留装配、授权和适配。

若 SDK 通过包交付，使用同一 Client 候选构建的包验证传递依赖和隔离安装，可通过测试本地包源完成。源码工作区构建成功不能代替所声明的包消费结果，公开 NuGet 发布也不是本次验证前提。

每次验证记录足以复核的 Client、消费方及服务端提交，平台与后端，实际命令或操作，以及通过/失败/未执行范围。提交摘要不包含秘密；测试与产品旧回执只证明各自原组合。SDK 接入与 Onboarding 适配结果进入同一阶段记录，不再另建一份完成账本。

文档修改只做链接与一致性检查；实现改动按实际影响执行行为验证，出现具体风险再扩大范围。达到 M1 + M2 出口后记录机器首版采用；D1 和后续 Web 的结果分别更新[路线图](../product/roadmap.md)。不以计划、脚本存在、其他仓历史计数或本轮文档审查代替运行通过。
