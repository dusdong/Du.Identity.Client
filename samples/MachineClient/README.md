# MachineClient 0.1.0-preview.14

这是 Du.Identity.Client [0.1.0-preview.14] 的独立安装样例。使用 .NET SDK 10.0.405，目标 net10.0，无其他包或锁文件，MIT 见原包 LICENSE。按同版原包 README 核对来源、样例和配置，用单包本地源、空缓存还原并构建。无参数运行应提示用法并退出 2，无需凭据或网络。

Program.cs 演示默认 Basic 和可选的 `--post-body`。样例只取令牌，不校验项目声明或访问资源。不要把项目凭据放入样例环境。本版仅验证安装。报表实测使用同批获准的 Sample.Worker 和受控入口，禁止把报表凭据交给 MachineClient。缺少独立授权、摘要或来源不符时停止。
