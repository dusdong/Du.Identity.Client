# 凭据、会话存储与 PortableLocal 边界

**机器客户端首版已正式采用。D1 的存储接口及独立样例的 PortableLocal 已实现，正式产品采用按消费方候选取证。**

2026-12-12 复核。

## 1. 目标与现状

机器客户端首版为 M1 公共机制与 SDK 接入、M2 Onboarding 与机器客户端首版采用，重点是受控凭据读取与访问令牌缓存。长期用户会话和桌面存储属于 D1。基础 Client 不强制 Keychain，也不要求为取机器令牌建立用户登录会话。

D1 的长期会话需要显式选择存储后端。用户不应通过手工打开系统密码库取得产品登录所需凭据。关闭可选密码库集成后的产品流程仍需按完整跨平台合同实施和验收。 [机器客户端正式采用](../development/machine-client.md#m2-正式采用)

提取前固定样本中，PocketTenant 的桌面工厂在 macOS 选择 Keychain，Du.Identity 的 Development 身份工厂选择平台原生后端。实际后端按当前宿主输入与消费回执确认。[桌面工厂](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/Hosting/PocketTenant.Lifecycle/DesktopSessions/NativeDesktopSecrets.cs) · [身份工厂](https://github.com/dusdong/Du.Identity/blob/bad807fe8abd4f9cca8b6c7e69f6bacfca85956c/src/Du.Identity.Core/NativeIdentityStores.cs)

独立样例已实现 PortableLocal 存储，由启动参数显式选择。Du.Identity.Workspace 已按固定桌面原包验证三平台非生产会话。PocketTenant 候选 B 的开发接线和正式产品资格分别按产品证据解释。原型资料保留研究时点的结论。[样例与操作](../../samples/DesktopClient/README.md#显式启用-portablelocal) · [Du.Identity.Workspace 采用](../integration/identity-workspace.md) · [PocketTenant 开发候选](../integration/pockettenant.md) · [历史研究记录](../references/source-review-20261201.md)

## 2. 按材料用途划分责任

| 材料或状态 | 主要责任 | 客户端组件边界 |
| --- | --- | --- |
| 机器 Client Secret | 产品的受控配置与凭据提供方 | M1/M2 按用途读取，不由公共库隐式创建或轮换 |
| 机器访问令牌缓存 | Client Basic 机器令牌机制 | SDK 按配置和授权范围隔离，过期重新申请。Onboarding 每次重新申请 |
| 单次登录 state、nonce、PKCE verifier | 客户端协议与浏览器操作 | D1 按一次操作关联和终止，不当作长期会话 |
| 用户 Refresh Token 与恢复记录 | Client 会话机制、产品所选后端 | D1 受保护保存、隔离、更新和注销 |
| Web Client Secret | Web 产品的受控凭据提供方 | 随实际 Web 接入评估，不赋予桌面 public Client |
| 初始管理员密码的一次性交付 | 身份初始化与产品 UI | 不并入 Token 存储，不代替账号恢复功能 |
| 服务端签名与加密私钥 | Du.Identity 与身份宿主 | 不属于桌面 SDK 的签发职责 |
| Identity / Web 的 Data Protection 密钥环 | 对应服务端或 Web 宿主 | 与客户端长期会话材料分别管理 |
| HTTPS 私钥及浏览器证书信任 | 服务宿主与平台信任管理 | 客户端保留正常 HTTPS 校验 |

因此，机器客户端首版不承担长期会话存储改造；D1 也不能独自宣告身份初始化、服务端私钥或 HTTPS 材料已经摆脱系统密码库依赖。协议库的客户端状态防重放存储不能代替产品的长期会话协议。

## 3. M1/M2：凭据提供与机器令牌缓存

产品提供合法的凭据来源和用途，基础 Client 负责按配置使用。公共化需要保留 SDK 与 Onboarding 现有凭据读取、scope 和客户端认证方式的差异，不能把它们改成隐式全局秘密或共享缓存。

机器访问令牌的缓存与用户登录恢复分别处理。首版不要求长期机器令牌落盘，也不引入 Native/PortableLocal 后端作为机器请求的前提。配置、凭据或授权范围改变时，缓存及在途结果按对应上下文失效；缺失凭据或读取失败给出明确结果，不临时生成新秘密。

后续确有机器凭据存储共性时，再按用途扩展轻量能力。已有产品可以继续使用自己的受控读取实现，基础 Client 不接管服务端 Secret、账户或安装状态。

## 4. D1：长期会话后端由产品显式选择

Desktop SDK 通过 `IDesktopSessionStorage` 接入宿主选择的存储。Native 和 PortableLocal 描述保护模式，具体装配由产品或样例提供。机器阶段保持各自的凭据读取机制。[Desktop 存储接口](../../src/Du.Identity.Client.Desktop/DesktopSessionContracts.cs) · [PortableLocal 样例实现](../../samples/DesktopClient/PortableSessionStorage.cs)

| 模式 | 保护边界 | 产品装配要求 |
| --- | --- | --- |
| Native | 依赖对应平台提供的受保护存储及权限机制 | 明确支持的平台、用途、创建/读取/删除行为和失败结果 |
| PortableLocal | 依赖应用管理的本地密文、根密钥与文件系统访问控制 | 明确私有目录、根密钥生命周期、权限检查和损坏处理 |

公共组件不得因检测到 macOS 就隐式强制 Native，也不得在 Native 失败后静默切换文件、明文或临时密钥。产品在创建或打开 profile 时确定模式；正常重启按既定模式读取。

客户端和服务端若需要共享同一底层文件加密能力，应把它放在双方可依赖的轻量层。服务端不应为了使用该后端而引用整个桌面 SDK，客户端也不应为复用存储类型而引入服务端 Core、EF Core 或 SQLite。

## 5. PortableLocal 的保护承诺

PortableLocal 样例使用本地根密钥和 AES-GCM 认证加密。**根密钥与密文位于同一受保护目录时，能读取整个目录的主体也能解密。** 文件加密不提供超出该访问控制边界的保障，不能把它描述成与平台密码库或不可导出私钥相同的保护。

实现至少需要明确：

- 仅当前用户访问的目录与文件权限；Unix 权限和 Windows ACL 分别检查。
- 根密钥只在显式初始化时创建；打开已有状态时缺失密钥则失败，不自动重建。
- 密文认证失败、记录截断、错误上下文或权限不安全时拒绝恢复。
- 写入、替换和删除的提交顺序，以及中断后如何识别最后可接受状态。
- 备份范围是否包含根密钥，恢复是否需要同一隔离上下文，复制到其他环境是否被允许。

第一步优先使用全新 profile 验证模式，不承诺自动迁移已有 Native 状态。若后续支持迁移，应单独定义确认、回滚和旧材料清理。目录损坏或密码遗失也不能通过重建根密钥、代次 reset 或重新生成初始化材料，冒充原账号密码恢复。

## 6. D1：会话隔离与持久化语义

持久化会话应绑定产品/安装隔离标识、profile、规范 Issuer、ClientId、Subject 和必要期限。样例将绑定检查放在存储实现中，产品传入自己的上下文。公共 SDK 的存储接口交接 Subject、刷新凭据和绝对期限。[SDK 存储类型](../../src/Du.Identity.Client.Desktop/DesktopSessionContracts.cs) · [样例存储](../../samples/DesktopClient/PortableSessionStorage.cs)

存储提供读写能力，会话机制负责提交规则，两者需要配合：

1. 登录或刷新成功后，仅保存仍属于当前操作代次的会话。
2. 更新中断时，能够区分已提交、待处理与过期记录，不能随意选择最新文件。
3. 注销先阻止内存会话继续使用，再持久化可验证的失效状态并清理材料。
4. 删除失败或结果未知时，保留可诊断状态；不能把未知结果报告为完整注销。
5. 只能清理当前上下文拥有的记录，不能按模糊前缀删除其他 profile 或应用的材料。

PocketTenant 提取前的 pending/current/obsolete 和撤销标记机制用于核对接入后的保存与清理行为。[现有会话持久化](https://github.com/dusdong/PocketTenant/blob/f692de74f42c2bebbafb5561464c34200e9b399c/app/Hosting/PocketTenant.Lifecycle/DesktopSessions/NativeDesktopSessionStore.cs)

## 7. 与产品初始化及 HTTPS 的衔接

用户取得管理员或业务测试账号的流程由产品直接说明用途和交付时机。可选“保存管理员密码”只控制用户可用副本，不能作为后台全部材料已经采用所选模式的证明。

PortableLocal 产品采用还需要服务端分别处理初始化秘密、OIDC 签名/加密材料、Data Protection 和 HTTPS 私钥。现行规范中的平台后端与私钥保护承诺，应在对应产品变更中按模式修订；本页不自动改写这些合同。

正常操作系统密码学实现、HTTPS 主机名及证书链校验继续使用。临时证书信任的建立和撤回属于宿主的明确操作，不能混入客户端登录或用关闭校验代替。允许的存储模式与浏览器信任结果应分别记录。

## 8. 阶段安排与证据

M1/M2 先完成机器凭据接入、令牌请求和缓存，首版出口不要求桌面长期会话或 PortableLocal 完成。D1 的公共层已交付存储接口和会话协调。长期会话后端由样例或产品显式装配，PocketTenant 正式现场按其产品候选验证。

**PortableLocal 的服务端设计与 PocketTenant 产品采用可以独立并行，不等待机器、Web、桌面能力全部完成。** 本包不接管服务端秘密、签名/加密私钥、Data Protection 或 TLS 材料。

机器首版验证实际凭据读取与缓存边界。D1 及 PortableLocal 对应采用再验证三平台原生权限、跨进程恢复、上下文隔离、缺失密钥、损坏与写入中断、注销后不恢复，以及后端故障不触发隐式降级。范围见[验收标准](../quality/acceptance.md)、[路线图](../product/roadmap.md)和[ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md)。已有原型记录只支持原受测环境和输入，不替新组件或实际安装包增加通过项。
