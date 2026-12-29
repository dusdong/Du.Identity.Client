# 公共 SDK 版本与交付

Client 负责 SDK API、包、测试和公共样例。Du.Identity.Workspace 统筹公共需求、兼容、推荐与受控分发。Du.Identity 负责服务协议，消费者负责业务准入和实际采用。源修订和固定组合见[路线图](../product/roadmap.md)，历史原件和交付范围见 [Workspace 治理专题发行清单](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)。协议及运行边界见 [Du.Identity 治理专题 ADR 0012](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/decisions/0012-du-identity-product-delivery-responsibilities.md)。

## 冻结候选与资料

1. 为机器、桌面分别登记包 ID 和版本、可达的源码 exact、构建命令与 .NET SDK、目标框架、依赖及锁、许可证、nupkg 字节数和 SHA-256。关联对应样例 exact、精确包引用和适用锁。随包说明应能从独立安装环境直接定位样例和受控获取入口。
2. 检查实际 nupkg 的 nuspec、README、许可证及 `lib` 资产。机器库使用独立的[打包说明](../../src/Du.Identity.Client/README.md)，桌面库使用自己的[打包说明](../../src/Du.Identity.Client.Desktop/README.md)。验证两份 README 中的包身份、版本化样例、依赖与目标框架说明和实际字节一致。样例保留历史回放用的引用时，为后继版本提供确实能还原到其原包的配套样例。
3. 同 ID 同版本以原字节及回执为准。摘要不同或说明错版时记录实际差异，停止推进该候选。修正通过后继版本验收，保留旧原包和采用记录。DuckLake 五仓的机器 `.8` 原包 README 仍写 `.2`，该组合采用继续按原回执查询。[DuckLake 当前采用](machine-client.md#ducklake-当前采用)

2026-12-12 已核对机器与桌面两份 `.2` 及 DuckLake 机器 `.8` 冻结字节。两份 `.2` 原包未声明许可证元数据，机器 `.8` 的原包 README 和公共样例引用登记为错版。机器 `.9` 与桌面 `.5` 见[受限交接清单](sdk-candidates.md)，清单保留冻结时状态。后续[本机接收与实测](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#本机独立接收与兼容交接)已通过，仅限同用户的 Workspace 验收端。[原件与处置核对](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#历史原包回读)

## 独立安装验证

1. 从没有上级 Du.Identity.Workspace 的干净检出和空 NuGet 缓存开始。由获准接入方使用实际接收渠道取得原包及依赖，配置包源映射，记录摘要、源和本次目录。无授权、来源不可用、依赖缺失或摘要不符时停止。
2. 内部候选按各自随包说明及清单操作。历史回放按[机器样例隔离还原与构建](#机器样例隔离还原与构建)或[桌面样例准备步骤](https://github.com/dusdong/Du.Identity.Client/blob/d676639395f1fb4c7333a9b1b2c94a44f2b592e9/samples/DesktopClient/README.md#准备包源)操作。核对精确包引用、适用的锁、`obj/project.assets.json` 的解析版本与资产路径、缓存内原包摘要及实际加载程序集。意外来源或项目引用替代包时登记拒绝。
3. 按[验收范围](../quality/acceptance.md)走真实受信 Host 和场景。分别登记源码联调、旧包连接新 Host、新包连接拟支持 Host、历史 schema 7/8 原包回放。记录服务 exact 与契约摘要、包及资产身份、环境、平台、输入范围、退出码、清理终态和待验项。测试报告只记录脱敏结果。
4. 把提供方的原件身份、依赖说明和适用回执交 Du.Identity.Workspace，供独立接收、兼容核验及推荐决策。候选、可获取、已发布、推荐和各产品采用分别回读。受控历史附件按原授权和范围回放。

### 机器样例隔离还原与构建

此路径复验 Du.Identity.Workspace schema 7 的原包 `Du.Identity.Client 0.1.0-preview.2`。先取得 Client 源码及 Du.Identity.Workspace 固定检出的读取权限，并由维护者通过获准渠道交接 `Du.Identity.Client.0.1.0-preview.2.nupkg`。预期 SHA-256 为 `4586f1bff675599fd8d23f99689d5e0e406655a25423c22dbe4c26478177c74b`。DuckLake 的冻结夹具仅用于对应历史证据回放，接入包由维护者按受控路径交接。[机器原包采用回执](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/acceptance/independent-machine-client-20261203/formal-adoption/README.md#在干净检出复核)

准备 Git、Python 3 和符合 Du.Identity.Workspace `global.json` 的 .NET 10 SDK（`10.0.401` 或同特性带的后续补丁）。以下命令从 Du.Identity.Workspace `ccc9409ad5adf875b3b5ea0b0e2d9990732b0971` 检出根执行。将 `ORIGINAL_PACKAGE` 和 `CLIENT_SOURCE` 分别设置为授权原包的绝对路径和独立 Client Git 检出根的绝对路径。验证器从 Client 对象 `d5abbc769c8f74a3308d4e7c0c00138f623c70c5` 读取样例根 `samples/MachineClient` 中的项目与程序。[固定验证器](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/scripts/verify-independent-client-package.py) · [固定样例根](https://github.com/dusdong/Du.Identity.Client/tree/d5abbc769c8f74a3308d4e7c0c00138f623c70c5/samples/MachineClient)

```sh
python3 -B scripts/verify-independent-client-package.py \
  --package "$ORIGINAL_PACKAGE" \
  --client-source "$CLIENT_SOURCE"
```

验证器用临时独立目录和单包本地源执行 `dotnet restore`，指定 `NuGet.Config` 和空缓存并停用 HTTP 缓存。还原图必须为 `net10.0` 下的精确 `[0.1.0-preview.2]` 包引用，项目引用为零，编译和运行均指向 `lib/net10.0/Du.Identity.Client.dll`。验证器核对原包、隔离源和缓存内包的 SHA-256、还原图的内容 SHA-512，并以 `dotnet build --configuration Release --no-restore` 构建，再比较输出中的 SDK DLL 与原包内 DLL。成功返回 `IndependentMachinePackageVerified` 和实际资产，输入或产物校验失败返回 `IndependentMachinePackageRejected` 和非零退出码。该入口覆盖隔离还原与构建，真实 Host 行为按对应验收回执核对。桌面沿用[独立样例准备、锁定还原及构建](https://github.com/dusdong/Du.Identity.Client/blob/d676639395f1fb4c7333a9b1b2c94a44f2b592e9/samples/DesktopClient/README.md#准备包源)。

## 影响、迁移与回退

1. 公共问题登记包版本、实际消费者及可复核现象。涉及 API 或行为变化时列出受影响区间、配置、持久存储、样例和已知产品，记录分步迁移、并行兼容或后继版本的验证范围。公共需求与建议优先级交 Du.Identity.Workspace，产品专属授权和 UI 问题由产品处理。
2. 从产品现用包和 Host 出发演练迁移，核查旧包和配置的可获取性。涉及状态变更时验证旧版本能否读取，或从适用备份恢复后再回退。无法验证恢复则暂停升级并保留原组合。
3. 向 Du.Identity.Workspace 提供影响范围、迁移入口、接续版本、弃用及通知输入。严重来源或安全问题由负责方核对后停止对应新推荐和分发，按受控路径通知并保留历史原件。各消费者写回各自结果，缺独立接收、平台或产品验收的范围维持原状态。

交付要求见[稳定规范](../../openspec/specs/public-sdk-delivery/spec.md)，变更背景见[治理归档](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/proposal.md)。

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

2026-12-22，`Du.Identity.Client.Desktop 0.1.0-preview.13` 从 [97bf5dd](https://github.com/dusdong/Du.Identity.Client/commit/97bf5dddaf0f7b74e1d816ac42ad47b5a0cf1aa5) 的 Git 归档构建。使用 .NET SDK 10.0.405、独立缓存、已有公开依赖的本地源和 `eng/PackArchive.targets`，按原有归一化脚本冻结。包 SHA-256 为 `30b1221c208065d29e5dc8d98f78f4cb1036d0555f8bcb1b9304584195db8237`，程序集 SHA-256 为 `9356c2c43ac009c608ea8aeff45250fa6591685e4d438c3e00873dbc7d29eb60`。[配套样例](../../samples/DesktopClient/README.md) 精确锁定该包。此前 .12 只是工作树临时验证，不是交付输入。

新增公开配置 `RevocationEndpoint` 和适配器方法 `RevokeRefreshTokenAsync`。仅用于本机开发验证。原受测桌面 .5、机器 SDK 和消费者采用记录不变。未发布到公共源。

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
