# 桌面后继验证

## 首轮源码验证

范围为 Client `94ca26a` 上的本变更，macOS ARM64、.NET SDK 10.0.405、运行时 10.0.16。本节及以下 D1、D2 记录来自当时的本机隔离源码测试和独立复核，未使用桌面私包。两份样例还原图中的桌面 SDK 均为本仓项目引用。[源码复验方法](../../../../samples/DesktopClient/README.md#直接复验本仓源码)

### 调用方复核

静态对照 Workspace `30cf6db`，服务配置使用 `connect/revocation`。下表未实测跨仓运行。

| 调用方 | 当前输入与后续动作 |
| --- | --- |
| Sample.EmbeddedDesktop.Sessions | SessionChecks.cs 已按 Issuer 配置撤销地址。登录、重验、切换和恢复刷新都经过 SDK。需复核当次发现和退出分项 |
| Sample.Administration | Desktop.cs 和 RoleDesktop.cs 已按 Issuer 配置撤销地址。登录、刷新和重开受影响。与 Sessions 一样默认引用源码，`UseDesktopPackage=true` 时项目和 packages.desktop.lock.json 均固定桌面 .13，尚未采用后继 |
| Sample.DualProducts | Clients.cs 已配置撤销地址。登录及刷新直接引用 SDK 工程，未发现可切换的桌面包引用 |
| S02 内嵌宿主 | tools/EmbeddedDesktop/Prepare.cs 生成的配置缺 RevocationEndpoint。tools/embedded_desktop.py 的 registration-client、endpoint-discovery 仍按旧字段检查，原启动命令缺实例、决定和叶管道。须同步登记、发现与受控启动 |
| S02 驱动与观测 | tools/embedded_desktop_faults.py 按旧文件集构建，未复制声明 DesktopBinding 的 DesktopTls.cs，并校验夹具与 HEAD 相同。tools/EmbeddedDesktop/Faults.cs 仍调用旧存储构造。tools/s02_desktop_probe.py 固定 56a9ce4 的旧构造点。须按新输入适配，分开验证原项目、配置与回调观测、受限接线。组合目标和 embedded_desktop_verify.py 的历史 .5 判据不变 |

[历史桌面 .13 登记](../../../../docs/development/sdk-delivery.md#桌面会话开发候选)对应打包提交 `97bf5dd`、样例及锁 `2fa4f25`。首轮源码验证时样例工程和锁与该样例提交相同，旧 SDK 源码没有本次发现修复。未重新获取或核验历史原包。当时后继尚无版本、冻结原件、同版精确引用和完整锁。不得据现有项目版本认定已交付。

### 复现与复验

- **D1 发现。** 修复前，撤销地址缺字段、带查询串、同源错路径三种输入分别导致登录和刷新拒绝断言失败。三者均成功登录，各打开一次模拟浏览器并提交一次授权码。先正常登录再切换发现，各新增一次刷新提交。两种 POST 都发往固定令牌端点，未观察到向错误撤销地址提交。显式 null 原已拒绝。修复后，三种输入及 null、异源、HTTP、错误 Issuer 在登录和刷新均拒绝，无浏览器或凭据提交。单独撤销错配时不提交，合法目标重定向和响应丢失均只提交一次且结果未确认。SDK 测试 Debug 与独立 Release 配置各 80/80。
- **D2 原样例。** 原刷新夹具遗漏撤销字段，首次 30/38，补登记后 38/38。增加传输和持久化回归后 45/45。两种模式由受控父进程驱动，使用合成服务和启动器。内存登录、刷新、撤销共 9 次连接。11 组错端含发现后同钥异叶，错误对端均收到零 HTTP 字节。PortableLocal 重开后实测恢复和临期刷新，退出后读空。换绑定拒绝，交换未决禁止恢复。核对取消、重复与迟到回调、无目标和退出各分项。默认无回调等待 120.27 秒，退出 4。上述轮次核对动态监听重绑与子进程退出。
- **D2 截止时间。** 在 America/Los_Angeles，去掉已过期时刻的偏移后曾进入 ready。新增回归首次 52/55，三时区 42 项中误放行 9 项。改为要求完整日期、时间和显式偏移后 55/55。America/Los_Angeles、UTC、Asia/Shanghai 各 14 项，合计 33 项拒绝、9 项接受，均零连接。另验进入 ready 后过期，登录前拒绝且零连接。独立复核再次通过 55 项、三时区边界及选定合成流程。默认超时和完整换证矩阵沿用返修前原轮结果。

### 首轮迁移与未验项

按[桌面 SDK 说明](../../../../src/Du.Identity.Client.Desktop/README.md)核对发现与受控启动。PortableLocal 从原格式 1 改为绑定批准输入的格式 2，不自动迁移。换版或材料漂移保全原状态，另获准准备新实例和配置，显式重登。已整理通知内容，未向接入方发送通知，未取得消费回读。

首轮源码验证未核后继原包安装或进程实载、真实浏览器资格、Workspace 业务现场、其他平台、推荐、发行或消费者采用。

## 桌面原包与同机独立接收

2026-12-30，任务 3.1 和 3.2 按本机 macOS ARM64 离线范围验证。包、DLL、清单、九文件样例及锁的身份与授权期限见[桌面受控交接](../../../../docs/development/sdk-delivery.md#桌面受控交接)。以下一律使用合成身份、动态回环和模拟启动器，未触及真实账户、系统信任或钥匙串。

### 提供方构建与锁定

GitHub 同名专题在两项输入推送后回读为 `af6baa227aef0ff7c88b221c2a1fa746f133ad9b`，其父提交 `fbfdba510591e7b2ba8aa2ad534985e9555270ea` 为打包输入。打包提交相对当时 main 涉及顶层 README、7 个变更文件、5 个样例文件、3 个 SDK 文件和 7 个测试文件。样例提交更新顶层与样例说明、工程和锁。Git 差异与交接核验均确认 11 项打包输入未被样例提交改变。报表机器 .14 的 17 项来源摘要仍相同，未扩大其用途。

以下为当次冻结命令记录，**不得对已冻结版本重跑**。BUILD 是打包提交，ROOT 是其仓外 Git 归档根，OUT 是独立输出根，CONFIG 仅映射已核公开依赖，FEED 为当时空的交接源。各阶段隔离 HOME、CLI 和 NuGet 缓存，禁用开发证书生成与共享构建服务。使用 .NET SDK 10.0.405，Release 源码测试 80/80。

```sh
ID=Du.Identity.Client.Desktop
FILE=Du.Identity.Client.Desktop.0.1.0-preview.14.nupkg
dotnet pack "$ROOT/src/$ID/$ID.csproj" -c Release --disable-build-servers -m:1 \
  -p:RestoreConfigFile="$CONFIG" -p:NuGetAudit=false -p:UseSharedCompilation=false \
  -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -p:ImportDirectoryPackagesProps=false \
  -p:UseArtifactsOutput=true -p:ArtifactsPath="$OUT/build" -p:ContinuousIntegrationBuild=true \
  -p:CustomBeforeMicrosoftCommonTargets="$ROOT/eng/PackArchive.targets" \
  -p:ArchiveRoot="$ROOT" -p:SourceRevisionId="$BUILD" -p:RepositoryCommit="$BUILD" \
  "-p:PathMap=$ROOT=/_/source%2C$OUT/build=/_/build" -o "$OUT/raw"
python3 -IB "$ROOT/eng/normalize-desktop-package.py" --package-id "$ID" "$OUT/raw/$FILE" "$FEED/$FILE"
```

- 初查将已签名公开包的整包 SHA-512 与 NuGet 内容摘要直接比对，十项均不同。改用 Workspace 检查器的 `matches_content` 核对签名前内容、锁和 NuGet.org 缓存元数据，再逐件核整包 SHA-256，10/10 一致。首次打包预检读取记录末尾空行退出 1，修正后复核同一归档及输入，再进行唯一一次打包与归一化，均退出 0。
- 未归一化包 38252 字节，SHA-256 为 `0bb7b00235c6256fe9eb73fe1ac2c0937f3dd9e2837240c87d71da7d34f11180`，仅作留证。首次独立审计把启动标记目录当文件读取，退出 1。按目录复核通过。两包各七项，除 ZIP 布局、时间及 `_rels/.rels` 关系编号外内容一致。
- 样例工程对本批双源执行 `dotnet restore --force-evaluate --use-lock-file` 生成锁，仅桌面包的 requested、resolved、contentHash 变化。换空缓存锁定构建并运行 `--help`。再以独立测试配置补 12 个公开测试依赖，Release 样例测试 55/55。三个样例图均为 11 包、零项目引用，未引入源码替换。样例提交后逐件核对归档、交接清单和原件。

### 接收与原样例

Workspace `30cf6db0ae8705a60739208b0f0d9c57baa98bab` 提供接收检查器和采集器，Client gitlink 仍为 `94ca26a25ca4eac6f904bb4c83503c84dba56acc`。接收端只从本批只读交接根取件。在没有相关检出或上级构建配置的目录中分别安装九文件原样例和仅追加 `tools/SampleRuntimeReceipt.cs` 的版本。两者各用独立空缓存、HOME、CLI、临时与输出目录。未改 Program.cs，未导入 VerifySource.targets。

从交接根以独立核准的预期摘要核对清单，再执行 `shasum -a 256 -c original.sha256` 和 `tar -tvf samples.tar`。14 项文件通过，目录全集含清单共 15 项。分别在新目录解出九个普通文件并核对字节。以下命令从解出的样例目录执行，CONFIG 指向本批交接根的 NuGet.Config。

```sh
dotnet restore DesktopClient.csproj --configfile "$CONFIG" --locked-mode --no-http-cache --disable-build-servers -p:NuGetAudit=false
dotnet build DesktopClient.csproj -c Release --no-restore --disable-build-servers
```

两次还原和构建均退出 0。保留 SDK 工作负载验证提示，未更新工作负载。两份还原图均为 11 包、零项目引用。源映射、锁、缓存原包、编译与运行资产、输出 SDK DLL 与交接原件一致。

| DesktopClient.dll 输入 | SHA-256 | 证据 |
| --- | --- | --- |
| 原样例首次安装 | `6659ee62057ce98510a6992daadec25b4f65cfe403109ba87a394576ac4f9876` | `--help` 退出 0，仅核用法 |
| 原样例独立复验 | `7a05dbc6f78764020206b1d38ed489469f3592c0acd350e050110e8fc479d60c` | 合成换叶、注销取消与重开 |
| 仅附采集器 | `754b5938c297c6938f9c09239c21230ea608c2580960c4c9d1859f40fec56542` | 七个进程实载见下表 |

两份原应用摘要不同。在第三个新目录以同一九文件和锁构建，再用 `dotnet build DesktopClient.csproj -c Release --no-restore --disable-build-servers -t:Rebuild` 分别将 PathMap 从当前根映射到上述两个原应用根，均逐字节复现对应应用。SDK 始终与包内字节一致。

未附采集器的原样例独立复验中，发现后同钥异叶退出 4，错误对端零 HTTP 字节，无浏览器或兑换。PortableLocal 登录后在浏览器注销期间取消，退出 130。已确认内存清空、持久撤销、材料清理和刷新撤销受理，浏览器结果仍为取消。原资料重开显示 `restore=no-session`，退出 3，无新增请求。此组只核行为及输出文件。

### 仅附采集器的七个进程

逐个比对 ready 阶段的 PID 与应用目录 DLL 映射、退出回执及运行前后全套快照。实载 SDK 的摘要与冻结包一致，以同摘要 DLL 的元数据核实信息版本 `0.1.0-preview.14+fbfdba510591e7b2ba8aa2ad534985e9555270ea`。

| 独立进程 | 退出码 | 应用目录实载数 | 观察 |
| --- | ---: | ---: | --- |
| 空会话 | 0 | 2 | status、exit，零连接 |
| 内存模式 | 0 | 9 | 登录、刷新 POST、撤销最新刷新材料和模拟浏览器退出，九次后台连接 |
| PortableLocal 登录 | 0 | 9 | 登录并访问，保留提交后退出进程 |
| 同资料重开 | 0 | 9 | 恢复与刷新各一次 POST，注销五项均确认 |
| 注销后重开 | 3 | 2 | 无会话，无新增请求 |
| 发现后同钥异叶 | 4 | 5 | 错误对端零 HTTP 字节，无浏览器与兑换 |
| 登录取消 | 130 | 6 | 无兑换或成功回调，迟到连接被拒 |

最多九项包括应用、SDK 与七个传递 DLL。Microsoft.Bcl.Cryptography 位于输出目录，未观察到加载。两项 Microsoft.Extensions 不在应用目录，不能从共享框架映射推断由原包加载。

### 拒绝、资源与结论

独立副本先核正确输入，再分别注入错误。九项均由接收检查器拒绝。错锁、额外来源、项目替代、只改锁字节分别返回 LOCK_MISMATCH、RESTORE_SOURCE、EXACT_PACKAGE_REQUIRED、INSTALL_LOCK。同版包异字节返回 PACKAGE_CHANGED，错误 PID 返回 RECEIPT_PID，错报应用、SDK 或传递 DLL 分别返回 LOADED_MISMATCH。未据此推断 NuGet 本身会拒绝所有注入。

独立复核 83 份接收证据、两套安装、七组实载、九项拒绝及清理记录。五组合成环境逐组核三个动态监听重绑、模拟启动器与子进程退出、管道关闭、临时资料消失。接收安装和另两轮独立复验的临时目录均已回收。提供方合成中断测试曾留下六项无打开句柄的 CLR 调试管道。首次清理预检受继承 Git 配置影响退出 1，未删除。隔离配置、核对 76 项缓存包均另有原件后，回收临时缓存、管道及解出副本。保留只读交接原件、未归一化包及验证回执。

**结论仅限本机接收。** 原样例验证与七组实载分别成立。构造后配置观测、原启动器回调观测和 Workspace 受限接线均待验。未验证完整 C3、Chrome 正常 TLS 资格、C5 业务现场、其他平台或外部接收。Workspace 未采用该专题，未改变历史验收、推荐、正式发行或消费者采用状态。
