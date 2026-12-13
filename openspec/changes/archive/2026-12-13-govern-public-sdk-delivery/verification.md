# 原包回读与变更演练

2026-12-12，基于 Client 治理专题 `38530a028160f5824c3d0aafdd48f5db3a88fbb3` 完成任务 1.1 与 3.1。回读仅使用现有原件、源对象与已经验收的安装证据。

## 历史原包回读

| 原包 | 字节与 SHA-256 | 源码、说明与许可证 |
| --- | --- | --- |
| `Du.Identity.Client 0.1.0-preview.2` | 15,689 字节，`4586f1bff675599fd8d23f99689d5e0e406655a25423c22dbe4c26478177c74b` | 打包、nuspec 与样例均绑定 `d5abbc769c8f74a3308d4e7c0c00138f623c70c5`。README 与打包源一致，原包无许可证字段及 LICENSE 文件。[原包安装回执](https://github.com/dusdong/Du.Identity.Workspace/blob/42cec54a660276b1afc122fe9ce4deaad4201f27/docs/acceptance/independent-machine-client-20261203/formal-adoption/package-install.json) |
| `Du.Identity.Client.Desktop 0.1.0-preview.2` | 61,792 字节，`d3980150cf2218fa36e6a52fef7bdd7a8a2dfe3cc11906ba3df986e5e7b27bf8` | 打包源为 `ae711fc306701c45eb15d5807bf6836526b0f9ab`，nuspec 的原嵌入提交为 `6f66088797ae2a06335424b8bcb178a10a849c50`，样例与锁固定 `d676639395f1fb4c7333a9b1b2c94a44f2b592e9`。README 与打包源一致，原包无许可证字段及 LICENSE 文件。[桌面冻结输入](https://github.com/dusdong/Du.Identity.Workspace/blob/42cec54a660276b1afc122fe9ce4deaad4201f27/adoption/README.md#从干净检出复核) |
| `Du.Identity.Client 0.1.0-preview.8` | 36,345 字节，`095318bd14f11ea62d86b2fdaff6ccc34b005fa7c9a958b7417a9f7f57677920` | 打包及 nuspec 绑定 `5f939381f6933f720b64d9aa537bae471fe34079`。README 与打包源一致，正文仍描述首版 `.2`。nuspec 声明 MIT，包内 LICENSE 与打包源一致。[DuckLake 固定输入](https://github.com/dusdong/Du.DuckLake.Client/blob/dce8be4c3fd806ebf2d4c5f4c73c17cf00914972/eng/identity-client-input.json) |

- **机器 `.2`**。无额外 NuGet 依赖，样例精确引用 `[0.1.0-preview.2]`，无样例锁文件。回读原安装记录，源包、隔离源和缓存原件 SHA-256 一致，`net10.0` 还原图仅此原包且无项目引用。包中 DLL 的 SHA-256 为 `08bc6166fcf83fddb22b4a222cd9c570a3fe8d80325e56d8b12ef7b8f2bd4cfc`，与原安装及 P1 实载回执一致。
- **桌面 `.2`**。原件、原重建、样例隔离源与缓存内包字节一致。包依赖 Duende.IdentityModel.OidcClient 7.1.0、System.IdentityModel.Tokens.Jwt 8.22.0 和 ASP.NET Core 共享框架。样例精确引用 `[0.1.0-preview.2]`，冻结的锁与实际 `project.assets.json` 的 11 个包版本和内容摘要均吻合。编译与运行均指向包的 `lib/net10.0/Du.Identity.Client.Desktop.dll`。样例输出 DLL 与包内及 P1 实载的 SHA-256 `1d111fa7249f065ffa81380e39086c2042f0facc337870f7ba3d1630fb364ed7` 相同。
- **机器 `.8`**。无额外 NuGet 依赖，包中 `lib/net10.0/Du.Identity.Client.dll` 的 SHA-256 为 `fdbe6a71a17ff4c36b600c5ad0a0a72f0033105f691b02aafa62d5d21ec7ad3a`。包源及当前主线的公共机器样例仍使用 `[0.1.0-preview.2]`。Du.DuckLake.Client `dce8be4` 的默认包模式解析到精确 `[0.1.0-preview.8]`，其历史原件及装配回执归 DuckLake。本次核对原件资产和接入约束，P1 的机器 `.8` 源码仍按源码路径解释，Windows 独立机器 `.8` 待验。[五仓历史采用](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md)

## 影响与处置演练

| 输入 | 判定与后续 |
| --- | --- |
| 真实机器 `.8` 原包写有 `.2`，同源公共样例也固定 `.2` | 确认公共接入问题。独立使用者按旧说明会装入另一版本，导致来源核对和兼容判断失真。Client 负责后继包的说明、配套样例及锁，交 Du.Identity.Workspace 将其纳入公共交付问题。保留 DuckLake 的范围、原件和回执，新的跨产品推荐等待后继版本实装及独立获取。已知消费者通知与回读留作后续实际工作。 |
| 同 ID 同版本传入不同字节，或用项目引用冒充原包 | 在内存中将真实机器 `.2` 追加一字节，并另给固定验证器提供一个合成项目引用图。实际分别得到 `PACKAGE_SHA256_MISMATCH` 和 `SOURCE_REFERENCE_IN_RESTORE`。停止推进可获取和推荐，保留原件、差异、来源与负责人。原版本仅按原授权与 SHA-256 复验。 |
| 业务准入或页面提示属于单个产品 | 归该产品独立处理。复用需求须有公共接口或多消费者证据后再交 Du.Identity.Workspace 排序。PocketTenant 的正式产品验收与暂停项继续由产品账本追踪。 |

### 公开 API 情景

用 PocketTenant 隔离专题 `1b534c1f6ced7b72cc0749efbd8134d20e6412b8` 的桌面 `.7` 演练。从现有 `.2` 原包及 `.4` 主线源码看，`InvalidateAsync` 清除本地状态，`SignOutAsync` 返回 `Task` 并在本地处理后发起浏览器退出。专题把返回值改为 `Task<DesktopSignOutResult>`，增加 `DesktopOidcOptions.RevocationEndpoint` 必填配置及 `IDesktopSessionProtocol.RevokeRefreshTokenAsync`，并将显式注销的凭据读取扩展到 `ReadForSignOutAsync`。专题仍独立于主线。[专题变更](https://github.com/dusdong/Du.Identity.Client/commit/1b534c1f6ced7b72cc0749efbd8134d20e6412b8) · [现有生命周期](../../../../docs/architecture/client-lifecycle.md#7-d1注销关闭与迟到结果)

受影响对象为构造桌面配置、实现协议或存储适配器、消费返回结果、依赖登录后可恢复会话的应用与样例。PocketTenant 开发适配具体版本及其他桌面消费者的覆盖须分别核实。迁移演练从旧包、旧锁、旧配置和同一绑定的会话状态记录开始。后继适配核对发现文档中的同源撤销端点，重新编译调用方，按结果区分本地删除、令牌撤销与浏览器确认，验证冷启动、无法确认目标、并发刷新与远端拒绝。先交 Client 维护公开 API 和样例，服务协议差异交 Du.Identity，产品准入和持久后端由消费方负责。Du.Identity.Workspace 接收影响范围、兼容和通知输入。

- **可回退情景**。演练输入为旧原包与锁可核验、旧构建可恢复、候选尚未更改或撤销该安装绑定的会话，且目标组合通过旧宿主和状态回读。路径为恢复旧包、配置和允许恢复的状态，按旧组合复验登录、恢复和注销。本轮已核对旧原件，演练结果表示具备回退路径，实际产品回退仍需该产品回执。
- **阻断情景**。候选已撤销原刷新令牌，或已写入旧版无法识别的会话状态且无已验证备份。保持升级及推荐待验。保留受控证据，按产品规则重新登录，或先验备份与服务状态再恢复。已撤销令牌不从本地备份恢复，远端接受请求也须经实际状态检验。后继包只有在迁移、可回退或可恢复路径、通知及对应消费方回读有证据时才推进。
- 本轮为案头决策与失败输入演练。专题代码、实际会话状态和 PocketTenant 均未变更。两份旧原包的核验不授予后继包、跨平台或分发资格。

## 开发组合回读与组件验证

2026-12-12 P1 的 Workspace 受测源为 `38a123f74885b0243a98463b3e365a9ba832df3b`，回执为 `42cec54a660276b1afc122fe9ce4deaad4201f27`，服务文档交接为 `45bb656859c019985c8e0f4d6ca2bd712b1d8715`。macOS ARM64 的 Development、Integration 及同一 Development Host 四路结果按[联验与历史采用](../../../../docs/integration/identity-workspace.md)回读。本轮 Client 组件验证在 .NET SDK 10.0.405 下，机器 61 项、桌面 44 项通过。直接 `dotnet test` 遇到上级 `global.json` 的测试运行器选择冲突，采用 MSBuild VSTest 目标及桌面程序集入口分别复核。测试覆盖源码组件，后继原包与真实 Host 组合继续待验。

## 内部候选提供方自检

2026-12-12，任务 1.2。构建、样例、包字节与 SHA-256 见[交接清单](../../../../docs/development/sdk-candidates.md)。从干净的构建提交导出普通 Git 归档，在仓外使用 .NET SDK 10.0.405。两包分别以项目名为 ID，使用空缓存与仅含 NuGet.org 的配置。下列命令中的 ROOT 是导出根，OUT 是新建的私有输出根，BUILD 是清单构建提交，CONFIG 是构建源配置，ID 是项目名。归一化仅在冻结前执行一次。

```sh
dotnet pack "$ROOT/src/$ID/$ID.csproj" -c Release -p:RestoreConfigFile="$CONFIG" \
  -p:UseArtifactsOutput=true -p:ArtifactsPath="$OUT/$ID" -p:ContinuousIntegrationBuild=true \
  -p:CustomBeforeMicrosoftCommonTargets="$ROOT/eng/PackArchive.targets" \
  -p:ArchiveRoot="$ROOT" -p:SourceRevisionId="$BUILD" -p:RepositoryCommit="$BUILD" \
  "-p:PathMap=$ROOT=/_/source%2C$OUT/$ID=/_/build" -o "$OUT/raw"
python3 -B "$ROOT/eng/normalize-desktop-package.py" --package-id "$ID" "$OUT/raw/$FILE" "$FEED/$FILE"
```

FILE 是清单对应文件名，FEED 是空交接源目录。解包核实 nuspec 的源、版本、依赖及许可，README 与 LICENSE 均和构建提交逐字节相同。桌面锁使用冻结包的 SHA-512，只更新桌面 SDK 项。在无上级 Workspace 的独立目录导出样例，使用清单映射和新空缓存按包内 README 还原与构建，桌面启用 locked mode。机器仅解析自身，桌面解析 11 包，逐项核对来源、版本及锁内容摘要。两个还原图均无项目引用。编译与运行资产均位于 lib/net10.0，缓存原包和输出 DLL 与交接输入分别一致。

| 输出程序集 | SHA-256 |
| --- | --- |
| Du.Identity.Client.dll | `1778fa9a1aa8a32a1083de1256bc6e59e0884862ad33ffc592591f67c58be42a` |
| Du.Identity.Client.Desktop.dll | `1b474acf22369b97c65d5cf0b622056a5ced162400b05c3dca67ba32271cb8bb` |

macOS ARM64 反射加载两个样例输出中的 SDK，程序集版本均为 0.1.0.0，信息版本分别为清单中的精确包版本加构建提交。另从构建提交独立导出运行 `dotnet test Du.Identity.Client.slnx -c Release`，机器 61/61、桌面 44/44 通过。打包、安装、构建、加载与测试均退出 0。无 API、业务行为或第三方依赖升级。提供方自检仅覆盖本机。以下另记 Workspace 后续验收。

## 本机独立接收与兼容交接

2026-12-12 回读 [Workspace 发行矩阵](https://github.com/dusdong/Du.Identity.Workspace/blob/065cc865f239003ab247965f4e43fd3f2fba5a19/docs/operations/identity-product-release.md#可查验的交付与兼容范围)。Client `39e818926841cb651caa31220f88b612e3e73334` 的[冻结清单](../../../../docs/development/sdk-candidates.md)保留交接时状态。两包构建于 `563e9c41d25878720e2c0994e17c23e1cd365800`，样例与锁为 `b157d0dbf9ff82373cb0ffd3ab8edb0daefa327f`。以下结论限同机、同一 OS 用户的获准 Workspace 验收端。无公共获取、外发、推荐或新采用。

### 2.1 受限接收

Workspace 以 `42cec54a660276b1afc122fe9ce4deaad4201f27` 加当次接收脚本执行，见[接收回执](https://github.com/dusdong/Du.Identity.Workspace/blob/66f39c5e3b44cb7a50fa63c5b3485259ce65aee0/openspec/changes/govern-identity-product-delivery/verification-sdk-receive.md)。在无上级 Workspace 的私有目录隔离 HOME 和空缓存。首次 SDK 11.0.100 在安装前被拒，固定 10.0.405 后两套样例按随包步骤还原、Release 构建和探针加载均退出 0。机器仅解析 `.9`，桌面按原锁解析含 `.5` 的 11 包。两个 SDK 均来自受限源，公开依赖来自 NuGet.org。接收与现场还原图各自的包版本和内容摘要一致，无项目引用。实载版本后缀为构建提交，DLL 与上表一致。

临时副本或内存中拒绝未确认授权、路径失效、同版本换字节、两包说明错版、项目替代。DuckLake 机器 `.8` 的说明及样例实际指向 `.2`，拒作新入口。桌面公开依赖源置空时锁定还原以 NU1101 退出 1。原件保留，未实际撤回。命令、退出码、源和图见 Workspace 本机 governance-20261212 下 P34 的 handoff.md、install3.log、negative2.log 和 graphs3。

### 2.2 兼容与清理

复用上节同输入组件测试 61/61、44/44。服务 `2ac16333a9eb3fbd6a4f335ff9efc0decfd3c41b`，稳定契约 SHA-256 `7a6db0ff6d5495b793f24840f8ce9524fab95322fb57179fafd0a21e0c816965`。新包受测 Workspace `eae4324ecf600f0bef89f99d922a6f88a125c0f4`，[实测与恢复回执](https://github.com/dusdong/Du.Identity.Workspace/blob/065cc865f239003ab247965f4e43fd3f2fba5a19/openspec/changes/govern-identity-product-delivery/verification-sdk-host.md)对应 macOS 27.2.1 ARM64、.NET 10.0.16、同一 Development Host。

- 机器 `.9` 的 Basic、PostBody 各五进程。初次与恢复受信端后均返回 200，错误凭据为 401，未授权 scope 为 400，不受信 TLS 被拒且上游零连接。两组退出码均依次为 0、−6、−6、−6、0，负例判定结合协议与连接观测。
- 桌面 `.5` 的 PortableLocal 六进程依次为准入拒绝、重开为空、登录、在线恢复、再次恢复并注销、重开为空，退出码 4、3、0、0、0、3。两次恢复均观察到刷新兑换获接受并提交状态。显式 logout 确认内存清空、持久撤销、材料清除和浏览器注销。普通退出保留可恢复状态。未验证服务端令牌撤销、独立资源 API 或生产存储。
- 临时信任移除超时，控制器和首次恢复均退出 1，开发重置延后。操作者在场后针对同一运行再次恢复退出 0，重置 Completed。复核信任、证书、凭据、监听、进程及临时目录清理完成。未重跑联调。以 P6sdk/evidence 下 machine.json、desktop.json 的 processes 及 host.json、recovery.json、recovery2.json 和后续独立清理检查为准，桌面顶层 commands 为旧模板。
- [旧包与源码](https://github.com/dusdong/Du.Identity.Workspace/blob/42cec54a660276b1afc122fe9ce4deaad4201f27/openspec/changes/govern-identity-product-delivery/verification-clients.md)使用 Workspace `38a123f74885b0243a98463b3e365a9ba832df3b`，两份 `.2` 原包对新 Host 与机器 `.8`、桌面 `.4` 源码分别通过。[历史回放](https://github.com/dusdong/Du.Identity.Workspace/blob/eae4324ecf600f0bef89f99d922a6f88a125c0f4/openspec/changes/govern-identity-product-delivery/verification-sdk-history.md)以 `cff540dbbfddd7de31cf6a9f2447f57b936f0677` 核对 schema 7 和 8 原交付，恢复 34 和 1,097 份附件，原校验器均退出 0，临时副本已清。历史三平台材料仅支撑原采用。

### 3.2 版本影响与通知输入

[Workspace 生命周期演练](https://github.com/dusdong/Du.Identity.Workspace/blob/7bdae7d185c77cfa748b97920b7f0047f8d85ffd/openspec/changes/govern-identity-product-delivery/verification-lifecycle.md)已引用提供方清单与处置证据。后续本机实测补齐受测 Host 范围。推荐、替代、弃用和撤回仍为决策演练，未批准支持期或弃用窗口。

- DuckLake 保留机器 `.8` 原件及历史采用。`.9` 修正独立安装入口。若获准迁移，按新摘要、同版样例和独立源安装，在产品目标 Host 复验凭据、scope、TLS 和资源 API。旧配置及状态相容且旧包可核时回退原部署，否则暂停。产品获取授权、升级实测与采用回读仍缺。
- 桌面 `.5` 沿用当前基线契约。升级前核对绑定、存储兼容和可恢复备份，按产品复验准入、恢复和注销。不可恢复时暂停或重新登录。桌面 `.7` 仍属[公开 API 情景](#公开-api-情景)，未并入。PocketTenant 的 D 保持暂停，现场迁移与采用未确认。
- Workspace 拟经获准渠道向 DuckLake、PocketTenant 及已核实的相关维护者分范围说明受影响版本、原件摘要、迁移、回退或重新登录条件，要求回报实际版本、平台、Host、结果或阻断。若来源失效或摘要异常，停止交接和推荐，按清单收回权限，要求获准接收者回报停用与清理。未发送外部通知，未取得送达或产品确认。其他平台和消费者各自待验。
