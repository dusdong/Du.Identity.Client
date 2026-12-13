# Design

## Context

旧 MachineClient 以环境变量接收凭据且仅取令牌。新示例由 Web 工具启动，独立 API 判断业务权限。

## Goals / Non-Goals

**Goals:** 两个独立源码提交分别对应 0.1.0-preview.10 和 0.1.0-preview.11。使用 .NET SDK 10.0.405 和仅含获准包的本地源。

**Non-Goals:** 不迁移数据、不调整公开 API、不向其他项目推广。

## Decisions

独立 Worker 使用固定 localhost HTTPS 与系统信任，发现匹配后借 SDK 兑换。记录 HTTP 实际状态，避免把其他 2xx 当成成功。使用专属 ConnectCallback 连接 Unix 套接字，避免网络回退。仅返回固定 JSON 字段，未知故障按阶段分类。测试链接样例逻辑并注入替身，不给样例增加依赖。

后继补离线比对实载 DLL 与独立清单摘要的入口，避免排查来源时先准备实例。保留两份独立输出，回退时停止 Worker 并切换整份旧输出。

## Risks / Trade-offs

本地套接字依赖操作者和 API 保持私有目录归属。替身只能验证请求和拒绝分支，真实证书、端点、独立接收与进程证据由 Workspace 逐版核对。撤销后停止使用，保留原件与脱敏反馈。
