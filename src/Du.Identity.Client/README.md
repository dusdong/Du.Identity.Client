# Du.Identity.Client 0.1.0-preview.15

同一机器原包支持 macOS ARM64 Development 下连接 localhost 标准 Host 的合成订单和报表。两项逐次独立授权，各用自己的登记、调用方与资源。MachineClient 只检查安装。目标 net10.0，无额外 NuGet 依赖，采用 MIT，全文见包内 LICENSE。源码仓库为 https://github.com/dusdong/Du.Identity.Client.git 。本版调整样例和交付说明，SDK API、配置与状态不变。

## 独立安装

向 Du.Identity.Workspace 维护者取得本项目、本批次有效的受控目录和独立确认的清单摘要。目录应包括 Du.Identity.Client.0.1.0-preview.15.nupkg、本次所需的同版样例与仅映射此包到本地源的 NuGet.Config。先核对授权范围、有效期、清单和逐件 SHA-256，再核对 nuspec 的 ID、版本、仓库和提交与清单中的可达打包来源、样例提交及随包资料。无提交的工作树包仅供提供方本地开发联调，不得交接。

使用 .NET SDK 10.0.405。只复制本次所需的样例到交接根外独立、属主私有可写的目录。通用安装检查在 samples/MachineClient 下执行，报表项目可直接按下文使用 samples/Sample.Worker。CONFIG 为已核对配置的绝对路径，NUGET_PACKAGES 须导出为新建空目录的绝对路径。

```sh
dotnet restore MachineClient.csproj --configfile "$CONFIG" --no-http-cache
dotnet build MachineClient.csproj --configuration Release --no-restore
```

两个样例各自只引用 Du.Identity.Client [0.1.0-preview.15]，原样例不含锁。报表检查将上述项目名换为 Sample.Worker.csproj。对每个待验样例，完成基础还原与构建后，须另换空缓存，在上述还原命令末尾追加 `--use-lock-file` 生成 packages.lock.json。核对仅有该精确版本及原包内容 SHA-512，再换空缓存，将该选项替换为 `--locked-mode` 复验并重新构建。每次均保留指定配置和禁用 HTTP 缓存的参数。

核对 obj/project.assets.json 仅解析该包，编译和运行资产均为 lib/net10.0/Du.Identity.Client.dll。缓存原包、输出 DLL 与业务进程实载 DLL 分别对照清单中的包和程序集摘要。仅 MachineClient 无参数执行 `dotnet bin/Release/net10.0/MachineClient.dll` 应退出 2，不请求令牌。安装检查不能证明 Host 兼容或业务获准。

## 订单验证

由 Workspace 维护的独立 Sample.Orders 按本次订单清单安装并核对同一原包。使用订单专属启动入口、受控凭据与实例材料，分别核对发现、兑换、订单访问和清理。不要向安装样例或报表 Worker 提交订单输入。

## 报表验证

按 samples/Sample.Worker/README.md 先用 `--verify-sdk` 离线核对 DLL 来源。由受控父进程逐次启动原 Worker，分别用 stdin 传单次凭据、独立只读匿名管道传获准公开叶，并设置 DU_REPORT_LEAF_FD 和 DU_REPORT_LEAF_SHA256。身份连接固定为 https://localhost:7443/ ，每次均验证本实例精确叶，不改系统信任。仅向私有 Unix 套接字请求报表。自检不能替代真实认证和报表验收。该入口仅用于报表，不继承历史授权。

## SDK 调用

按本批说明独立准备项目登记、允许的 scope 和受控凭据。先核对受信 HTTPS Issuer 与令牌端点，禁用自动重定向，保留证书验证。参见 samples/MachineClient/Program.cs 的两种调用。

- Basic 使用固定身份创建 MachineTokenClient，工厂每次提供可独立释放的 HttpClient。调用 GetAccessTokenAsync 按 scope 缓存，凭据更换时重建客户端。
- PostBody 使用不含默认 Authorization 的 HttpClient，逐次调用 MachineTokenClient.RequestWithPostBodyAsync，由调用方管理连接和令牌生命周期。

MachineClient 的环境变量演示不用于传递项目凭据。使用本批受控入口运行独立业务程序，身份和权限由项目提供。认证失败或取消即停止资源调用。资源拒绝时分别核对令牌有效性与业务准入，不自动更换认证方式。

授权失效、来源异常、缺件、说明错版、项目引用替包或摘要不符即停用，保留版本、摘要和脱敏失败步骤，联系 Workspace 维护者复核，按本批说明清理。禁止记录凭据或令牌。仅在最新候选未变且授权、原件与状态重新核实后恢复。缺件不切回旧版。
