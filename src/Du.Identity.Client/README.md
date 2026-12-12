# Du.Identity.Client 0.1.0-preview.9

内部验证候选，目标 net10.0，MIT（见包内 LICENSE）。OAuth 2.0 机器客户端，支持 Basic、按 scope 缓存及逐次 PostBody 取令牌。无额外 NuGet 依赖。

仅限本机获准的 Workspace 验收端。向 Client 维护者取得受限目录中的交接清单 MANIFEST.md、原包和 samples.tar。按独立确认的清单核对 SHA-256、构建提交和样例提交，在空目录解开样例归档。使用该样例提交的 samples/MachineClient/MachineClient.csproj，精确引用 [0.1.0-preview.9]。缺授权、清单或摘要不符时停止，禁止转发。

用 .NET SDK 10.0.405，在样例项目目录执行。将 NUGET_PACKAGES 指向新空目录，CONFIG 指向交接的 NuGet.Config 绝对路径。它仅从同目录 feed 取得 Du.Identity.Client，公开依赖从 NuGet.org 取得。

```sh
dotnet restore MachineClient.csproj --configfile "$CONFIG" --no-http-cache
dotnet build MachineClient.csproj --configuration Release --no-restore
```

核对 obj/project.assets.json 与缓存原包，确认编译、运行及输出中的 Du.Identity.Client.dll 来自上述原包的 lib/net10.0。仅验证安装和构建，真实服务联调须另行授权。
