# Proposal

## Why

现有机器候选只覆盖报表，订单不能沿用旧包或借用报表授权。两者都通过现有机器 API 兑换令牌，需要同一可独立核验的新版及各自的调用方。

## What Changes

- 使用一个最新机器候选，配套同版安装样例和报表 Worker，分开核准订单与报表。
- **BREAKING** 停止旧包获取、回放、适配、回退及新增交付。只在同版条件仍成立时恢复，保全历史记录。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `public-sdk-delivery` 统一候选身份、适用范围、受控接收和恢复条件。
- `machine-report-worker` 以同版自检和故障恢复取代两版往返试用。

## Impact

调整机器项目版本、随包说明、MachineClient、Sample.Worker、自检与测试。SDK API、依赖、持久状态和服务契约不变。Workspace 另行采用、验证和决定交付。
