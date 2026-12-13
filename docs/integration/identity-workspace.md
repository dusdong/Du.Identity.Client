# Du.Identity.Workspace 源码联调与实包验证

Du.Identity.Workspace 统筹公共路线、需求、兼容验证、版本推荐和受控分发，维护开发 AppHost、固定组合、联合验收及独立 Web 成品。Client 维护公共 SDK API、包、样例与测试。服务协议与实现归 Du.Identity，各产品据自身场景验收和采用。[Workspace 治理专题接入指南](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/architecture/identity-product-integration.md) · [Du.Identity 治理专题 ADR 0012](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/decisions/0012-du-identity-product-delivery-responsibilities.md)

## 开发和采用入口

| 任务 | 固定输入与适用范围 |
| --- | --- |
| 当前开发基线与双环境 | Du.Identity.Workspace 固定 Client `c1ff441`、服务 `2ac1633` 和 Framework `1bf96f5`。2026-12-12 的受测 Workspace 为 `38a123f`，回执提交为 `42cec54`。macOS ARM64 上 Development 与 Integration 已实测。[开发基线](https://github.com/dusdong/Du.Identity.Workspace/blob/42cec54a660276b1afc122fe9ce4deaad4201f27/eng/development-baseline.json) · [双环境回执](https://github.com/dusdong/Du.Identity.Workspace/blob/42cec54a660276b1afc122fe9ce4deaad4201f27/openspec/changes/govern-identity-product-delivery/verification-host.md) · [联合开发](https://github.com/dusdong/Du.Identity.Workspace/blob/42cec54a660276b1afc122fe9ce4deaad4201f27/docs/architecture/client-joint-development.md) |
| 同一 Development Host 的四条客户端路径 | 源码使用机器 `0.1.0-preview.8`、桌面 `0.1.0-preview.4`，原包使用机器及桌面各自的 `0.1.0-preview.2`。机器原包覆盖 Basic、PostBody 各五项正反场景，两条桌面路径均验证登录、刷新、浏览器注销与空会话。原件摘要、加载资产和清理见[四路回执](https://github.com/dusdong/Du.Identity.Workspace/blob/42cec54a660276b1afc122fe9ce4deaad4201f27/openspec/changes/govern-identity-product-delivery/verification-clients.md)。 |
| 内部候选原包 | 机器 `.9` 和桌面 `.5` 在同机独立接收后，以 Workspace `eae4324` 对服务 `2ac1633` 完成 macOS ARM64 Development 实测。回执 `065cc86` 已确认恢复清理。[接收、实测与历史回放](../../openspec/changes/archive/2026-12-13-govern-public-sdk-delivery/verification.md#本机独立接收与兼容交接) |
| 复验 Du.Identity.Workspace 正式采用 | 机器 schema 7 和桌面 schema 8 由各自的冻结原包、三平台实际运行及清理结果支撑。 机器原包 SHA-256 为 `4586f1bff675599fd8d23f99689d5e0e406655a25423c22dbe4c26478177c74b`，桌面原包为 `d3980150cf2218fa36e6a52fef7bdd7a8a2dfe3cc11906ba3df986e5e7b27bf8`。按各原件的固定输入和适用场景复验。[Workspace 治理专题采用索引](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/adoption/README.md) |
| 运行独立 Web 成品 | Du.Identity.Workspace 的 `osx-arm64` Development 内部成品已验证首次准备、直接运行、原状态重启和清理。部署者按对应 RID 和环境回执选择。[Workspace 治理专题成品原回执](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/acceptance/independent-web-development-osx-arm64.md) |

2026-12-04 的旧开发组合由服务 `ff5d803`、Client `a3b5fbf`、Framework `bd28565` 固定。机器 `0.1.0-preview.6` 和桌面 `0.1.0-preview.4` 源码与两份原包的旧回归可按[历史四路回执](https://github.com/dusdong/Du.Identity.Workspace/blob/74a0b3c6f358952074fc38538134bd233a759a81/openspec/changes/archive/2026-12-04-refresh-three-repo-development-baseline/verification-clients.md)复核。P1 结论覆盖 macOS ARM64 联验及两个旧包对新 Host 的兼容。其他平台、推荐、分发和消费方升级仍各自取证。[服务治理专题交接](https://github.com/dusdong/Du.Identity/blob/45bb656859c019985c8e0f4d6ca2bd712b1d8715/docs/product/PLAN.md#2026-12-12-服务依赖候选交接与复验)

## 新组合验收

1. 固定客户端、服务与 Framework 输入，明确源码或原包路径、适用平台、运行时和非秘密登记条件。源码复核记录项目引用，原包复核记录获取、摘要、还原与实际加载。
2. 机器验证 Basic、PostBody、有效期和错误凭据、scope 与 TLS。桌面分别验证授权码及 S256、state/nonce、回调、刷新、准入拒绝、重启恢复、显式本地退出和浏览器注销。用服务规范入口准备并清理对象，保留脱敏退出码、逐项结果与资源终态。
3. 提交结果给 Du.Identity.Workspace 的发行与兼容记录。旧包接新 Host、新包接拟支持 Host、历史回放分别登记。消费者选择实际采用前用自身业务、部署和平台条件复核。[Client 交付规则](../development/sdk-delivery.md) · [Workspace 治理专题发行清单](https://github.com/dusdong/Du.Identity.Workspace/blob/065cc865f239003ab247965f4e43fd3f2fba5a19/docs/operations/identity-product-release.md#可查验的交付与兼容范围)

运行时通过公开协议使用实际 Host。CLI 和样例可以独立还原及运行，AppHost、服务源码与身份数据库属于服务准备和开发组合。依据见[服务治理专题实施计划](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/product/PLAN.md#公共变更交接)。

[文档导航](../README.md) · [验收范围](../quality/acceptance.md)
