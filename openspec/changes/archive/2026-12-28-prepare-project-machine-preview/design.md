# Design

## Context

机器 .11 随包入口指向受限报表项目，Worker 校验版本并绑定该项目。MachineClient 已演示 Basic 和 PostBody，可作为不依赖业务环境的安装入口。

## Goals / Non-Goals

**Goals:** 在 macOS ARM64 Development 为新项目提供独立还原步骤、来源核验和错误处理。

**Non-Goals:** 不增改 API、服务、依赖或桌面包，不接管业务策略，不承诺升级。

## Decisions

- 保留 .11 和工作树开发版 .12。机器 .12 未声明打包提交，不补写来源或重打同版。后继 Du.Identity.Client 0.1.0-preview.13 待从可达提交单次打包，与 Du.Identity.Client.Desktop 的同版本号按包 ID 区分。两个源码样例均用精确包引用，Worker 自检同步更新，历史回放仍取历史提交。
- 用 MachineClient 验证包安装与缺参拒绝，不为安装检查索取凭据。报表 Worker 仅补充离线实载检查，Workspace 自行核验订单调用进程。
- 工作树开发包单独记录输入与摘要。正式冻结须另从可达提交按交付规则执行，禁止拿工作树测试记录证明正式候选。

## Risks / Trade-offs

同版本开发字节混入交付将破坏来源判断。隔离目录和缓存，分开记录用途。出现同版异字节即停止推进，保留现场并换后继版本。无 API 和状态迁移，首次接入失败即停用并按本批说明清理，不借报表原包回退。
