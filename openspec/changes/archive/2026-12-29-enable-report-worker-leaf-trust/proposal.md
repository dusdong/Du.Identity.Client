# Proposal

## Why

现有报表 Worker 依赖默认受信链，无法在不修改系统信任的前提下限定到本人批准的自签实例。订单开发版 .13 仅覆盖安装及离线回归，不能改写其原件或扩大用途。

## What Changes

- **BREAKING** 新 Worker 保留原四参数及离线自检。业务入口新增独立公开叶管道和预期摘要，缺失即拒绝。发现及两种兑换均须逐连接校验对端。
- 机器 SDK、随包说明和两项样例升至 `0.1.0-preview.14` 开发版。MachineClient 只验安装，Sample.Worker 用于另行获准的 Development 实际报表验证。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `machine-report-worker` 增加独立叶通道和每次发送前的实例校验要求。

## Impact

仅影响机器样例启动方与同版交付资料。由受控父进程核定实例、提供新输入，缺件时停用。公共 SDK API、业务绑定、存储、桌面及既有原件均不变。沿用现有交付规范，本次只验证源码。
