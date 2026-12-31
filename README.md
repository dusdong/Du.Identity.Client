# Du.Identity.Client

用于 .NET 10 应用连接受信的 OAuth 2.0 / OpenID Connect 服务。先按运行场景选择 SDK，再按实际宿主和原包回执确定版本。

| 你要做什么 | 选择与首次接入 |
| --- | --- |
| 后台进程用机器凭据取令牌 | 用 `Du.Identity.Client`。准备已登记的 ClientId、允许的 scope、明确的 HTTPS 令牌端点及受控秘密。固定身份重复取用可选择 Basic 及按 scope 缓存，逐次读取凭据可选择 PostBody。[随包说明](src/Du.Identity.Client/README.md) · [安装样例](samples/MachineClient/README.md) · [报表样例](samples/Sample.Worker/README.md) |
| 桌面应用用系统浏览器交互登录 | 用 `Du.Identity.Client.Desktop`。准备 DesktopPublic 登记、PKCE、HTTPS 端点和固定 IPv4 loopback 回调。应用负责业务准入、UI 与会话存储。[随包说明](src/Du.Identity.Client.Desktop/README.md) · [同版 DesktopClient 和 PortableLocal](samples/DesktopClient/README.md) |
| 在 ASP.NET Core 中提供身份端点，或运行独立身份服务 | 按服务仓说明选择内嵌模块或标准 Host。Du.Identity.Workspace 提供独立 Web 成品的获取和适用范围。[Du.Identity 治理专题](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/README.md#选择接入方式) · [Workspace 治理专题接入指南](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/architecture/identity-product-integration.md) |

## 确定要安装的版本

机器 SDK [0.1.0-preview.15](docs/development/sdk-delivery.md#统一机器候选) 已在提供方冻结并通过本机离线验收。独立接收、组合验证和采用各查对应回执。订单由 Workspace 的 Sample.Orders 调用，报表由 Sample.Worker 调用。两项使用同一原包，各自授权、安装、核对实载和业务结果。MachineClient 只作安装检查。

桌面 SDK [0.1.0-preview.15](docs/development/sdk-delivery.md#桌面合成业务候选) 已完成提供方本机离线验收。验收时打包和样例提交仅在本地专题可达。Workspace 接收前须核实两项提交均已纳入 Client 远端 `main` 的提交历史。随包说明覆盖 macOS ARM64 Development 本机与独立客体的受控合成业务联调。本轮授权随验收结束失效，未经另行授权不得取用或转交。独立接收、真实系统浏览器资格、业务验证与采用另核。

新开发、验证、示范和交付只用提供方最新有效源码与最新候选。缺件即停。旧版仅保留原件、摘要和记录，不取件、重验、适配、回退或新增交付。

## 历史记录

- **桌面早期样例。** 历史样例固定 `[0.1.0-preview.2]`，提供浏览器流程和显式启用的 PortableLocal。[桌面样例与安装说明](https://github.com/dusdong/Du.Identity.Client/blob/d676639395f1fb4c7333a9b1b2c94a44f2b592e9/samples/DesktopClient/README.md)

- **机器原件。** [订单开发版](docs/development/sdk-delivery.md#新项目机器开发版)、[报表开发版](docs/development/sdk-delivery.md#报表机器开发版)、[报表两版试用](docs/development/sdk-delivery.md#独立报表项目机器试用)各自保留当时范围和回执。

- **桌面内部候选。** [Du.Identity.Client.Desktop 0.1.0-preview.14](docs/development/sdk-delivery.md#桌面受控交接) 与[同版 DesktopClient](https://github.com/dusdong/Du.Identity.Client/blob/af6baa227aef0ff7c88b221c2a1fa746f133ad9b/samples/DesktopClient/README.md) 已由 Workspace 在本机 macOS ARM64 独立安装并完成合成验证。仅附采集器版核实了七个进程的加载结果。本批授权限时。交接时该版本尚未进入 main，未获推荐或由消费者采用。[历史桌面 .13](docs/development/sdk-delivery.md#桌面会话开发候选) 与原 .5 的适用范围不变。
- **内部候选。** 机器 `.9` 和桌面 `.5` 已由同机 Workspace 独立安装并在 macOS ARM64 的 Development Host 验证。仅限内部，未推荐或新增采用。[冻结清单](docs/development/sdk-candidates.md) · [验收记录](openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#本机独立接收与兼容交接)
- **历史源码与样例。** 历史 Workspace 开发组合固定的 Client `c1ff441` 快照声明机器 `0.1.0-preview.8`、桌面 `0.1.0-preview.4`。该快照的样例项目仍精确引用各自的 `[0.1.0-preview.2]`。源版本、包 ID 和实际所用字节分别确认。[固定源码及样例](https://github.com/dusdong/Du.Identity.Client/tree/c1ff4418ca9a43b5aea77b70fc0e6d0a33d70e2d)
- **历史原包。** Du.Identity.Workspace 采用两份 `0.1.0-preview.2` 原件，分别对应机器 schema 7 和桌面 schema 8。[原包采用与复验](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/adoption/README.md)
- **复核产品组合。** DuckLake 五仓组合采用机器 `0.1.0-preview.8` 原包，源提交 `5f939381`，包内 README 仍描述 M2 首版 `.2`。其 Windows 独立机器 `.8` 待验。同 ID 同版本的历史原件保留，资料修正随经验证的后继版本交付。[五仓采用回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md) · [Workspace 治理专题发行记录](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)

Client 唯一维护公共 SDK API、包、测试与样例。Du.Identity 维护服务协议及实现。Du.Identity.Workspace 统筹公共路线、需求、版本推荐、兼容验证及受控分发。业务准入、资源 API 验证和实际采用由各消费方负责。

## 文档入口

- **从仓库检出阅读。** [文档导航](docs/README.md)、[路线图](docs/product/roadmap.md)及[公共 SDK 版本与交付规则](docs/development/sdk-delivery.md)跟随当前检出。[稳定规范](openspec/specs/public-sdk-delivery/spec.md)记录公共 SDK 的交付要求。
- **从 NuGet 包阅读。** 最新候选从随包说明与清单开始。向 Client 维护者取得获准的原件和依赖，按发行记录核对摘要、README 对应版本与实际还原资产。已采用组合、适用平台和当前获取范围见 [Du.Identity.Workspace 治理专题发行清单](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)。
