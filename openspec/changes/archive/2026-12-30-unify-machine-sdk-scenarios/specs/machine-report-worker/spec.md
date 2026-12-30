# Spec Delta

## REMOVED Requirements

### Requirement: 两版内部试用必须可定位与恢复

**Reason**: 切换回首版会重新使用已停止验证的旧包。
**Migration**: 改用同一最新候选的离线自检、拒绝反馈及同版恢复。

## ADDED Requirements

### Requirement: 报表试用必须可定位与同版恢复

Client MUST 提供精确引用最新机器候选的同版 Worker，仅供单独获准的报表项目使用。Worker MUST 支持无凭据、无网络的离线实载核查。

#### Scenario: 同版恢复

- **WHEN** 故障后重新核实本次授权、原件、实例和状态，且最新候选未变
- **THEN** 可重新核对实载版本和独立预期摘要，兑换与报表分别实测，离线自检不能替代业务回执

#### Scenario: 交接拒绝和反馈

- **WHEN** 授权撤销、缺件、说明错版或加载版本、摘要不符
- **THEN** 停止受影响交付和恢复，不切回旧包。保留原件，将脱敏版本、摘要、失败步骤和影响范围反馈 Workspace 与负责仓，独立回读处理结果
