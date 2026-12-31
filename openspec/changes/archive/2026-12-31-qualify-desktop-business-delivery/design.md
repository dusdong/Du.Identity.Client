# Design

## Context

见 [proposal.md](proposal.md)。Client 基线 `6aa5c5d` 的桌面登录、刷新和单独撤销均核固定撤销地址。DesktopClient 以同一次读取的配置核准实例，支持受控启动器、逐连接验叶和 PortableLocal 显式恢复。缺口在交付用途。

## Goals / Non-Goals

**Goals:** 接收者能独立核对适用环境、依赖、许可、拒绝条件和重登路径。

**Non-Goals:** 不增加 SDK 接口或改变样例运行行为，不接入消费者策略，不操作真实浏览器或客体，不重打机器包。

## Decisions

1. 为 `Du.Identity.Client.Desktop` 选用 `0.1.0-preview.15`。只改外部说明会与 .14 包内限制冲突。不同包 ID 的机器 .15 沿用原身份。Workspace 的 Sessions、Administration 可切换源码和固定包，DualProducts 引用源码，S02 还要核原样例和观测版。各自复核引用和实载，不自动换版。
2. 先按[交付规则](../../../../docs/development/sdk-delivery.md)固定打包提交。只对该提交的 Git 归档离线打包、归一化各一次，再由新原件生成同版样例精确引用与完整锁。来源提交保留的旧样例不可用于交接。按清单分别核两次提交，防止预填未知摘要或循环引用。
3. 来源测试只用公开依赖和显式源码导入。原包验收改用原项目、空缓存与按 ID 映射的本地源，核还原图、输出和实际加载，分别记录原样例与附加观测的结果。

## Risks / Trade-offs

- [将说明当作现场许可] → 取件与运行逐项复核授权。真实浏览器、接线、组合和清理由 Workspace 另验。
- [同一 localhost 地址被复用] → 只有同版且原批准、实例、登记、材料、代次和提交状态都有效时才可重开。

## Migration Plan

换版或状态未决先停用并保留原件与资料。重新获准后准备新实例、新配置和新 profile 并显式登录，不自动迁移，不恢复旧凭据。
