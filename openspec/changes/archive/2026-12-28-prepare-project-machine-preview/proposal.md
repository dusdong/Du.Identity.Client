## Why

机器 .11 的说明和验收限定在独立报表试用。新项目需要能核对并安装的机器 SDK，不能继承历史授权或把报表样例当作订单项目。

## What Changes

- 机器包及单项样例用 0.1.0-preview.12 做本地开发验证，后继 0.1.0-preview.13 准备从可达提交单独冻结，说明受控来源、安装核验、现有 API 和停止条件。
- 将通用安装样例与报表 Worker、Workspace 维护的业务项目分开。保留 .10 和 .11 的原件与适用范围。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `public-sdk-delivery`：明确机器 SDK 向独立新项目交付时的样例、范围与证据要求。

## Impact

涉及机器包元数据、MachineClient、Worker 自检及文档测试。SDK API、依赖、服务契约与桌面交付不变。开发测试产物不授予分发权限。
