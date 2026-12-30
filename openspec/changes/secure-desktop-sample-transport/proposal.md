# Proposal

## Why

用户需要在本人批准的本机实例登录，重开后继续工作，退出后确认原登录不能恢复。现有 SDK 在登录和刷新时没有核对发现中的撤销地址，原桌面样例的两种模式也未限定为本实例批准的 TLS 叶。

## What Changes

- **BREAKING** 登录和刷新须先确认发现中的撤销地址与固定配置完全一致。保留单独撤销及浏览器退出的独立结果。
- **BREAKING** DesktopClient 的内存和 PortableLocal 模式都要求启动方独立传入获准目标和公开叶。每条后台连接在 HTTP 前验证，浏览器沿用正常 TLS。
- 用合成输入验证成功、拒绝、取消、恢复与资源释放。后继交付时绑定随包说明、同版原样例和完整依赖锁，保留历史版本用途。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `desktop-session-control` 增加登录、刷新及单独撤销的发现检查和拒绝结果。
- `public-sdk-delivery` 增加原桌面样例的受限连接和后继交接要求。

## Impact

涉及 DesktopOidcClient、DesktopClient、对应测试、后续打包说明及交付记录。沿用现有公开 API 和依赖。Workspace 的 Sessions、Administration、DualProducts、内嵌宿主和独立包接入方须复核登记与启动方式。服务协议、机器 SDK 和消费方业务策略不变。源码验证后，3.1、3.2 限于桌面后继的内部交付和本机 macOS ARM64 独立接收验证。业务现场、默认分支采用、公开发布与消费者采用另核。
