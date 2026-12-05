# 文档维护约定

更新日期：2026-12-01。

## 文档分别维护什么

| 位置 | 事实源 |
| --- | --- |
| 项目 `README.md` | 定位、当前阶段的短说明、主要入口 |
| `docs/README.md` | 文档目录和阅读导航 |
| `docs/product/roadmap.md` | 当前状态与阶段出口 |
| `docs/product/positioning-and-scope.md` | 产品目标和公共能力范围 |
| `docs/architecture/` | 当前采用的设计基线与行为边界 |
| `docs/decisions/` | 有长期影响的架构选择及理由 |
| `docs/development/` | 开发与提取的执行安排 |
| `docs/integration/` | 各消费者的配置、适配和采用责任 |
| `docs/quality/` | 必要验证的行为与证据范围 |
| `docs/references/` | 固定源码和外部一手资料 |

无需为每个目录再增加重复 README。总导航能够到达所有文档即可；目录增长到难以阅读时再拆分。

## 写作和引用

正文使用中文，协议、类型和文件名保留原名。文件名使用英文小写和连字符，便于稳定链接。仓内链接使用相对路径；跨仓源码事实尽量链接到完整提交 SHA，说明所述版本。引用当前官网资料时标记核对日期，不能把官网最新示例版本写成本产品已采用版本。

区分事实、设计建议和执行结果。接口、命令或文件尚未实现时明确标为拟议；不提供看起来可执行但不存在的脚本。演示配置使用占位符或 `.invalid` 域名，不写入真实账号、令牌、密码、私钥或环境绑定。

新仓自身的发布与许可证选择不从上游依赖自动推导。引用第三方时标注来源和实际组件；Duende OIDC 客户端与 IdentityServer 的许可和角色分别解释。

## 状态维护

统一使用“设计基线”“已实现”“已采用”“已验证”的准确含义。组件源码存在不表示产品已经接入；测试脚本存在不表示运行通过；一个平台成功不代表另外两个平台通过。

路线图维护当前阶段，其他页面链接到它。具体实现引入 OpenSpec 后，change 内维护执行任务，本目录维护稳定设计与指引，不复制两份完成清单。

研究索引中的旧提交继续解释当时结论。新的采用或验证记录使用新的明确输入，不改写历史来源使其看起来覆盖新实现。公共修复由 Client 仓维护，产品适配和采用结果由消费者维护。

## 每次文档修改的轻量检查

1. 确认导航可以到达新页面，重命名后的相对链接均有效。
2. 检查设计、实现和采用状态没有互相替代。
3. 检查源文件链接和版本叙述对应，避免复制过时统计。
4. 对架构边界有影响的改动，更新对应设计、接入页和路线图；小修正文直接修改相关页面。

本轮文档变更可以通过文件存在性、相对链接、Markdown 结构和内容一致性检查确认。运行代码的行为与平台结果由独立测试和组合验收分别验证。

[文档导航](README.md) · [项目首页](../README.md)

## 实现惯例

C# 工程按包和职责分目录。类型与方法使用 PascalCase，参数和局部变量使用 camelCase。字段既有 `_protocol` 等前缀形式也有 `timeProvider` 等形式，沿用相应文件周边写法。公开 SDK 项目启用可空引用和隐式 using，源码检出根未配置独立 formatter。依赖由相应 csproj 声明，机器和桌面项目分别编译。

机器入口以 `MachineAuthenticationException` 提供结构化错误。桌面协议和协调器以结构化状态与安全事件供宿主处理。库内测试分别以 MSTest 与 xUnit 验证可观察行为，桌面样例测试单列。

- 证据见 [机器项目](../src/Du.Identity.Client/Du.Identity.Client.csproj)、[机器异常](../src/Du.Identity.Client/MachineAuthenticationException.cs)、[桌面日志](../src/Du.Identity.Client.Desktop/DesktopIdentityLog.cs)、[桌面会话协调](../src/Du.Identity.Client.Desktop/DesktopSessionCoordinator.cs)、[验证入口](quality/acceptance.md#当前源码验证入口)。
