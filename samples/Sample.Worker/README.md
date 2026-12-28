# Sample.Worker 0.1.0-preview.13

本版仅在提供方做报表样例离线回归。使用 .NET SDK 10.0.405，唯一包为 Du.Identity.Client [0.1.0-preview.13]，MIT 见包内 LICENSE。沿用包内 README 的单包本地源与空缓存步骤，在此目录将项目名替换为 Sample.Worker.csproj。该样例固定报表身份、权限与资源路径，不用于新项目订单接入。

完成来源核验和构建后、准备实例前，用 `dotnet "$WORKER" --verify-sdk "$EXPECTED_DLL_SHA256"` 离线核对来源。WORKER 指向本次构建的 Sample.Worker.dll 规范绝对路径，EXPECTED_DLL_SHA256 从独立确认的清单读取包内 lib/net10.0/Du.Identity.Client.dll 的 64 位小写 SHA-256。无需凭据或网络。仅输出 sdkSha256 与 verified，匹配退出 0，版本或摘要不符、读取失败退出 1，参数格式错误退出 2。失败时停止，复核清单、缓存和输出，禁止以诊断输出替换预期值。

如需回放历史试用，先重新核实原授权，分别取 [.10](https://github.com/dusdong/Du.Identity.Client/tree/94c67df6e24b8e1560005d7ed2d03c1be8b9fa96/samples/Sample.Worker) 或 [.11](https://github.com/dusdong/Du.Identity.Client/tree/45e239ac312e739d61d4e51d3a70979152e1795b/samples/Sample.Worker) 的原包、同版代码和说明。当前检出不替代历史 Worker，不承诺本版的报表试用或跨版回退。
