# Du.Identity.Client 0.1.0-preview.10

仅供获准 Barn macos-clean 独立示例项目在 macOS ARM64 Development 内部试用。目标 net10.0，无额外 NuGet 依赖，MIT 见包内 LICENSE。相对 .9 新增 Sample.Worker 与报表接入说明，机器 SDK API、配置与存储不变。

向 Workspace 维护者经获准目录取得本版清单、原包、同版 samples/Sample.Worker 和 NuGet.Config。先独立确认清单摘要，再逐件比对 SHA-256、来源提交与许可。仅使用清单指定的本地 feed。缺件、错版、撤销或未授权时停止，不得转发。

使用 .NET SDK 10.0.405，在样例项目目录执行。将 CONFIG 设为上述配置绝对路径，NUGET_PACKAGES 设为本版新空目录。

```sh
dotnet restore Sample.Worker.csproj --configfile "$CONFIG" --no-http-cache
dotnet build Sample.Worker.csproj --configuration Release --no-restore
```

Worker 和基础示例 MachineClient 均精确引用 [0.1.0-preview.10]，无锁文件。核对 obj/project.assets.json 仅解析此包，无项目引用，缓存原包、输出和实载 DLL 分别对应清单中的原包及 lib/net10.0/Du.Identity.Client.dll。按同版 Worker README 通过受控入口实测。

接收工具从已核验的可信构建记录加载 DU_VERIFIED_WORKER_SHA256 和 DU_VERIFIED_SDK_SHA256，分别对应 Sample.Worker.dll 和 Du.Identity.Client.dll，传给 Web 入口。不得从待执行目录临时计算并自认可信。输出目录与套接字目录均须归接收方所有、权限为 0700，使用无符号链接的规范绝对路径。缺少记录或核对失败时停止。
