# 定位与范围

日期：2026-12-01。状态：设计基线，待实现验证。

## 1. 产品定位

Du.Identity.Client 是独立维护的 .NET 客户端公共组件。它统一多个产品消费 OAuth 2.0 / OpenID Connect 身份服务时需要的协议接入和会话机制，使公共修复可以在一处完成，并由各产品明确采用。

首版面向当前 .NET 10 产品环境，以 PocketTenant 的桌面和 Web 客户端实现为主要提取输入。macOS、Windows、Linux 原生运行是目标；不把 Docker、Kubernetes 或虚拟机作为运行或验收前提。本轮不增加 .NET 6/8、多种 UI 框架或其他平台的支持承诺。

Du.Identity.Client 与 Du.Identity 服务端分别维护代码和版本。共享代码不等于共享账号、数据库、Issuer 或登录会话；不同安装的状态继续按各自身份配置隔离。普通协议消费者仍可使用其他语言或客户端库，无须引用本组件。

既有服务消费模型与产品源码见[研究索引](../references/source-review-20261201.md)。

## 2. 要解决的问题

PocketTenant 的桌面和 Web 分别维护 Discovery、刷新、结果约束及业务准入衔接；DuckLake SDK 和 Onboarding 也分别维护机器取令牌流程。这些代码中既有通用机制，也有必须由产品持有的授权和生命周期规则。

本组件要达到三个结果：

1. 通用身份机制有唯一维护位置，消费方可以固定版本采用。
2. 客户端可以独立构建与测试，不把服务端、数据库或某个业务产品作为运行依赖。
3. 在提取和升级过程中保留真实行为，尤其是刷新并发、重启恢复、注销失效与业务准入。

## 3. 主要使用者

| 使用者 | 所需能力 | 仍由其拥有的内容 |
| --- | --- | --- |
| 桌面产品 | 浏览器登录、令牌刷新、恢复与注销 | 产品 UI、profile、服务状态和业务准入 |
| Web 产品 | 可复用协议请求与结果处理 | Web 认证方案、Cookie/票据装配和业务身份投影 |
| 机器客户端与 SDK | Client Credentials 请求、凭据接入及缓存协调 | Client 身份、允许的 scope、业务 API 调用 |
| 身份联调工作区 | 用独立 Host 验证协议消费 | 服务启动、客户端登记与联调输入准备 |

机器客户端使用自身凭据获取访问令牌；访问令牌过期后重新申请，不与交互用户的 Refresh Token 会话混为同一机制。

## 4. 首版范围

计划建立两个项目：

- `Du.Identity.Client`：公共配置、结果与错误；协议接入、刷新和会话机制；显式存储接口。
- `Du.Identity.Client.Desktop`：系统浏览器、loopback 回调及桌面适配。

首版主线是在 PocketTenant 中提取并实际采用这些能力，再通过一条独立 Host 场景验证组件可脱离 PocketTenant 使用。DuckLake 的机器客户端紧接着提供第二个产品采用场景。详细阶段见[路线图](roadmap.md)。

初版保留已经使用的 Duende 客户端协议实现。公共 API 使用本组件自己的类型；具体方法与类型名由首个实现变更确定，当前文档不构成已发布 API 清单。

## 5. 公共机制和产品判断

| 事项 | 公共组件责任 | 消费方责任 |
| --- | --- | --- |
| 协议配置 | 验证配置结构、执行可信端点策略 | 提供 Issuer、ClientId、回调和允许的 scope |
| 身份结果 | 保持可信 Issuer/Subject，检查协议与令牌结果 | 将身份绑定到本地业务用户 |
| 授权 | 提供经过验证的身份与令牌信息 | 角色映射、实例/资源权限、业务访问资格 |
| 会话 | 刷新协调、恢复/注销语义、存储协议 | 隔离上下文、后端选择、产品接受会话的时机 |
| HTTP 与浏览器 | 协议调用和回调约束 | 产品资源归属、生命周期装配和用户表达 |

公共库不引用 PocketTenant.Admin.Sdk、PocketTenant 业务模型、Avalonia UI 或 Du.Identity 服务端 Core。业务登录、刷新和恢复后的准入检查由产品适配层执行，抽取不得将其删除。

## 6. 本组件的边界

身份服务端仍拥有用户、密码、角色与客户端登记、令牌签发、身份数据库、服务端签名和加密材料。资源 API 的访问令牌验证是另一种集成职责，不强制所有 API 引用桌面客户端或采用 `UseLocalServer()`。

PocketTenant 实例权限、DuckLake ResourceGrant 和 Onboarding Saga 继续属于各产品。PocketEngine/PocketBase 租户数据面的认证不因本组件建设而自动迁移。

PortableLocal 的客户端会话后端可与本组件协同实现；完整解除产品 Keychain 强依赖仍覆盖服务端秘密、私钥、Data Protection 和 TLS。详见[存储设计](../architecture/credential-storage.md)。

## 7. 成功标准

首版成功体现为：公共代码由本仓独立维护，PocketTenant 已真实采用，独立 Host 联调能够运行，并对实际声明的平台和流程提供验证。组件测试通过不自动表示所有产品已采用；文档建立也不表示运行能力已经交付。

[文档导航](../README.md) · [首版实施计划](../development/first-implementation-plan.md)
