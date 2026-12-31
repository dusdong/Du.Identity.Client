# Proposal

## Why

Workspace 需要在本机与独立客体中，用真实系统浏览器验证合成用户登录、重开和退出。桌面 .14 的随包说明只覆盖获准本机的离线安装和合成验证，不能通过改写交付记录扩大原件用途。

## What Changes

- 为 macOS ARM64 Development 的受控合成业务联调交付桌面后继候选。明确接收、现场运行、浏览器资料和状态恢复各自的条件。
- 固定新原件、同版安装说明、DesktopClient 精确引用及完整锁，核实提供方离线结果。保留历史用途。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `public-sdk-delivery` 明确桌面联调交付可覆盖的环境、授权和拒绝条件。

## Impact

仅调整桌面版本和交付资料、样例依赖及锁。SDK 公开 API、协议、样例运行行为、持久格式和机器交付不变。Workspace 独立接收、真实浏览器资格、组合实测、推荐及消费者采用分别核实。
