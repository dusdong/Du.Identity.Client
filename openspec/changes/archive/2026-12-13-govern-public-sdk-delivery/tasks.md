# 实施与验收任务

2026-12-12 任务 1.1、1.2 与 3.1 的原件、兼容和演练范围见[核对记录](verification.md)。任务 2.1、2.2、3.2 见[本机验收和交接](verification.md#本机独立接收与兼容交接)，限内部受测组合。

## 1. 核对历史与准备候选

- [x] 1.1 按[路线图](../../../../docs/product/roadmap.md)回读 Du.Identity.Workspace 两份 `.2` 原包和 DuckLake `.8` 的摘要、源码、nuspec、随包说明及样例引用。保存错版、不同现有源版本及待验组合的核对结果，确认冻结原件字节保持原身份。
- [x] 1.2 为获准的机器、桌面后继候选分别固定版本、构建 exact、.NET SDK、目标框架、依赖与许可证。同步配套 README、样例精确引用和适用锁，在隔离输出目录打包。解包核对实际 nupkg 的版本、nuspec、许可证、README、资产及摘要，抽查文档入口无需上级 Du.Identity.Workspace 检出。向 Du.Identity.Workspace 交接可审查的候选清单和获取说明。

## 2. 复验独立安装与兼容

- [x] 2.1 由获准的接入方从空缓存获取候选及依赖，按随包入口还原并构建 MachineClient 和 DesktopClient。保存来源映射、项目资产、桌面锁、实际加载程序集版本及摘要、完整命令和退出结果。复核同版本不同摘要、源项目替代、说明或样例错版、未授权和缺依赖均拒绝推进。复用 [Du.Identity.Workspace 原包验证入口](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/openspec/changes/govern-identity-product-delivery/tasks.md#4-p3--发行目录兼容矩阵与文档一致性)。
- [x] 2.2 运行 `dotnet test Du.Identity.Client.slnx -c Release` 并保存两套组件结果。用对应包与真实受控 Host 验证机器 Basic、PostBody、scope、凭据与 TLS 正反场景，及桌面登录、刷新、恢复、准入拒绝、显式本地退出、持久撤销和浏览器注销。按包、Host exact、契约摘要、平台、环境及清理分别保存回执，区分旧包对新 Host、新包对拟支持 Host、历史 schema 7/8 回放与源码调试。任何缺证范围继续待验。

## 3. 回读兼容交接

- [x] 3.1 对公共错版问题和一项公开契约变更记录影响版本、产品、API、配置、持久状态、迁移、回退或备份恢复。演练可回退和无法恢复两种结果，保留关闭条件及旧原包可校验记录。
- [x] 3.2 向 Du.Identity.Workspace 交接可获取的候选、兼容范围、版本影响和通知输入。验证推荐、替代、撤回的记录能引用提供方证据，核对 DuckLake、PocketTenant 等各自回读状态。未经独立验证的产品或平台保持待验。
