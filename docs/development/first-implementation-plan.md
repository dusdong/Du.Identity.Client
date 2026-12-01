# 首版实施计划

日期：2026-12-01。状态：规划基线；本页不代表已经创建项目或执行运行验证。

## 1. 工作目标

从 PocketTenant 提取可独立消费的客户端组件，保留其实际身份行为，完成首个产品接入，并用独立身份 Host 对照验证。公共实现、测试和契约在 Client 仓；产品配置、业务准入、UI 和安装生命周期在 PocketTenant。

阶段状态统一见[路线图](../product/roadmap.md)。进入实现时按各仓当前事实建立明确变更范围，本页提供执行安排，不自动修改其他仓库的现行产品合同。

## 2. 起步前核对的输入

检查新 Client 仓、PocketTenant 当前开发分支及实际 Du.Identity gitlink，保留用户已有改动。研究时使用的 `f692de74`、`fec0cdf5` 和 `bad807fe` 分别有不同含义，见[源码索引](../references/source-review-20261201.md)。后续实现应明确选定一组输入，不根据目录中存在某份源码就推断父仓已经采用。

PocketTenant 的首轮正式现场工作、签名候选和 PortableLocal 原型保留各自证据含义。无需先完成全部历史未结验收才能开始公共设计；新产品候选按实际受影响范围取得新证据。

## 3. 建立公共项目和依赖边界

拟建 `src/Du.Identity.Client/` 和 `src/Du.Identity.Client.Desktop/`，组件测试放在本仓 `tests/`。初版目标 .NET 10。

公共 Client 项目不引用 Du.Identity.Core、EF Core、SQLite、PocketTenant SDK、业务模型或 Avalonia。Desktop 项目承担浏览器/loopback 的运行依赖，纯协议与机器客户端不因引用基础 Client 而需要桌面监听器。

首个实现变更确定公开 API、取消语义、结果类型、错误类型和配置验证。可先用很少的明确接口连接浏览器、会话存储、HTTP 和产品适配，不建设多供应商插件框架或预留无真实消费者的空项目。

## 4. 分批提取并立即回接 PocketTenant

### 批次一：协议与产品准入分开

从 `DesktopIdentityProtocol` 提取 Discovery、授权码/PKCE、回调处理、令牌结果、刷新和结束会话机制。保留现有 Duende 实现。`CheckSubjectAsync` 对 PocketTenant 业务用户的检查留在产品包装器中。

回接一条真实登录流程，确认公共结果能通过产品准入后进入可用会话；协议成功而业务拒绝时，不提交可恢复的产品会话。

### 批次二：桌面浏览器与会话机制

提取系统浏览器及 loopback 的通用部分，并保留产品对监听器、取消、退出和运行资源的装配责任。抽取现有刷新协调、持久化和代次隔离规则；尤其保留注销后旧请求迟到不能恢复身份的语义。

同时把 profile 路径、产品维护锁、固定控制面 scope 和 UI 文案移到明确产品输入中。相同实现不在原目录继续维护副本；必要的产品包装器保持职责清楚。

### 批次三：Web 可直接复用的部分

Web 初次登录继续使用适用的 ASP.NET Core OIDC 处理器。提取已有令牌请求与共同结果检查，保留 Cookie/票据装配、业务身份投影与页面导航。

不因出现相同库名就统一所有配置。Web confidential、桌面 public 和机器 confidential 的凭据与 scope 边界分别保持。

源文件地图和具体保留项见[PocketTenant 接入计划](../integration/pockettenant.md)。

## 5. 与 PortableLocal 协同

明确会话存储接口及隔离上下文，使后端由产品显式选择。提取与 PortableLocal 合同设计可以并行；验证时分别标明所用后端，不能通过静默 fallback 掩盖某个模式失败。

本包不把客户端会话工作扩展为全部服务端秘密迁移。若确需修改共享存储接口，在所属仓维护一次，并同步实际调用者；不让服务端依赖整个 Client/桌面项目。详见[存储设计](../architecture/credential-storage.md)。

## 6. 独立 Host 对照

在 Client 仓保留最小测试或样例入口，由 Identity.Workspace 提供一个明确版本的独立 Host。客户端仅取得公开协议参数和已登记身份，不引用 PocketTenant、服务端 Core 或身份数据库。

复用现有联调环境的合适能力，不为这个对照先重建一套桌面壳或全面升级 Identity.Workspace。身份材料与登记由相应服务工具准备，普通客户端登录不承担服务初始化。

详见[Identity.Workspace 联调计划](../integration/identity-workspace.md)。

## 7. 第二消费者

PocketTenant 形成完整闭环后，优先让 DuckLake SDK 或 Onboarding 的一条 Client Credentials 路径采用公共实现。共享协议请求与错误处理，保留各自凭据读取、scope 约束、认证方式及缓存行为。

这是检验跨产品复用的重要后继工作，不要求同时重写 DuckLake 的所有 Web、SDK 和业务流程。详见[DuckLake 接入计划](../integration/ducklake.md)。

## 8. 验证与交付

沿用现有有价值的行为测试，并补抽取边界和缺失场景。验证重点为协议拒绝路径、产品准入、刷新/注销并发、跨进程恢复、隔离上下文、依赖边界与原生浏览器。具体矩阵见[验收约定](../quality/acceptance.md)。

交付分为三种结果：

| 结果 | 所需事实 |
| --- | --- |
| 组件实现候选 | Client 提交、独立构建与组件行为结果、已知平台限制 |
| PocketTenant 已采用 | 父仓固定的 Client 提交、产品适配和受影响真实流程结果 |
| 跨产品已采用 | 第二消费者固定提交，并验证所声明的实际路径 |

公共源码先形成可达提交，再由消费方固定对应 gitlink。记录服务端版本与 Client 版本的实际组合，不把它们要求成同一发布节奏。

文档完成后不预先勾选运行任务；当实现和验证到位，再更新[路线图](../product/roadmap.md)。若后续通过 OpenSpec 管理具体变更，详细执行任务保留在对应 change，本页继续维护稳定工程安排并链接到它。

[文档导航](../README.md)
