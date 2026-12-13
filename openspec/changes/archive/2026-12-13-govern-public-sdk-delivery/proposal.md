# 公共 SDK 交付治理

## Why

DuckLake 已在固定组合采用机器包 `0.1.0-preview.8`，该原包内 README 与同源公开样例仍指向 `0.1.0-preview.2`。独立接入方需要按实际字节、配套样例和受测宿主选择 SDK，维护者需要可重复的交付与兼容验证。

## What Changes

- 由 Client 维护机器与桌面 SDK 的交付清单、包内说明、同版样例和验收证据，按候选分别核对实际还原、安装与加载身份。
- 记录独立获取和兼容交接的证据，覆盖旧包对新 Host、后继包对拟支持 Host、历史原包回放和失败拒绝。
- 为 SDK 公共缺陷和破坏性改动登记受影响版本、迁移、回退与通知输入。Du.Identity.Workspace 统筹路线、需求、兼容及版本推荐，消费者独立确认实际采用。

## Capabilities

### New Capabilities

- `public-sdk-delivery` 约束机器与桌面 SDK 的版本身份、随包资料、独立消费及跨仓兼容交接。

### Modified Capabilities

无。

## Impact

涉及包的元数据、README、精确样例依赖及锁、测试入口和随包说明。历史冻结原件、既有 API 与协议以及各消费者回执按原身份回读。候选版本、渠道及实际发布将依据后续获准任务与验证决定。服务归属见 [Du.Identity 治理专题 ADR 0012](https://github.com/dusdong/Du.Identity/blob/6949000ae8caea1ea6554b207a1dea53d7b1a2f8/docs/decisions/0012-du-identity-product-delivery-responsibilities.md)，产品交付见 [Du.Identity.Workspace 治理专题](https://github.com/dusdong/Du.Identity.Workspace/blob/ccc9409ad5adf875b3b5ea0b0e2d9990732b0971/openspec/changes/govern-identity-product-delivery/proposal.md)。
