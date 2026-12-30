# 桌面后继源码验证

范围为 Client `94ca26a` 上的本变更，macOS ARM64、.NET SDK 10.0.405、运行时 10.0.16。以下记录来自本机隔离源码测试和独立复核，未使用桌面私包。两份样例还原图中的桌面 SDK 均为本仓项目引用。[源码复验方法](../../../samples/DesktopClient/README.md#直接复验本仓源码)

## 调用方复核

静态对照 Workspace `30cf6db`，服务配置使用 `connect/revocation`。下表未实测跨仓运行。

| 调用方 | 当前输入与后续动作 |
| --- | --- |
| Sample.EmbeddedDesktop.Sessions | SessionChecks.cs 已按 Issuer 配置撤销地址。登录、重验、切换和恢复刷新都经过 SDK。需复核当次发现和退出分项 |
| Sample.Administration | Desktop.cs 和 RoleDesktop.cs 已按 Issuer 配置撤销地址。登录、刷新和重开受影响。与 Sessions 一样默认引用源码，`UseDesktopPackage=true` 时项目和 packages.desktop.lock.json 均固定桌面 .13，尚未采用后继 |
| Sample.DualProducts | Clients.cs 已配置撤销地址。登录及刷新直接引用 SDK 工程，未发现可切换的桌面包引用 |
| S02 内嵌宿主 | tools/EmbeddedDesktop/Prepare.cs 生成的配置缺 RevocationEndpoint。tools/embedded_desktop.py 的 registration-client、endpoint-discovery 仍按旧字段检查，原启动命令缺实例、决定和叶管道。须同步登记、发现与受控启动 |
| S02 驱动与观测 | tools/embedded_desktop_faults.py 按旧文件集构建，未复制声明 DesktopBinding 的 DesktopTls.cs，并校验夹具与 HEAD 相同。tools/EmbeddedDesktop/Faults.cs 仍调用旧存储构造。tools/s02_desktop_probe.py 固定 56a9ce4 的旧构造点。须按新输入适配，分开验证原项目、配置与回调观测、受限接线。组合目标和 embedded_desktop_verify.py 的历史 .5 判据不变 |

[历史桌面 .13 登记](../../../docs/development/sdk-delivery.md#桌面会话开发候选)对应打包提交 `97bf5dd`、样例及锁 `2fa4f25`。当前样例工程和锁与该样例提交相同，旧 SDK 源码没有本次发现修复。未重新获取或核验历史原包。后继尚无版本、冻结原件、同版精确引用和完整锁。不得据现有项目版本认定已交付。

## 复现与复验

- **D1 发现。** 修复前，撤销地址缺字段、带查询串、同源错路径三种输入分别导致登录和刷新拒绝断言失败。三者均成功登录，各打开一次模拟浏览器并提交一次授权码。先正常登录再切换发现，各新增一次刷新提交。两种 POST 都发往固定令牌端点，未观察到向错误撤销地址提交。显式 null 原已拒绝。修复后，三种输入及 null、异源、HTTP、错误 Issuer 在登录和刷新均拒绝，无浏览器或凭据提交。单独撤销错配时不提交，合法目标重定向和响应丢失均只提交一次且结果未确认。SDK 测试 Debug 与独立 Release 配置各 80/80。
- **D2 原样例。** 原刷新夹具遗漏撤销字段，首次 30/38，补登记后 38/38。增加传输和持久化回归后 45/45。两种模式由受控父进程驱动，使用合成服务和启动器。内存登录、刷新、撤销共 9 次连接。11 组错端含发现后同钥异叶，错误对端均收到零 HTTP 字节。PortableLocal 重开后实测恢复和临期刷新，退出后读空。换绑定拒绝，交换未决禁止恢复。核对取消、重复与迟到回调、无目标和退出各分项。默认无回调等待 120.27 秒，退出 4。上述轮次核对动态监听重绑与子进程退出。
- **D2 截止时间。** 在 America/Los_Angeles，去掉已过期时刻的偏移后曾进入 ready。新增回归首次 52/55，三时区 42 项中误放行 9 项。改为要求完整日期、时间和显式偏移后 55/55。America/Los_Angeles、UTC、Asia/Shanghai 各 14 项，合计 33 项拒绝、9 项接受，均零连接。另验进入 ready 后过期，登录前拒绝且零连接。独立复核再次通过 55 项、三时区边界及选定合成流程。默认超时和完整换证矩阵沿用返修前原轮结果。

## 迁移与未验项

按[桌面 SDK 说明](../../../src/Du.Identity.Client.Desktop/README.md)核对发现与受控启动。PortableLocal 从原格式 1 改为绑定批准输入的格式 2，不自动迁移。换版或材料漂移保全原状态，另获准准备新实例和配置，显式重登。已整理通知内容，未向接入方发送通知，未取得消费回读。

本次未核后继原包安装或进程实载、真实浏览器资格、Workspace 业务现场、其他平台、推荐、发行或消费者采用。
