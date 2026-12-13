# Du.Identity.Client 0.1.0-preview.11

仅供获准 Barn macos-clean 独立示例项目在 macOS ARM64 Development 内部试用。目标 net10.0，无额外 NuGet 依赖，MIT 见包内 LICENSE。相对 .10 新增 Worker 离线来源诊断，机器 SDK API、配置与存储不变。

向 Workspace 维护者经获准目录取得本版清单、原包、同版 samples/Sample.Worker 和 NuGet.Config。先独立确认清单摘要，再逐件比对 SHA-256、来源提交与许可。仅使用清单指定的本地 feed。缺件、错版、撤销或未授权时停止，不得转发。

使用 .NET SDK 10.0.405，在样例项目目录执行。将 CONFIG 设为上述配置绝对路径，NUGET_PACKAGES 设为本版新空目录。

```sh
dotnet restore Sample.Worker.csproj --configfile "$CONFIG" --no-http-cache
dotnet build Sample.Worker.csproj --configuration Release --no-restore
```

Worker 和基础示例 MachineClient 均精确引用 [0.1.0-preview.11]，无锁文件。核对 obj/project.assets.json 仅解析此包，无项目引用，缓存原包、输出和实载 DLL 分别对应清单中的原包及 lib/net10.0/Du.Identity.Client.dll。按同版 Worker README 通过受控入口实测。

接收工具从已核验的可信构建记录加载 DU_VERIFIED_WORKER_SHA256 和 DU_VERIFIED_SDK_SHA256，分别对应 Sample.Worker.dll 和 Du.Identity.Client.dll，传给 Web 入口。不得从待执行目录临时计算并自认可信。输出目录与套接字目录均须归接收方所有、权限为 0700，使用无符号链接的规范绝对路径。缺少记录或核对失败时停止。

完成来源核验和构建后、准备实例前，用 `dotnet "$WORKER" --verify-sdk "$EXPECTED_DLL_SHA256"` 离线核对来源。WORKER 指向本次构建的 Sample.Worker.dll 规范绝对路径，EXPECTED_DLL_SHA256 从独立确认的清单读取包内 lib/net10.0/Du.Identity.Client.dll 的 64 位小写 SHA-256。无需凭据或网络。仅输出 sdkSha256 与 verified，匹配退出 0，版本或摘要不符、读取失败退出 1，参数格式错误退出 2。失败时停止，复核清单、缓存和输出，禁止以诊断输出替换预期值。
