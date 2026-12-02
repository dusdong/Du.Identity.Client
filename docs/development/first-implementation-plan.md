# 首版实施计划

维护日期：2026-12-02。状态：已采纳的工程安排，M1 实现见[机器客户端开发与消费](machine-client.md)。

## 1. 首版目标与归属

由 Du.DuckLake.Workspace 作为主实施工作区，先从 DuckLake SDK 提取机器客户端公共机制并立即回接，再让 Onboarding 采用。公共源码、API、测试和隔离消费入口归独立 Du.Identity.Client 仓；SDK 接口、产品配置、凭据读取、业务授权和接入流程留在消费者。

机器客户端首版出口为 **M1 公共机制与 SDK 接入 + M2 Onboarding 与机器客户端首版采用**。后续 D1 负责桌面能力与 PocketTenant 跨产品采用。阶段状态只维护在[路线图](../product/roadmap.md)，改序依据为 [ADR 0002](../decisions/0002-ducklake-first-and-phased-client-scope.md)。

## 2. 起步时核对输入

核对 Client、DuckLake Workspace、SDK 与 Du.Identity 的实际远端、gitlink 和本地改动，选定一组明确输入。已研究的 Workspace `b4262e74` 与 SDK `5050e857` 是源码依据，不代表进入实施时必须永久使用旧版本。[来源与采用边界](../integration/ducklake.md)

从有明确证据的组合开始独立变更，所需依赖修复按实际影响处理。公共组件提取与无关子仓升级、签名 RC 和生产部署分别管理；原回执仍只证明原输入。新组合最终正式采用遵守消费者已有的适用流程，不以局部测试替代，也不要求开工前先完成三个工作区全面升级。

在 DuckLake 工作区建立本独立仓的固定源码入口；子模块位置、源码引用或包引用方式由首个实现变更明确并记录。不要在 SDK 或 Workspace 私有目录先保留另一份公共实现。

## 3. 建立必要项目与契约

第一阶段拟建 `src/Du.Identity.Client/`，必要测试放在本仓 `tests/`，目标 .NET 10。建立一个脱离产品工作区的最小消费入口，用于独立构建和公开协议验证；具体路径与命令在实现后记录。

基础 Client 不引用 Du.Identity.Core、EF Core、SQLite、PocketTenant 或 DuckLake 的业务 SDK、业务模型、Avalonia 和桌面监听器。`Du.Identity.Client.Desktop` 在 D1 按实际需要建立。

首个实现变更确定必要的配置、令牌结果、错误、取消和凭据提供边界。优先满足两个真实调用点，不预建多供应商插件框架、通用秘密管理器或空适配项目。

DuckLake 两个现有机器入口使用手写 HTTP。先明确现有协议行为与要保留的差异，再评估是否使用 `Duende.IdentityModel` 等内部实现；若更换实现，记录差异并验证。`OidcClient` 的浏览器与用户会话能力属于 D1，不作为机器首版依赖。公共 API 使用本组件自己的必要类型。

## 4. M1：从 SDK 提取，并立即回接

来源为 [ClientCredentialsAccessTokenProvider](https://github.com/dusdong/Du.DuckLake.Client/blob/5050e8576a9e4453d71378ae39e04d32c6f1357a/src/Du.DuckLake.Client/V2/Auth/ClientCredentialsAccessTokenProvider.cs)。它已包含 Basic 客户端认证、scope 规范化、实例内缓存、并发合并、有效期和错误处理。

实施顺序：

1. 明确 SDK 的现有公开接口与行为，由 SDK 保留符合原接口的薄适配器。
2. 将通用请求、响应解析和错误处理放入 Client；凭据和端点由宿主明确提供。
3. 提取实际需要的缓存与并发协调，明确时钟、HTTP 资源、取消和配置的生命周期。
4. 回接 SDK，并保留原业务 API 调用、scope 语义与异常映射。
5. 复用现有行为测试，针对提取带来的依赖和缓存隔离风险补充验证。
6. 连接明确版本的独立 Identity Host，使用受控测试身份完成真实 SDK/API 调用。

缓存应按完整客户端配置隔离。现有提供器实例内按 scope 分槽的做法不能变成跨实例、仅按 scope 的全局缓存。上下文替换和凭据轮换的支持方式必须明确；不支持动态替换时也应明确重建提供器或失效旧缓存的要求。

访问令牌到期后的处理是重新执行 Client Credentials，不是消费用户 Refresh Token。当前机器首版不引入长期用户会话持久化。

## 5. M2：接入 Onboarding，验证另一种调用约束

来源为 [OAuthClientCredentialsTokenProvider](https://github.com/dusdong/Du.DuckLake.Workspace/blob/b4262e748ef8e822e2600adce9afedbaf11231e2/src/Du.DuckLake.Onboarding/Adapters/OAuthClientCredentialsTokenProvider.cs)。它通过 `ICredentialReader` 取凭据，要求请求 scope 与配置一致，以请求体提交凭据，当前没有 SDK 式缓存。

把共同协议调用接到 Client，同时保留：

- 消费者拥有的凭据读取方式、用途和身份配置。
- `client_secret_basic` 与请求体认证的明确选择。
- Onboarding 的 exact scope 约束及产品错误映射。
- 缓存是否启用、有效期和请求时机的明确行为。
- 业务接入 Saga、资源授权和原有 API 调用责任。

两个旧实现对响应字段、缺失 `expires_in` 和到期处理也存在差异。若统一为更严格规则，须在实现变更中说明受影响行为并定向验证，不把语义变化隐藏在文件移动中。

完成两个入口后检查公共 API 是否仍带有 SDK 或 Onboarding 的产品假设。两者属于同一产品；此时可以报告 DuckLake 已采用，不能报告跨产品已采用。

## 6. 独立消费与组合采用

Client 的组件测试和最小消费入口应能在不检出完整 DuckLake、PocketTenant 或身份数据库的情况下构建。服务联调只使用公开端点、已登记身份和明确配置，不由客户端初始化身份服务。

DuckLake 已有独立 Du.Identity Host，可作为 M1/M2 的真实服务环境。隔离客户端入口也可连接该 Host，用于确认没有工作区内部运行依赖。只有出现协议兼容性缺口或服务侧回归需要时，再由 Identity.Workspace 补充对照；不重复要求整套环境。详见[独立服务联调](../integration/identity-workspace.md)。

源码组合与包消费分别说明。若 SDK 以 nupkg 交付，应使用同一 Client 候选构建的包验证 SDK 的传递依赖和隔离安装，可使用测试本地包源完成，不以公开 NuGet 发布作为本次采用前提。

记录实际 Client、SDK、Workspace 和身份服务提交。公共源码形成可达提交后，由消费方固定对应输入；正式采用按 DuckLake 现有适用流程为新组合取得结果。旧产品验收不能自动延伸到新组件。

## 7. 后续桌面与并行存储工作

D1 从 PocketTenant 的真实协议、浏览器、会话和存储实现继续提取，保留登录、刷新、恢复后的业务准入。其源码地图与产品要求见[PocketTenant 接入](../integration/pockettenant.md)，行为设计见[客户端生命周期](../architecture/client-lifecycle.md)。

Web 初次登录、Cookie/票据与 API Bearer 验证保留相应宿主职责。以后按真实重复代码评估扩展，不要求机器首版同步重写全部 Web 路径，也不将其设为进入 D1 的必经任务。

PortableLocal 的服务端合同、后端和 PocketTenant 产品采用可独立并行，不等待 M1/M2/D1 全部完成。机器凭据提供、用户会话持久化和服务端秘密/私钥分别承担责任，详见[存储边界](../architecture/credential-storage.md)。

## 8. 验证与交付

机器阶段重点验证正常取令牌和真实 API、拒绝路径、有效期、并发、取消、缓存隔离、凭据来源与诊断脱敏。三平台按实际声明的机器能力验证，后续桌面阶段再验证真实浏览器、回调和会话。详细矩阵只维护在[验收约定](../quality/acceptance.md)。

| 结果 | 所需事实 |
| --- | --- |
| 组件实现候选 | Client 提交、独立构建与组件行为结果、明确支持范围 |
| DuckLake SDK 接入结果（M1） | SDK 实际适配、固定 Client 输入及声明路径的真实结果 |
| 机器客户端首版采用（M1 + M2） | SDK 与 Onboarding 采用；独立消费、声明平台与新组合适用验收成立 |
| 桌面与跨产品采用（D1） | PocketTenant 固定 Client 输入，并通过声明范围的实际桌面产品流程 |

文档完成不勾选运行任务。进入实现后由对应 OpenSpec change 维护执行任务，本页维护工程安排并链接该变更，路线图维护阶段状态。组件实现、产品采用、包发布和生产交付分别确认。

[文档导航](../README.md)
