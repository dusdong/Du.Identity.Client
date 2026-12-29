# Sample.Worker 0.1.0-preview.14

本版用于单独获准的 macOS ARM64 Development 报表验证，支持真实发现、兑换和读取报表。使用 .NET SDK 10.0.405，唯一包为 Du.Identity.Client [0.1.0-preview.14]，MIT 见包内 LICENSE。沿用包内 README 的单包本地源与空缓存步骤，在此目录将项目名替换为 Sample.Worker.csproj。该样例固定报表身份、权限与资源路径，不用于新项目订单接入。

完成来源核验和构建后、准备实例前，用 `dotnet "$WORKER" --verify-sdk "$EXPECTED_DLL_SHA256"` 离线核对来源。WORKER 指向本次构建的 Sample.Worker.dll 规范绝对路径，EXPECTED_DLL_SHA256 从独立确认的清单读取包内 lib/net10.0/Du.Identity.Client.dll 的 64 位小写 SHA-256。无需凭据或网络。仅输出 sdkSha256 与 verified，匹配退出 0，版本或摘要不符、读取失败退出 1，参数格式错误退出 2。失败时停止，复核清单、缓存和输出，禁止以诊断输出替换预期值。

如需回放历史试用，先重新核实原授权，分别取 [.10](https://github.com/dusdong/Du.Identity.Client/tree/94c67df6e24b8e1560005d7ed2d03c1be8b9fa96/samples/Sample.Worker) 或 [.11](https://github.com/dusdong/Du.Identity.Client/tree/45e239ac312e739d61d4e51d3a70979152e1795b/samples/Sample.Worker) 的原包、同版代码和说明。当前检出不替代历史 Worker，不继承历史授权和跨版回退结论。

## 受控报表入口

由受控父进程核对安装、报表实例、本人批准和有效期，独立核实预期摘要。每次启动一个新进程，调用格式为 `Sample.Worker.dll <basic|post-body> <sample-reports-reader|sample-reports-control> <reports.read|reports.other> <socket>`。末项为属主私有目录中的 Unix 套接字绝对路径。仅在另获准的合成报表环境运行。

- 父进程先通过独立继承的只读匿名管道传入一张公开叶 DER，最长 16 KiB，写完关闭写端。`DU_REPORT_LEAF_FD` 是十进制读端编号，至少为 3。`DU_REPORT_LEAF_SHA256` 是已批准记录中的 64 位小写十六进制 SHA-256。不得混入订单标记、从网络取叶或用收到的内容替换预期摘要。
- stdin 单独使用匿名管道，只写 64 字节小写十六进制单次凭据，随即 EOF，无换行。不通过参数、环境或文件传递凭据。无需手动提供 Token。
- 发现和所选方式的兑换仅连接 `https://localhost:7443/` 的 IPv4 回环。每次用指定 RSA/SHA-256 自签非 CA 服务端叶验证标准 TLS、localhost SAN、有效期和完整 DER。不写系统信任，不使用代理、跳转或会话恢复。报表仍只走私有套接字。
- 兑换和报表均为 200 且内容核对通过才退出 0。其余业务结果退出 1，按原实例核实授权、输入和清理，不改用其他认证方式。禁止记录凭据、令牌或响应原文。
