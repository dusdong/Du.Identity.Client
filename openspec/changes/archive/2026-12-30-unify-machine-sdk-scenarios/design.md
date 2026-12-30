# Design

## Context

Sample.Orders 和 Sample.Worker 都使用 MachineTokenClient.GetAccessTokenAsync 与 RequestWithPostBodyAsync。两者启动材料、登记、资源和成功条件各异。现行交付规范包含旧包回放，报表规范要求切回首版，均与最新候选决定冲突。

## Goals / Non-Goals

**Goals:** 在最新有效源码上用同一机器版本支持两个独立获准场景，能拒绝错版、错摘要和缺失输入。

**Non-Goals:** 不改认证 API、业务策略、TLS、桌面或依赖。不在本轮打包、交接、变更 Workspace 或认定现场通过。

## Decisions

- 本仓项目及交付登记未占用 `0.1.0-preview.15`，选作开发号。与 Workspace 交付编号无关。冻结前再核来源与占用，禁止覆盖原件或扩写旧版说明。
- 保留调用方隔离。订单由 Workspace 的 Sample.Orders 处理，报表由原 Worker 处理。MachineClient 仅作安装检查。合并业务入口会混淆凭据通道与授权。
- 安装器要求精确的基础命令。另列生成单包锁和换空缓存锁定复验步骤，逐项目执行。离线自检仅证明本进程所载版本和摘要。

## Risks / Trade-offs

- 样例引用、说明和运行时版本漂移 → 核对项目与随包资料，实测 Worker 匹配及拒绝。
- 源码自检掩盖交付缺件 → 独立留待原包、安装、进程实载、业务与清理回执。

## Migration Plan

无 API 或数据迁移。待授权后以最新可达提交冻结原包和配套样例，Workspace 独立核实并更新两个调用方。各自重新核准、安装和验证。失败保全原件和状态，仅在同版授权、来源和状态重新核实后恢复。旧实例按归属获准停用与清理，不恢复业务。
