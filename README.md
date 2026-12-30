# Du.Identity.Client

用于 .NET 10 应用连接受信的 OAuth 2.0 / OpenID Connect 服务。先按运行场景选择 SDK，再按实际宿主和原包回执确定版本。

| 你要做什么 | 选择与首次接入 |
| --- | --- |
| 后台进程用机器凭据取令牌 | 用 `Du.Identity.Client`。准备已登记的 ClientId、允许的 scope、明确的 HTTPS 令牌端点及受控秘密。固定身份重复取用可选择 Basic 及按 scope 缓存，逐次读取凭据可选择 PostBody。历史样例固定 `[0.1.0-preview.2]`，按原包摘要、配置和隔离安装说明复验。[机器样例](https://github.com/dusdong/Du.Identity.Client/tree/d5abbc769c8f74a3308d4e7c0c00138f623c70c5/samples/MachineClient) · [原包验证说明](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/architecture/independent-machine-client-package.md#复现) |
| 桌面应用用系统浏览器交互登录 | 用 `Du.Identity.Client.Desktop`。准备 DesktopPublic 登记、PKCE、HTTPS 端点和固定 IPv4 loopback 回调。应用负责业务准入、UI 与会话存储。历史样例固定 `[0.1.0-preview.2]`，提供浏览器流程和显式启用的 PortableLocal。[桌面样例与安装说明](https://github.com/dusdong/Du.Identity.Client/blob/d676639395f1fb4c7333a9b1b2c94a44f2b592e9/samples/DesktopClient/README.md) |
| 在 ASP.NET Core 中提供身份端点，或运行独立身份服务 | 按服务仓说明选择内嵌模块或标准 Host。Du.Identity.Workspace 提供独立 Web 成品的获取和适用范围。[Du.Identity 治理专题](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/README.md#选择接入方式) · [Workspace 治理专题接入指南](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/architecture/identity-product-integration.md) |

## 确定要安装的版本

新项目的机器 SDK [Du.Identity.Client 0.1.0-preview.13](docs/development/sdk-delivery.md#新项目机器开发版) 已在提供方冻结，配套 [MachineClient](https://github.com/dusdong/Du.Identity.Client/blob/bd4b2c3d07235c90dcc8cbc4d4833b7cdfb12ac2/samples/MachineClient/README.md) 安装样例。仅限获准的合成订单试点，独立接收和业务验证待完成。机器 .12 仅供本地开发验证，禁止交接。

仅在 Barn `macos-clean` 隔离验收用户的 `sample-reports`、macOS ARM64 Development 内部试用范围，Workspace 推荐机器 `0.1.0-preview.11` 与[同版 Worker](https://github.com/dusdong/Du.Identity.Client/tree/45e239ac312e739d61d4e51d3a70979152e1795b/samples/Sample.Worker)，首版 `.10` 仅作回退。现场已撤场，重新取件前须复核授权。[两版原件与验收](docs/development/sdk-delivery.md#独立报表项目机器试用) · [适用范围和恢复条件](docs/development/sdk-delivery.md#现场复核与限定选择) · [Worker 规范](openspec/specs/machine-report-worker/spec.md)

- **桌面内部候选。** [Du.Identity.Client.Desktop 0.1.0-preview.14](docs/development/sdk-delivery.md#桌面受控交接) 与[同版 DesktopClient](samples/DesktopClient/README.md) 已由 Workspace 在本机 macOS ARM64 独立安装并完成合成验证。仅附采集器版核实了七个进程的加载结果。本批授权限时。交接时该版本尚未进入 main，未获推荐或由消费者采用。[历史桌面 .13](docs/development/sdk-delivery.md#桌面会话开发候选) 与原 .5 的适用范围不变。
- **内部候选。** 机器 `.9` 和桌面 `.5` 已由同机 Workspace 独立安装并在 macOS ARM64 的 Development Host 验证。仅限内部，未推荐或新增采用。[冻结清单](docs/development/sdk-candidates.md) · [验收记录](openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#本机独立接收与兼容交接)
- **报表机器候选。** [Du.Identity.Client 0.1.0-preview.14 与同版样例](docs/development/sdk-delivery.md#报表机器开发版) 已在专题分支冻结，仅通过提供方私有离线自检。未进入 main、正式获取或推荐，不用于订单，尚未验证报表业务。禁止重打、替换或外发。
- **历史源码与样例。** 历史 Workspace 开发组合固定的 Client `c1ff441` 快照声明机器 `0.1.0-preview.8`、桌面 `0.1.0-preview.4`。该快照的样例项目仍精确引用各自的 `[0.1.0-preview.2]`。源版本、包 ID 和实际所用字节分别确认。[固定源码及样例](https://github.com/dusdong/Du.Identity.Client/tree/c1ff4418ca9a43b5aea77b70fc0e6d0a33d70e2d)
- **复验历史原包。** Du.Identity.Workspace 采用两份 `0.1.0-preview.2` 原件，分别对应机器 schema 7 和桌面 schema 8。按记录索取获准的原件、校验 SHA-256，用独立源和空缓存核对还原与实际加载。[原包采用与复验](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/adoption/README.md)
- **复核产品组合。** DuckLake 五仓组合采用机器 `0.1.0-preview.8` 原包，源提交 `5f939381`，包内 README 仍描述 M2 首版 `.2`。其 Windows 独立机器 `.8` 待验。同 ID 同版本的历史原件保留，资料修正随经验证的后继版本交付。[五仓采用回执](https://github.com/dusdong/Du.DuckLake.Workspace/blob/9662472db2caacea83e224a8408b49036ccc8e44/docs/acceptance/five-repo-adoption-20261205/README.md) · [Workspace 治理专题发行记录](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)

Client 唯一维护公共 SDK API、包、测试与样例。Du.Identity 维护服务协议及实现。Du.Identity.Workspace 统筹公共路线、需求、版本推荐、兼容验证及受控分发。业务准入、资源 API 验证和实际采用由各消费方负责。

## 文档入口

- **从仓库检出阅读。** [文档导航](docs/README.md)、[路线图](docs/product/roadmap.md)及[公共 SDK 版本与交付规则](docs/development/sdk-delivery.md)跟随当前检出。[稳定规范](openspec/specs/public-sdk-delivery/spec.md)记录公共 SDK 的交付要求。
- **从 NuGet 包阅读。** 内部候选从随包说明与清单开始，历史回放从上表的固定机器或桌面样例开始。向 Client 维护者取得获准的原件和依赖，按发行记录核对摘要、README 对应版本与实际还原资产。已采用组合、适用平台和当前获取范围见 [Du.Identity.Workspace 治理专题发行清单](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)。
