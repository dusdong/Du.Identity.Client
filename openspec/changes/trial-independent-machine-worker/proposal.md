# Proposal

## Why

机器 .9 只验证过同用户安装。独立项目仍需凭同版样例区分兑换失败与报表拒绝，并在升级后恢复原组合。

## What Changes

在获准的 Barn macos-clean、macOS ARM64 Development 示例项目内，分两次交接机器 .10、.11 与 Sample.Worker，后继增加离线来源诊断。

## Capabilities

### New Capabilities

- `machine-report-worker`: 受控取令牌、读取合成报表、脱敏诊断和两版切换。

### Modified Capabilities

无。交付身份继续遵循 public-sdk-delivery。

## Impact

仅涉及机器包版本与说明、两份机器样例、定向测试和交接记录。SDK API、桌面、服务协议和既有采用不变。
