# 公共 SDK 版本与交付

Client 负责 SDK API、包、测试和公共样例。Du.Identity.Workspace 统筹公共需求、兼容、推荐与受控分发。Du.Identity 负责服务协议，消费者负责业务准入和实际采用。源修订和固定组合见[路线图](../product/roadmap.md)，历史原件和交付范围见 [Workspace 治理专题发行清单](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)。协议及运行边界见 [Du.Identity 治理专题 ADR 0012](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/decisions/0012-du-identity-product-delivery-responsibilities.md)。

## 桌面合成业务候选

2026-12-31，**Du.Identity.Client.Desktop 0.1.0-preview.15** 完成 Client 维护端在本机 macOS ARM64 的私有离线验收。已核原样例安装、附加观测进程实载和原包样例测试。Workspace 独立接收与 C3、独立客体、真实系统浏览器资格、受限接线、S02 业务和清理待另验。未推荐、发布或确认消费者采用。与机器同号包分别管理。

**授权与失效。** 本次仅授权提供方本轮离线验收，验收结束或撤回时即失效。停止使用已有副本，保全原件与回执。再次取用须按包 ID、版本向 Client 维护者申请，另核接收端、用途、期限、撤回状态及独立清单摘要。未经授权不得取用、转交或运行。禁止重打、再归一化或替换。

[随包说明](../../src/Du.Identity.Client.Desktop/README.md)与[同版样例](../../samples/DesktopClient/README.md)覆盖 macOS ARM64 Development 本机与独立客体的受控合成业务联调。每个环境分别核准，只连接环境内本人批准的 localhost 实例。浏览器联调另核资格、受控启动器、专用资料、正常 TLS、本人逐实例决定与撤回，禁止系统信任写入和错误豁免。换版、材料漂移、交换未决或退出未知时停用并保全原状态，重新获准后新建实例、登记与 profile，显式重登，不迁移旧资料或重放旧凭据。

### 桌面来源与核验

提供方验收时，以下提交仅在本地专题 `codex/qualify-desktop-business-delivery` 可达，尚未推送或进入默认分支。Workspace 独立接收前须从 Client 远端 `main` 核实打包和样例提交均可达，再核对最新有效候选、同版原件和本次授权。SDK 及六个样例源文件的运行行为、依赖和公开 API 不变。

- 打包提交 `7576680b1262efe487afcaeec3f302441b9bbf50`。从该提交归档的 11 件输入以 .NET SDK 10.0.405 生成 Release、net10.0 未签名包，MIT，Microsoft.AspNetCore.App 10，直接依赖 Duende.IdentityModel.OidcClient 7.1.0 和 System.IdentityModel.Tokens.Jwt 8.22.0。
- 样例提交 `f100d9149bd4d63288d08ae6c4ee10e05b9adde6`。只用该提交的九文件归档和完整锁，禁止取打包提交中的旧样例。项目精确引用 `[0.1.0-preview.15]`，NuGet 内容 SHA-512 为 `H58YyPiP+aUh/QZ8RJRi4AjAZ2QQtZugzRpP2pkm6cFkZWtmP24H1T6FpAfuc/6JaGp5td/jCGjLaMaOsq2ipg==`。

在交接目录以外核对下表首项，再核清单的 14 件与目录全集。按 MANIFEST.md 核打包输入、包内资产、九个样例文件和十个公开依赖。只允许 feed 和 public 两个本地源。缺件、额外路径、链接、来源或摘要不符即停止。命令、拒绝路径和终态见[提供方验证](../../openspec/changes/archive/2026-12-31-qualify-desktop-business-delivery/verification.md)。

| 文件或资产 | 字节 | SHA-256 |
| --- | ---: | --- |
| original.sha256 | 1560 | `29d44e13112ca0730408b623fdc65ad67e86f9d61a85d1c49bd46e4128a13636` |
| MANIFEST.md | 7899 | `5d8668106d1ef7b83bd87ba494d2f21644b37d4980a9c68633c9bfcb8f5778a0` |
| NuGet.Config | 922 | `c5b39b23797c09b5f2df76e6de43c948240e02cf5a84a50be9c4ee7c58438089` |
| samples.tar | 92160 | `23ba20e0ab977e242f464e800993376836639b917e2a1b297f934d4bc5f5ab78` |
| feed/Du.Identity.Client.Desktop.0.1.0-preview.15.nupkg | 84774 | `391bfb07d388185cb6a2e59700c913d8e0b15b25ca3c1926b2ee59e66fdb4678` |
| lib/net10.0/Du.Identity.Client.Desktop.dll | 69632 | `1b44f7aaab18111d570e3e3d644d04cac0cadbfabe5974b3472f21c4d3825b72` |
| README.md | 10320 | `09b717a397cf5e95270f817b65c220a2a4eb7289812444e585b47ef9d3084a53` |
| LICENSE | 1092 | `74815636c5dbd45dae4e6f439b06d9837c1a39fa785511556de81e46318da0a7` |
| samples/DesktopClient/DesktopClient.csproj | 490 | `7d4b4a1087f57cca353cce17263a9f72c0cb0ec04c6643e015786b19c2a3524b` |
| samples/DesktopClient/README.md | 16403 | `8db5ff668840f5d1b11a00cd14a7d386bcb2657896753c87433f15860719e586` |
| samples/DesktopClient/packages.lock.json | 3581 | `1a970ceba26c7974fc76837eff63f0f5ec622b704747dfb56679a68f71a2b702` |

## 统一机器候选

2026-12-30，Client 已冻结 **Du.Identity.Client 0.1.0-preview.15**，完成提供方维护端在本机 macOS ARM64 的离线验收。机器版本与 Workspace 交付编号独立。本次未向外分发，未验 Workspace 独立接收、组合或消费者采用，未作推荐或发布决定。

**适用范围。** 仅限 Development 下连接 localhost 标准 Host 的合成订单与报表。Workspace 的 Sample.Orders 和报表 Sample.Worker 须使用同一原包，每次分别核准调用方、实例、期限和资源。MachineClient 只检查安装，接入方仅取本次获准所需材料。此回执不授予取件、运行或转交权限。SDK API、配置与状态不变。

### 来源与原件

打包与两套样例均取 [734c2481a1dd03e43f3efcd42143b2529496be9b](https://github.com/dusdong/Du.Identity.Client/commit/734c2481a1dd03e43f3efcd42143b2529496be9b)。核对[随包说明](https://github.com/dusdong/Du.Identity.Client/blob/734c2481a1dd03e43f3efcd42143b2529496be9b/src/Du.Identity.Client/README.md)、[MachineClient 三件](https://github.com/dusdong/Du.Identity.Client/tree/734c2481a1dd03e43f3efcd42143b2529496be9b/samples/MachineClient)和 [Sample.Worker 五件](https://github.com/dusdong/Du.Identity.Client/tree/734c2481a1dd03e43f3efcd42143b2529496be9b/samples/Sample.Worker)。核定提供方当前版本时，另行回读 Client 默认分支的最新有效提交，逐项比对打包与样例输入。只新增回执的提交不改变原包来源。禁止同版重打、重新归一化或替换。

从普通 Git 归档核对 17 个输入后，使用 .NET SDK 10.0.405、空源和空缓存执行一次 `dotnet pack`，目标 Release、net10.0。通过 `eng/PackArchive.targets`、`PathMap` 和完整提交绑定源码，再以 `eng/normalize-desktop-package.py --package-id Du.Identity.Client` 归一化一次。SDK 提示工作负载校验异常，未更新工作负载，打包与归一化均退出 0。未签名，MIT，无外部包依赖。已核 nuspec 来源、包内说明、许可和程序集。下表登记冻结原件与接收时生成的两份锁，摘要按文件原字节计算。

| 文件 | 字节 | SHA-256 |
| --- | ---: | --- |
| original.sha256（13 项） | 1231 | `c767318a40089b7a8086da1898f5eb35dfea33395c8022a97d9c2f15dfba53e5` |
| Du.Identity.Client.0.1.0-preview.15.nupkg | 36889 | `438fdc9d92d8951980b8e1e5ec9a0a124fdc30aaa2a5b75721121a3701160254` |
| lib/net10.0/Du.Identity.Client.dll | 28160 | `4bc93fb43e169943172ffccd5ab3ed723b7856e68196458d9940302d2e226c28` |
| README.md | 4406 | `cf8f804b6dda7171d62dfc7bf989a95108f09a68b6c75f76867127a35fd61467` |
| LICENSE | 1092 | `74815636c5dbd45dae4e6f439b06d9837c1a39fa785511556de81e46318da0a7` |
| NuGet.Config | 241 | `cae55f253137607ed39529d36bc9647b15b5126c383870ca3387a915cecaa9d9` |
| source.json | 2995 | `22b57eb2efb697a9fba5e322ce1c9bf06d0b29e58b386300fcf1e5f4f4085da5` |
| MachineClient 安装锁 | 345 | `b7bd961218547f096fa5e60f6c42c508d48db6e082144ed4012078e4d124e4cb` |
| Sample.Worker 安装锁 | 345 | `b7bd961218547f096fa5e60f6c42c508d48db6e082144ed4012078e4d124e4cb` |

冻结包 SHA-512 为 `4c33f56e7d223f644d0d8d28698761224e041c0571ae46890e3c1bc52c4b5b8eea720b28e321a401478fef5f6339481250753fa60b9fa8abab16a443ca5effc2`。NuGet `contentHash` 为 `TDP1bn0iP2RNDY0oaYdhIk4EHAVxrkaJDjwbxSxLW47qcgso4yGkAUeP719jOUgSUHU/pgufqKurFqRDyl7/wg==`。

### 提供方离线验收

- 核对只读目录、13 项清单和唯一包源。两份样例均精确引用 `[0.1.0-preview.15]`，原件不含锁。按本次核准配置的相对源 `feed`，每个样例分别在新副本与独立空缓存完成基础还原、生成单包锁、换空缓存锁定还原，三次均构建并核对还原图、缓存原包和输出 DLL。
- 首次样例脚本因 Bash 空数组处理在还原前停止，外层提前退出，未记录该脚本的数值退出码。仅修正仓外验证脚本后接续成功。六个独立探针进程在 .NET 10.0.16 中分别加载六份输出目录的 SDK，摘要均与表中程序集一致，信息版本均为 `0.1.0-preview.15+734c2481a1dd03e43f3efcd42143b2529496be9b`。
- MachineClient 无参退出 2。Worker `--verify-sdk` 的正确摘要、错误摘要、缺参分别退出 0、1、2。隔离副本缺失或改动 DLL 均退出 1。独立复审核对原件和结果，并确认清单、包源或内容异常会被拒绝。已清理本次临时缓存，保留原件、锁及脱敏回执。
- [源码阶段的 84 项测试和订单 39 个断言](../../openspec/changes/archive/2026-12-30-unify-machine-sdk-scenarios/verification.md)使用独立源码构建。原包阶段未请求令牌或业务资源。两项仍须分别核对真实进程实载、Basic、PostBody、拒绝、恢复和清理。缺件即停，旧版仅供追溯，不取件、复验、适配、回退或新增交付。

## 冻结候选与资料

1. 为机器、桌面分别登记包 ID 和版本、可达的源码 exact、构建命令与 .NET SDK、目标框架、依赖及锁、许可证、nupkg 字节数和 SHA-256。关联对应样例 exact、精确包引用和适用锁。随包说明应能从独立安装环境直接定位样例和受控获取入口。
2. 检查实际 nupkg 的 nuspec、README、许可证及 `lib` 资产。机器库使用独立的[打包说明](../../src/Du.Identity.Client/README.md)，桌面库使用自己的[打包说明](../../src/Du.Identity.Client.Desktop/README.md)。验证两份 README 中的包身份、版本化样例、依赖与目标框架说明和实际字节一致。样例必须精确引用本次原包。
3. 同 ID 同版本以原字节及回执为准。摘要不同或说明错版时记录实际差异，停止推进该候选。修正通过后继版本验收，保留旧原包和采用记录。DuckLake 五仓的机器 `.8` 原包 README 仍写 `.2`，该组合采用继续按原回执查询。[DuckLake 当前采用](machine-client.md#ducklake-当前采用)

2026-12-12 已核对机器与桌面两份 `.2` 及 DuckLake 机器 `.8` 冻结字节。两份 `.2` 原包未声明许可证元数据，机器 `.8` 的原包 README 和公共样例引用登记为错版。机器 `.9` 与桌面 `.5` 见[受限交接清单](sdk-candidates.md)，清单保留冻结时状态。后续[本机接收与实测](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#本机独立接收与兼容交接)已通过，仅限同用户的 Workspace 验收端。[原件与处置核对](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#历史原包回读)

## 独立安装验证

1. 从没有上级 Du.Identity.Workspace 的干净检出和空 NuGet 缓存开始。由获准接入方使用实际接收渠道取得原包及依赖，配置包源映射，记录摘要、源和本次目录。无授权、来源不可用、依赖缺失或摘要不符时停止。
2. 按最新候选随包说明及清单操作。核对精确包引用、适用的锁、`obj/project.assets.json` 的解析版本与资产路径、缓存内原包摘要及实际加载程序集。意外来源或项目引用替代包时登记拒绝。
3. 按[验收范围](../quality/acceptance.md)走真实受信 Host 和场景。分别登记最新源码联调和最新候选在拟支持 Host 上的结果。记录服务 exact 与契约摘要、包及资产身份、环境、平台、输入范围、退出码、清理终态和待验项。测试报告只记录脱敏结果。
4. 把提供方的原件身份、依赖说明和适用回执交 Du.Identity.Workspace，供独立接收、兼容核验及推荐决策。候选、可获取、已发布、推荐和各产品采用分别回读。

### 机器样例隔离还原与构建

按[独立安装](../../src/Du.Identity.Client/README.md#独立安装)在独立目录核对单包本地源、空缓存及锁定还原。安装样例无参退出 2。报表 Worker 另按同版说明以独立的程序集摘要离线自检。两者均不能替代业务实测。

## 影响、迁移与恢复

1. 公共问题登记包版本、实际消费者及可复核现象。涉及 API 或行为变化时列出受影响区间、配置、持久存储、样例和已知产品，记录迁移和同版恢复的验证范围。公共需求与建议优先级交 Du.Identity.Workspace，产品专属授权和 UI 问题由产品处理。
2. 故障后保全原件与状态。仅在最新候选未变、授权有效、来源和状态经重新核实时按同版恢复。条件不成立时停止，按新授权重新准备。旧实例仅按归属和授权停用与清理，不恢复业务或重放批准。
3. 向 Du.Identity.Workspace 提供影响范围、迁移入口、接续版本、弃用及通知输入。严重来源或安全问题由负责方核对后停止对应新推荐和分发，按受控路径通知并保留历史原件。各消费者写回各自结果，缺独立接收、平台或产品验收的范围维持原状态。

最新候选、独立授权及同版恢复要求已同步至[公共交付规范](../../openspec/specs/public-sdk-delivery/spec.md)和[报表 Worker 规范](../../openspec/specs/machine-report-worker/spec.md)。参见[统一候选提案](../../openspec/changes/archive/2026-12-30-unify-machine-sdk-scenarios/proposal.md)、[源码验证记录](../../openspec/changes/archive/2026-12-30-unify-machine-sdk-scenarios/verification.md)及[治理归档](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/proposal.md)。

---

以下为历史记录。版本、命令、授权及推荐只描述当时范围，不作为当前执行入口。

## 独立报表项目机器试用

2026-12-13，首版 Du.Identity.Client 0.1.0-preview.10 已在提供方冻结。仅限获准的 Barn macos-clean 示例项目在 macOS ARM64 Development 内部试用。原件由维护者按授权核对，禁止外发、重打替换。独立接收、Web 兼容、推荐与采用各查 Workspace 回执。

[构建与同版 Worker 提交](https://github.com/dusdong/Du.Identity.Client/tree/94c67df6e24b8e1560005d7ed2d03c1be8b9fa96/samples/Sample.Worker)为 `94c67df6e24b8e1560005d7ed2d03c1be8b9fa96`。使用 .NET SDK 10.0.405、Release、net10.0、MIT，无额外包依赖或锁文件。按[归档打包流程](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md)在独立 Git 导出目录用空源构建，指定 PackArchive.targets 和源码提交，单次归一化。原件清单 original.sha256 的 SHA-256 为 `0aa1702e3dc5e1e58b7f04e3a2c8c6b6a0f69a704f26453336694154cfed272b`，覆盖原包、仅映射该包的 NuGet.Config 与 Worker 四文件。

| 原件或资产 | 字节 | SHA-256 |
| --- | ---: | --- |
| Du.Identity.Client.0.1.0-preview.10.nupkg | 34093 | `8a9da192abd102ff190d419c0d1555f5236bfadc6ed94028496a7b2a89686526` |
| lib/net10.0/Du.Identity.Client.dll | 28160 | `68760a179779e81fb714d784cd9fbb4e0f92253948892fd38760e71438871009` |

提供方在无上级工作区的新目录按包内说明从空缓存还原 [0.1.0-preview.10] 并编译，核对 nuspec 提交、README、LICENSE、还原图、缓存和实际加载 DLL。无参数运行返回 invalid_input 和预期 DLL 摘要。该检查未访问服务。

### 后继版本和回退

2026-12-13，提供方从 [45e239ac312e739d61d4e51d3a70979152e1795b](https://github.com/dusdong/Du.Identity.Client/tree/45e239ac312e739d61d4e51d3a70979152e1795b/samples/Sample.Worker) 单独冻结 Du.Identity.Client 0.1.0-preview.11 与精确引用 [0.1.0-preview.11] 的同版 Worker。沿用首版试用范围和归档流程，.NET SDK 10.0.405、Release、net10.0、MIT，无额外依赖或锁文件。该版 original.sha256 的 SHA-256 为 `7663f3f46c179cc7911b66acd177e570fa66cd0ef7ff99d55b3ad80e40306f35`。

| 原件或资产 | 字节 | SHA-256 |
| --- | ---: | --- |
| Du.Identity.Client.0.1.0-preview.11.nupkg | 34646 | `f03861892f4da70b9abec5a920a4789c610c4eebd95d6cbd0e5c69ccdff2ac0a` |
| lib/net10.0/Du.Identity.Client.dll | 28160 | `8a00e0c19e059eb2e9815c6c6d0f6f6a99c8320a76053d024f1ef5582b85a1d5` |

后继增加 Worker 的 `--verify-sdk` 离线诊断，无 SDK API、配置或存储迁移。提供方已按首版方式从空缓存复核原包及实载资产。禁网且无凭据时，传入独立确认的本版 DLL 小写摘要应退出 0，缺件、错误摘要或混装首版 DLL 应退出 1，参数格式错误应退出 2。诊断失败先停用并复核清单及构建来源。

切换前保留首版原包、配置、构建记录与完整输出。在同一实例、登记、Web 和 API 下停止 Worker，按版切换整套输出及可信构建摘要。回退时切回首版整套输出与对应记录。每阶段复核加载摘要、兑换事件、报表和拒绝结果。独立接收、切换与回退须另查现场回执。

### 独立接收与提供方复核

2026-12-13，Client 对照 [Workspace 接收记录](https://github.com/dusdong/Du.Identity.Workspace/blob/8bbb777610a419308fd1a3a72bf66420e4869599/openspec/changes/deliver-controlled-machine-releases/verification-receive.md)和[回执索引](https://github.com/dusdong/Du.Identity.Workspace/blob/8bbb777610a419308fd1a3a72bf66420e4869599/openspec/changes/deliver-controlled-machine-releases/receipt-index.json)，逐份核对 Barn macos-clean 独立用户在 macOS ARM64 Development 接收 sample-reports 的安装原记录。各次均从空缓存和指定 feed 还原，缓存包、实载 SDK 的版本、提交和摘要均与上表对应原件一致。下表为 SHA-256 前八位，Worker 按各自安装记录核对。

| 授权 | 安装记录 | Worker | 实载 SDK | 当次范围 |
| --- | --- | --- | --- | --- |
| reports-trial-10 | 095402fd | 7ac7b0c9 | .10 / 68760a17 | 首版主试用 |
| reports-trial-11 | 09cbf363 | 0cac4481 | .11 / 8a00e0c1 | 后继主试用 |
| reports-recall-10 | 221fcc2a | 9496df51 | .10 / 68760a17 | 撤回演练，已停用 |

客体仅对首版主试用的独立副本验证六类安装拒绝。错误授权编号、入口不可达、依赖缺失分别返回 GRANT_MISMATCH、UNREACHABLE、DEPENDENCY_MISSING。同版 DLL 异字节、包内说明错版和项目引用替代分别返回 ARTIFACT_MISMATCH、README_MISMATCH、EXACT_PACKAGE_REQUIRED。均退出 1，未生成安装目录。

**AC-18 提供方判断**。Client 在内存中将 .10 包内 README 的版本文字替换为 .11，复现客体演练的说明摘要变化（409d942e → 92351820）。复查 .10 与 .11 原包，说明分别与对应源码提交逐字节一致，真实 .11 说明摘要为 a076db79。影响仅限注入副本，维持拒绝，原件无需修正或重打。若原件出现错版，Workspace 应暂停受影响交接，由 Client 交付后继修正版，再按同一场景复验。

**AC-19 授权撤回**。撤回原因是单独授权演练结束。Workspace 撤回 reports-recall-10 后，同编号再次交接返回 REVOKED。停止该授权的新交接和推荐，已有副本停用。前后历史清单一致，两项主试用未随之撤回，后续使用仍须重新核实授权。撤回当时尚未验证设备最终清理。通知送达未确认。

**早期失败记录**。首次使用 reports-trial-10 时，Web 在传递凭据前返回 WEB_PROJECT_TRUST_REQUIRED。系统添加信任未获确认，未观测到兑换。恢复后原实例清理回执（SHA-256 前八位 1c0eeb34）记录移除 9 项、原已不存在 12 项，未写入信任，无已添加信任可供移除验证。当时仅确认两版装载，未据此推荐或认定采用。

### 现场复核与限定选择

2026-12-13，Client 复核 Workspace 固定提交 [eca07d8b29a0c6c3c3f85ea2bd71ab08c4cb4567 的限定替代决定](https://github.com/dusdong/Du.Identity.Workspace/blob/eca07d8b29a0c6c3c3f85ea2bd71ab08c4cb4567/docs/operations/identity-product-release.md#限定替代决定)。上海时间 12:47 首次推荐 .10，13:01 改为 **.11 与同版 Worker**（reports-trial-11），**.10 与同版 Worker 仅作已验证回退**（reports-trial-10）。仅适用于 Barn macos-clean 隔离验收用户的 sample-reports、macOS ARM64 Development 内部试用，固定 Web 2df8af83、API 1375fed6。未扩大到其他用户、项目或生产，不表示已通知、公开发行或消费者采用。

[早期两次准备](https://github.com/dusdong/Du.Identity.Workspace/blob/eca07d8b29a0c6c3c3f85ea2bd71ab08c4cb4567/openspec/changes/enable-independent-machine-product-integration/verification-trust.md)均在用户域信任确认处停止，未观测到兑换，各自清理原实例。[后续首版验收](https://github.com/dusdong/Du.Identity.Workspace/blob/eca07d8b29a0c6c3c3f85ea2bd71ab08c4cb4567/openspec/changes/enable-independent-machine-product-integration/verification-first.md)在新实例完成真实认证、业务访问、拒绝、重启和正常清理。另一次未受信实例演练验证清理中断后可在原实例恢复。

[同实例升级与恢复](https://github.com/dusdong/Du.Identity.Workspace/blob/eca07d8b29a0c6c3c3f85ea2bd71ab08c4cb4567/openspec/changes/deliver-controlled-machine-releases/verification-transition.md)按 .10 → .11 → 原 .10 三阶段执行。Client 将各阶段原回执与接收记录、两版原件逐次比对，实载摘要依次为 68760a17、8a00e0c1、68760a17。登记、Web 和 API 保持同一组合，未重新准备或迁移。21 次调用各对应一次 Host 兑换事件。每阶段 Basic、PostBody 和普通重启后的新 Worker 均取得 200/200 并核验报表。错误凭据返回 401，未授 Scope 返回 400，均未访问资源。对照身份与业务规则拒绝均为 200/403，无令牌访问为 401 空体。六类安装拒绝仍仅在客体首版验证，错版反馈和单独撤回结论沿用上节。

恢复原版后，在进入 detach_trust 函数体前注入 SIGINT，退出 130。原实例第二次清理成功，两项凭据均不存在，用户信任已移除，实例及相关进程、套接字、监听端口已清理。未验证系统写入时断电或跨状态格式迁移。撤场回执确认本次客体私有根含三份安装已回收，macos-clean 正常停机。撤场不改变授权，演练授权仍无效。

试用结束或授权撤回即失效。再次使用前由 Workspace 维护者核实授权，重新受控取件并独立核对清单、票据、工具及安装。切换前确认旧版可用及状态可恢复。证据不符、环境变化或归属不明时停用重审，回退失败保留现场。[Client 验证归档](../../openspec/changes/archive/2026-12-13-trial-independent-machine-worker/verification.md)

## 桌面会话开发候选

2026-12-22，`Du.Identity.Client.Desktop 0.1.0-preview.13` 从 [97bf5dd](https://github.com/dusdong/Du.Identity.Client/commit/97bf5dddaf0f7b74e1d816ac42ad47b5a0cf1aa5) 的 Git 归档构建。使用 .NET SDK 10.0.405、独立缓存、已有公开依赖的本地源和 `eng/PackArchive.targets`，按原有归一化脚本冻结。包 SHA-256 为 `30b1221c208065d29e5dc8d98f78f4cb1036d0555f8bcb1b9304584195db8237`，程序集 SHA-256 为 `9356c2c43ac009c608ea8aeff45250fa6591685e4d438c3e00873dbc7d29eb60`。[配套样例](https://github.com/dusdong/Du.Identity.Client/blob/2fa4f259c3bcbbfb0cf63bcaa7e7c711d25dcca2/samples/DesktopClient/README.md) 精确锁定该包。此前 .12 只是工作树临时验证，不是交付输入。

新增公开配置 `RevocationEndpoint` 和适配器方法 `RevokeRefreshTokenAsync`。仅用于本机开发验证。原受测桌面 .5、机器 SDK 和消费者采用记录不变。未发布到公共源。

## 桌面受控交接

2026-12-30，Workspace 在本机 macOS ARM64 独立接收 **Du.Identity.Client.Desktop 0.1.0-preview.14**，完成离线锁定安装、合成回环和拒绝验证。原样例与仅附采集器的应用分别构建，只有后者核实了七个进程的实载。范围限本批内部验收。交接时该版本尚未进入 main 或 Workspace 固定组合，未推荐、发布或由消费者采用。

**获取与失效。** 仅本轮获准的同机 Workspace 接收端可按包 ID、版本向 Client 维护者取得只读交接目录。本阶段收口、用户撤回、`2026-12-31T05:51:04Z` 三者最早发生时授权即失效。每次使用前须复核。失效后停止新操作、停用已有副本并保全原件及回执。再次接收须另获授权。禁止外发、转交、重打、重新归一化或替换。机器同号包、历史桌面 .5 和 .13 均保留各自用途。

### 固定来源与原件

| 输入 | 固定提交及内容 |
| --- | --- |
| 打包 | [`fbfdba510591e7b2ba8aa2ad534985e9555270ea`](https://github.com/dusdong/Du.Identity.Client/commit/fbfdba510591e7b2ba8aa2ad534985e9555270ea) · [随包说明](https://github.com/dusdong/Du.Identity.Client/blob/fbfdba510591e7b2ba8aa2ad534985e9555270ea/src/Du.Identity.Client.Desktop/README.md) |
| 样例 | [`af6baa227aef0ff7c88b221c2a1fa746f133ad9b`](https://github.com/dusdong/Du.Identity.Client/commit/af6baa227aef0ff7c88b221c2a1fa746f133ad9b) · [原样例和安装说明](https://github.com/dusdong/Du.Identity.Client/blob/af6baa227aef0ff7c88b221c2a1fa746f133ad9b/samples/DesktopClient/README.md#在仓库外安装同版原包) |

交接时 GitHub 专题 `codex/secure-desktop-sample-transport` 回读为样例提交，其直接父提交为打包提交。默认分支 `main` 仍为 `94ca26a25ca4eac6f904bb4c83503c84dba56acc`。相对该基线，打包提交涉及 23 个文件，样例提交累计 25 个。两提交之间仅修改顶层说明、样例说明、项目和锁，六个样例 C# 文件及 SDK 输入不变。打包提交中的样例工程仍引用 .13，须使用上表样例提交。交接后的记录补充与规范归档不改变受测提交。Workspace 如登记本批输入，`deliveryRecord` 应显式设为 `development/sdk-delivery.md`。

.NET SDK 10.0.405 从打包提交的 Git 归档离线生成 Release、net10.0 未签名包并归一化各一次。核对 nuspec 的 Git 来源、提交和 MIT 许可，README 与 LICENSE 均和归档原字节一致。依赖 Microsoft.AspNetCore.App 10 共享框架、Duende.IdentityModel.OidcClient 7.1.0 和 System.IdentityModel.Tokens.Jwt 8.22.0。

| 交接文件或资产 | 字节 | SHA-256 |
| --- | ---: | --- |
| original.sha256（14 项） | 1560 | `eb30f71818ac3177d419e9e99622f0fa2b20413e733181b66a354db719df50fc` |
| MANIFEST.md | 9360 | `0c78d905082f5a76cb5349b22fbd13a35e933ed898ff76cd4b5da5aba0e0fae7` |
| NuGet.Config | 1244 | `234a9adf7ad1974ef601a6e49604d30800132a20bb0c9d290a7f8184e7c0be3d` |
| samples.tar | 81920 | `cccf5708c0e0a2f4c23847ebf1fe32cd7298e91face3bccc7c1b974ae2584a2f` |
| Du.Identity.Client.Desktop.0.1.0-preview.14.nupkg | 83476 | `9eda8cbbfde34b3f76f1acfc8fc1556e005bcc628ad881bcf6b13a2d8be223aa` |
| lib/net10.0/Du.Identity.Client.Desktop.dll | 69632 | `f70709d2c69a2690ef50bc140a3cd48807d40d6d26d59cf26a3b1b79ac160d55` |
| 包内 README.md | 9022 | `34175c26e038057de9fc8307296f68464feac2cbe97f1b4bd717f92713753c63` |
| 包内 LICENSE | 1092 | `74815636c5dbd45dae4e6f439b06d9837c1a39fa785511556de81e46318da0a7` |
| 样例 DesktopClient.csproj | 490 | `84b53bf51b8e04afdabb89d942ac46d10b65813e7c528385d112c4d2a2b68984` |
| 样例 README.md | 15358 | `1e92ee1941044e67caf3cc6cd0cd210cfdee42bfe0e21bd016b7c15edb4ffeff` |
| 样例 packages.lock.json | 3581 | `e6d2a9c0aaa1ff41d8c2d9cf117c83a64183a35e5a0fe9e2d490ead8ec4c6486` |

先从交接目录以外确认上表 `original.sha256` 摘要，再核清单、14 项文件及目录全集。按随包说明解出 `samples/DesktopClient` 的九个普通文件，逐件与 MANIFEST.md 核对。只用 `./feed` 中的本版 SDK 和 `./public` 中经过来源核对的十个公开包。项目精确引用 `[0.1.0-preview.14]`，锁内桌面包的 NuGet 内容 SHA-512 为 `Ugfnt1VFI/e6cQ0aFMee9bIsNN1Pir/L2I4eP0hEW0kZKMxjaqASczklDgw35TcgPqhN/n5dmoBinz2mRh8q7A==`。拒绝额外来源、异字节、错锁、项目替包或实载不符。

### 迁移与验证边界

相较 .13，须预先核准独立同源 HTTPS 撤销端点并与发现逐字比对。缺失或错配会阻止登录、重验、切换和刷新或恢复。两种模式均须由受控 macOS 父进程独立传入本人决定、实例、登记、截止时间和只读公开叶管道。PortableLocal 格式 2 不自动迁移。换版、材料漂移、交换未决或退出未知时停用并保全原状态，另获准后准备新实例、新配置与新 profile，显式重登。禁止以旧凭据或备份恢复已撤销登录。

[打包与独立复核记录](../../openspec/changes/archive/2026-12-30-secure-desktop-sample-transport/verification.md#桌面原包与同机独立接收)列明实际命令、应用摘要差异、七组实载、九项拒绝、取消与资源终态。未核外部接收、配置与回调观测、Workspace 受限接线、Chrome 正常 TLS、C3 完整组合或 C5 业务现场。

## 新项目机器开发版

2026-12-28，提供方冻结 `Du.Identity.Client 0.1.0-preview.13`，仅供 Barn `macos-clean` 独立验收用户在 macOS ARM64、Development localhost 试点合成订单。Workspace 须另核本批授权、期限、清单和平台资格。尚未交接、推荐或发布。

打包、[MachineClient](https://github.com/dusdong/Du.Identity.Client/tree/bd4b2c3d07235c90dcc8cbc4d4833b7cdfb12ac2/samples/MachineClient) 和 [Sample.Worker](https://github.com/dusdong/Du.Identity.Client/tree/bd4b2c3d07235c90dcc8cbc4d4833b7cdfb12ac2/samples/Sample.Worker) 均取提交 `bd4b2c3d07235c90dcc8cbc4d4833b7cdfb12ac2`。从 Git 归档按[提供方打包流程](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#内部候选提供方自检)使用 .NET SDK 10.0.405、Release、net10.0、空源与空缓存，指定 `eng/PackArchive.targets` 和完整提交，单次打包并归一化。后续仅更新文档时沿用本原件和上述提交，禁止重打同版。

| 原件或资产 | 字节 | SHA-256 |
| --- | ---: | --- |
| Du.Identity.Client.0.1.0-preview.13.nupkg | 35364 | `06d80a71a99d875e09a44a52cb5c84afab6f03991e2db085627d1543616bc053` |
| lib/net10.0/Du.Identity.Client.dll | 28160 | `c112a7411737c31d93655c455fb9fed0790b8cd74460519ce497afe45571771e` |
| README.md | 2881 | `f704b11152b6fd20e4898fe9eccf885c2a44a8a38bf95455866730a9be1db9eb` |
| LICENSE | 1092 | `74815636c5dbd45dae4e6f439b06d9837c1a39fa785511556de81e46318da0a7` |

已核 nuspec 中的仓库、提交、版本和 MIT 许可。包内 LICENSE 与[随包说明](https://github.com/dusdong/Du.Identity.Client/blob/bd4b2c3d07235c90dcc8cbc4d4833b7cdfb12ac2/src/Du.Identity.Client/README.md)均与源码一致。机器库无外部包依赖，两个样例均只引用 `[0.1.0-preview.13]`，无锁文件。提供方本机分别用本批 NuGet.Config、独立空缓存和单包源还原、构建，核对还原图、缓存原包及输出 DLL。探针在 .NET 10.0.16 中加载两份输出的 SDK，信息版本均为本版加上述完整提交，摘要一致。MachineClient 无参退出 2。报表 Worker 仅做离线自检，摘要匹配、错误摘要、缺参分别退出 0、1、2。独立接收、真实 Host、订单程序实载、业务访问和清理待 Workspace 另验。

机器 .12 工作树包缺提交，仅保留开发记录与原件，禁止补写或交接。桌面 .13 的包 ID 不同，报表 .10 和 .11 的范围不变。SDK API、配置和持久状态无迁移。首次接入未验证跨版回退。

## 报表机器开发版

2026-12-29，提供方在 `codex/enable-report-worker-leaf-trust` 冻结 `Du.Identity.Client 0.1.0-preview.14` 私有候选，限 macOS ARM64 Development 合成报表验证。未进入 main、正式获取或推荐，不用于订单。仅通过提供方离线自检。禁止重打、再次归一化、替换或外发。

机器库、[随包说明](https://github.com/dusdong/Du.Identity.Client/blob/49c112bad6d3c0da7d8376da60bf4bef2d79d422/src/Du.Identity.Client/README.md)、[MachineClient](https://github.com/dusdong/Du.Identity.Client/tree/49c112bad6d3c0da7d8376da60bf4bef2d79d422/samples/MachineClient) 和 [Sample.Worker](https://github.com/dusdong/Du.Identity.Client/tree/49c112bad6d3c0da7d8376da60bf4bef2d79d422/samples/Sample.Worker) 均取提交 `49c112bad6d3c0da7d8376da60bf4bef2d79d422`。从 Git 归档用 .NET SDK 10.0.405、Release、net10.0 和空包源打包并归一化各一次。已核 nuspec 来源、版本、MIT 许可及零包依赖，包内说明和许可与源码一致。

| 原件或资产 | 字节 | SHA-256 |
| --- | ---: | --- |
| Du.Identity.Client.0.1.0-preview.14.nupkg | 36223 | `a8f24131ae92dabd28e1560fa3b4357caf3fd390503ab2a3fb0f8c9ef4a26892` |
| lib/net10.0/Du.Identity.Client.dll | 28160 | `9fcd1eee3feab9f6eb400faa3dca219e8433380c362f050201907dbf1c6f7155` |
| README.md | 3740 | `fc5c8f6e538a780902c45c76b39a11e0fff85f97a1f01f4ee5c7958aa2ae5d44` |
| LICENSE | 1092 | `74815636c5dbd45dae4e6f439b06d9837c1a39fa785511556de81e46318da0a7` |
| original.sha256（13 项） | 1231 | `c271629abc4df6477f3919fb4bc63900ebda38d4b4733b47474a9e0b439c71c6` |

先核清单摘要和全部原件。两样例仅引用 `[0.1.0-preview.14]`，原件不含锁。首次 MachineClient 副本继承只读目录权限，无法创建 obj，还原退出 1。保留首败副本和原件，在交接根外将两样例分别复制到属主可写的新私有目录（0700）。指定交接根原 `NuGet.Config`，仅用其相对源 `./feed`，各用空缓存生成单包锁，再各换空缓存锁定还原。两份 `packages.lock.json` 的 SHA-256 均为 `a49c160074cefcc80db6191381a317a802b04932e0b5f2a8fcd7b894f83c1af4`。

复验四次还原与构建均通过，已核还原图、缓存原包及输出 DLL。四个 .NET 10.0.16 探针进程均加载上表 SDK，信息版本为本版加上述完整提交。两轮 MachineClient 无参退出 2，Worker `--verify-sdk` 摘要正确、错误、缺参分别退出 0、1、2，缺失或改动 DLL 均退出 1。

机器 SDK API 和持久状态不变。Worker 的启动方须增加公开叶管道及独立摘要，旧入口不能直接启用。缺输入时停用并重新核准实例，不自动切回默认链。另获准后按本页流程核实来源、原包摘要、同版样例及单包锁，分别核查安装和运行进程加载。再由原 Worker 逐次验证发现与兑换间换证、Basic、PostBody、拒绝、重启、报表和清理。历史试用及离线自检不能替代。
