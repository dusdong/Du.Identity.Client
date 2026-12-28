# Du.Identity.Client 0.1.0-preview.13

供单独获准的新项目在 macOS ARM64、Development、localhost 标准 Host 下验证机器认证。目标 net10.0，无额外 NuGet 依赖，采用 MIT，全文见包内 LICENSE。源码仓库为 https://github.com/dusdong/Du.Identity.Client.git 。本版调整样例和交付说明，SDK API、配置与状态不变。

## 独立安装

向 Du.Identity.Workspace 维护者取得本项目、本批次有效的受控目录和独立确认的清单摘要。目录应包括 Du.Identity.Client.0.1.0-preview.13.nupkg、同版 samples/MachineClient 与仅映射此包到本地源的 NuGet.Config。先核对授权范围、有效期、清单和逐件 SHA-256，再核对 nuspec 的 ID、版本、仓库和提交与清单中的可达打包来源、样例提交及随包资料。无提交的工作树包仅供提供方本地开发联调，不得交接。

使用 .NET SDK 10.0.405，在独立目录的 samples/MachineClient 下执行。CONFIG 为已核对配置的绝对路径，NUGET_PACKAGES 须导出为新建空目录的绝对路径。

```sh
dotnet restore MachineClient.csproj --configfile "$CONFIG" --no-http-cache
dotnet build MachineClient.csproj --configuration Release --no-restore
```

样例仅引用 Du.Identity.Client [0.1.0-preview.13]，无锁文件。核对 obj/project.assets.json 仅解析该包，编译和运行资产均为 lib/net10.0/Du.Identity.Client.dll。缓存原包、输出 DLL 与业务进程实载 DLL 分别对照清单中的包和程序集摘要。无参数执行 `dotnet bin/Release/net10.0/MachineClient.dll` 应退出 2，不请求令牌。安装检查不能证明 Host 兼容或业务获准。

## 接入项目

按本批说明独立准备项目登记、允许的 scope 和受控凭据。先核对受信 HTTPS Issuer 与令牌端点，禁用自动重定向，保留证书验证。参见 samples/MachineClient/Program.cs 的两种调用。

- Basic 使用固定身份创建 MachineTokenClient，工厂每次提供可独立释放的 HttpClient。调用 GetAccessTokenAsync 按 scope 缓存，凭据更换时重建客户端。
- PostBody 使用不含默认 Authorization 的 HttpClient，逐次调用 MachineTokenClient.RequestWithPostBodyAsync，由调用方管理连接和令牌生命周期。

MachineClient 的环境变量演示不用于传递项目凭据。使用本批受控入口运行独立业务程序，身份和权限由项目提供。认证失败或取消即停止资源调用。资源拒绝时分别核对令牌有效性与业务准入，不自动更换认证方式。历史报表 Worker 和授权均不适用于新项目。

授权失效、来源异常、缺件、说明错版、项目引用替包或摘要不符即停用，保留版本、摘要和脱敏失败步骤，联系 Workspace 维护者复核，按本批说明清理。禁止记录凭据或令牌。首次接入未验证跨版回退。
