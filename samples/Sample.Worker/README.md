# Sample.Worker 0.1.0-preview.10

仅供获准 Barn macos-clean 独立示例项目在 macOS ARM64 Development 试用。使用 .NET SDK 10.0.405，唯一包为 Du.Identity.Client [0.1.0-preview.10]，MIT 见包内 LICENSE。按包内 README 校验清单、隔离还原与构建。首次增加报表调用，无 SDK API 或状态迁移。

先由操作者按同批 Web 和 API 说明完成实例准备、系统信任、登记核对并启动服务。SOCKET 为当前用户独占的 0700 短目录中由该 API 创建的绝对套接字路径，WORKER 为已核对的 bin/Release/net10.0/Sample.Worker.dll 绝对路径。

接收工具从已核验的可信构建记录加载 DU_VERIFIED_WORKER_SHA256 和 DU_VERIFIED_SDK_SHA256，分别对应 Sample.Worker.dll 和 Du.Identity.Client.dll，传给 Web 入口。不得从待执行目录临时计算并自认可信。输出目录与套接字目录均须归接收方所有、权限为 0700，使用无符号链接的规范绝对路径。缺少记录或核对失败时停止。在 Web 入口目录执行。

```sh
python3 independent-web.py run-worker "$INSTANCE" --worker "$WORKER" --socket "$SOCKET" --mode basic --case read
python3 independent-web.py run-worker "$INSTANCE" --worker "$WORKER" --socket "$SOCKET" --mode post-body --case read
```

工具调用 `dotnet Sample.Worker.dll <basic|post-body> <clientId> <scope> <socket>`，通过匿名管道写入 64 位小写十六进制凭据后关闭。不要手输、落盘或用环境变量传密。Worker 校验 https://localhost:7443/ 的发现和 connect/token 地址后按指定方式兑换，只经本地套接字 GET /reports/summary。

逐次核对 JSON 的 mode、pid、sdkSha256 与 Host 兑换事件。只有 tokenStatus 和 resourceStatus 均为 200、报表仅含 period 为 2026-01 和 total 为 42、reportVerified 为 true 时退出 0。basic 下改用 control 应为 200 和 403。wrong-secret、wrong-scope 在兑换阶段拒绝，resourceStatus 为 null。发现或 TLS 失败时先排查系统信任和固定地址，不跳过校验。资源 401 排查令牌有效性，403 核对权限和业务准入。401 和 403 仅空体时 error 为 null，收到任何正文均报 resource_failed，须按异常处理。拒绝均非零退出。

保留本版原件、配置与完整输出。后继试用保持同一实例、登记、Web 和 API，切换整套 Worker 输出，回退时再切回本版并复验。撤销或摘要不符时停止使用。向 Workspace 维护者反馈版本、清单摘要、复现步骤、安全分类和影响范围，SDK 问题由 Client 跟进。禁止附带请求、凭据、令牌和环境值。
