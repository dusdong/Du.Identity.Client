# 机器与桌面 SDK 内部候选

2026-12-12，仅限 Client 向同机获准的 Workspace 验收端交接。向 Client 维护者索取权限及受限目录，拒绝外发、发布、重新打包替换或直接用于产品。独立接收、真实 Host、平台兼容、推荐和采用均待验。

- 构建与 nuspec 提交 `563e9c41d25878720e2c0994e17c23e1cd365800`，.NET SDK 10.0.405，Release，net10.0，两个 SDK 均为 MIT，包内含 LICENSE。
- 样例提交 `b157d0dbf9ff82373cb0ffd3ab8edb0daefa327f`，用 `git archive b157d0dbf9ff82373cb0ffd3ab8edb0daefa327f samples` 导出 samples.tar。桌面锁绑定冻结原件，使用此样例提交。
- 机器 Du.Identity.Client 0.1.0-preview.9 无额外包依赖，使用 samples/MachineClient。桌面 Du.Identity.Client.Desktop 0.1.0-preview.5 使用 samples/DesktopClient，需要 Microsoft.AspNetCore.App 10。直接依赖 Duende.IdentityModel.OidcClient 7.1.0 和 System.IdentityModel.Tokens.Jwt 8.22.0。完整桌面解析图及内容摘要见 samples/DesktopClient/packages.lock.json。

| 文件 | 字节 | SHA-256 |
| --- | ---: | --- |
| `feed/Du.Identity.Client.0.1.0-preview.9.nupkg` | 33711 | `1178240fcfebd31e700498656ce0d5015b7dddf231a234d75e6a470456f0ac63` |
| `feed/Du.Identity.Client.Desktop.0.1.0-preview.5.nupkg` | 64689 | `3b87cfeb9593724db5b2f07ff77803e08e163046cd7acaf36358ab307ddfc75d` |
| `samples.tar` | 71680 | `125ff397ca5fd7d2e637899d1b23cb885dd640b4620a7cec211abc902910c232` |
| `NuGet.Config` | 574 | `7f04548facb2b4df512cc68069663ec4088c575fc5a0658a75189e3afbb181b6` |

在受限目录执行 `shasum -a 256 feed/*.nupkg samples.tar NuGet.Config`，与 Client 提交内的清单逐项核对。先核对再解包。在仓外空目录使用 `tar xf "$RECEIVE/samples.tar"`，其中 RECEIVE 是受限目录绝对路径。设置 CONFIG 为该目录中的 NuGet.Config 绝对路径，NUGET_PACKAGES 为新建的空缓存，并隔离 HTTP 缓存。按各包 README.md 在样例项目目录还原与构建。两个 SDK ID 精确映射至 feed，Duende.*、Microsoft.* 和 System.* 从 NuGet.org 取得。缺授权、依赖、来源或摘要不符时停止，记录差异。

撤回时由 Client 维护者停止交接，收回目录访问权限并通知本机验收端停用。验收端核对并清除自己创建的副本、临时导出与缓存，交回清理结果。Client 确认回执后按授权清理交接目录，保留摘要、原因和证据。历史原件与原采用不变。
