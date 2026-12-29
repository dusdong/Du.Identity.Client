# Du.Identity.Client 0.1.0-preview.14

供单独获准的 sample-reports 在 macOS ARM64、Development、localhost 标准 Host 下使用同版 Sample.Worker 进行真实报表验证。MachineClient 只用于安装检查。目标 net10.0，无额外 NuGet 依赖，采用 MIT，全文见包内 LICENSE。源码仓库为 https://github.com/dusdong/Du.Identity.Client.git 。本版调整样例和交付说明，SDK API、配置与状态不变。

## 独立安装

向 Du.Identity.Workspace 维护者取得本项目、本批次有效的受控目录和独立确认的清单摘要。目录应包括 Du.Identity.Client.0.1.0-preview.14.nupkg、同版 samples/MachineClient、samples/Sample.Worker 与仅映射此包到本地源的 NuGet.Config。先核对授权范围、有效期、清单和逐件 SHA-256，再核对 nuspec 的 ID、版本、仓库和提交与清单中的可达打包来源、样例提交及随包资料。无提交的工作树包仅供提供方本地开发联调，不得交接。

使用 .NET SDK 10.0.405，在独立目录的 samples/MachineClient 下执行。CONFIG 为已核对配置的绝对路径，NUGET_PACKAGES 须导出为新建空目录的绝对路径。

```sh
dotnet restore MachineClient.csproj --configfile "$CONFIG" --no-http-cache --use-lock-file
dotnet build MachineClient.csproj --configuration Release --no-restore
```

再为 samples/Sample.Worker 单独准备空缓存，将上述命令中的项目名改为 Sample.Worker.csproj。两个样例均只引用 Du.Identity.Client [0.1.0-preview.14]，源码无外部包依赖或现成锁。接收方须按本批核准原包生成并核对各自的单包锁，再用 `--locked-mode` 从独立空缓存复验。核对 obj/project.assets.json 仅解析该包，编译和运行资产均为 lib/net10.0/Du.Identity.Client.dll。缓存原包、输出 DLL 与业务进程实载 DLL 分别对照清单中的包和程序集摘要。无参数执行 `dotnet bin/Release/net10.0/MachineClient.dll` 应退出 2，不请求令牌。安装检查不能证明 Host 兼容或业务获准。

## 报表验证

按 samples/Sample.Worker/README.md 先用 `--verify-sdk` 离线核对 DLL 来源。由受控父进程逐次启动原 Worker，分别用 stdin 传单次凭据、独立只读匿名管道传获准公开叶，并设置 DU_REPORT_LEAF_FD 和 DU_REPORT_LEAF_SHA256。身份连接固定为 https://localhost:7443/ ，每次均验证本实例精确叶，不改系统信任。仅向私有 Unix 套接字请求报表。自检不能替代真实认证和报表验收。本版不用于订单，也不继承旧版报表授权。

## SDK 调用

按本批说明独立准备项目登记、允许的 scope 和受控凭据。先核对受信 HTTPS Issuer 与令牌端点，禁用自动重定向，保留证书验证。参见 samples/MachineClient/Program.cs 的两种调用。

- Basic 使用固定身份创建 MachineTokenClient，工厂每次提供可独立释放的 HttpClient。调用 GetAccessTokenAsync 按 scope 缓存，凭据更换时重建客户端。
- PostBody 使用不含默认 Authorization 的 HttpClient，逐次调用 MachineTokenClient.RequestWithPostBodyAsync，由调用方管理连接和令牌生命周期。

MachineClient 的环境变量演示不用于传递项目凭据。使用本批受控入口运行独立业务程序，身份和权限由项目提供。认证失败或取消即停止资源调用。资源拒绝时分别核对令牌有效性与业务准入，不自动更换认证方式。

授权失效、来源异常、缺件、说明错版、项目引用替包或摘要不符即停用，保留版本、摘要和脱敏失败步骤，联系 Workspace 维护者复核，按本批说明清理。禁止记录凭据或令牌。首次接入未验证跨版回退。
