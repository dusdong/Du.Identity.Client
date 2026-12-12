# Du.Identity.Workspace 源码联调与实包验证

Du.Identity.Workspace 统筹公共路线、需求、兼容验证、版本推荐和受控分发，维护开发 AppHost、固定组合、联合验收及独立 Web 成品。Client 维护公共 SDK API、包、样例与测试。服务协议与实现归 Du.Identity，各产品据自身场景验收和采用。[Workspace 治理专题接入指南](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/architecture/identity-product-integration.md) · [Du.Identity 治理专题 ADR 0012](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/decisions/0012-du-identity-product-delivery-responsibilities.md)

## 开发和采用入口

| 任务 | 固定输入与适用范围 |
| --- | --- |
| 开发 AppHost 源码联调 | Du.Identity.Workspace 固定 Client `a3b5fbf`、服务 `ff5d803` 和 Framework `bd28565`。macOS ARM64 Development 的两条源码路径分别使用机器 `0.1.0-preview.6` 和桌面 `0.1.0-preview.4`，覆盖机器断点与桌面登录、刷新和退出。工作区按开发指南装配项目引用。[开发基线](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/eng/development-baseline.json) · [联合开发](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/architecture/client-joint-development.md) |
| 同一 Host 回归原包 | 同一 macOS ARM64 Development Host 还以隔离源和缓存验证机器和桌面各自的 `0.1.0-preview.2` 原包。服务与 SDK 的实际资产和结果见[四条路径原回执](https://github.com/dusdong/Du.Identity.Workspace/blob/74a0b3c6f358952074fc38538134bd233a759a81/openspec/changes/archive/2026-12-04-refresh-three-repo-development-baseline/verification-clients.md)。 |
| 复验 Du.Identity.Workspace 正式采用 | 机器 schema 7 和桌面 schema 8 由各自的冻结原包、三平台实际运行及清理结果支撑。 机器原包 SHA-256 为 `4586f1bff675599fd8d23f99689d5e0e406655a25423c22dbe4c26478177c74b`，桌面原包为 `d3980150cf2218fa36e6a52fef7bdd7a8a2dfe3cc11906ba3df986e5e7b27bf8`。按各原件的固定输入和适用场景复验。[Workspace 治理专题采用索引](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/adoption/README.md) |
| 运行独立 Web 成品 | Du.Identity.Workspace 的 `osx-arm64` Development 内部成品已验证首次准备、直接运行、原状态重启和清理。部署者按对应 RID 和环境回执选择。[Workspace 治理专题成品原回执](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/acceptance/independent-web-development-osx-arm64.md) |

## 新组合验收

1. 固定客户端、服务与 Framework 输入，明确源码或原包路径、适用平台、运行时和非秘密登记条件。源码复核记录项目引用，原包复核记录获取、摘要、还原与实际加载。
2. 机器验证 Basic、PostBody、有效期和错误凭据、scope 与 TLS。桌面分别验证授权码及 S256、state/nonce、回调、刷新、准入拒绝、重启恢复、显式本地退出和浏览器注销。用服务规范入口准备并清理对象，保留脱敏退出码、逐项结果与资源终态。
3. 提交结果给 Du.Identity.Workspace 的发行与兼容记录。旧包接新 Host、新包接拟支持 Host、历史回放分别登记。消费者选择实际采用前用自身业务、部署和平台条件复核。[Client 交付规则](../development/sdk-delivery.md) · [Workspace 治理专题发行清单](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/docs/operations/identity-product-release.md)

运行时通过公开协议使用实际 Host。CLI 和样例可以独立还原及运行，AppHost、服务源码与身份数据库属于服务准备和开发组合。依据见[服务治理专题实施计划](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/product/PLAN.md#公共变更交接)。

[文档导航](../README.md) · [验收范围](../quality/acceptance.md)
