# Spec Delta

## ADDED Requirements

### Requirement: 报表 Worker 必须将身份请求限定到本次授权的实例

在 macOS ARM64 Development 的报表验证中，Worker MUST 仅从独立继承的只读匿名管道读取本次公开叶 DER，核对父进程独立提供的预期 SHA-256。发现、Basic 和 PostBody 兑换 MUST 每次新建回环连接，在发送首个 HTTP 字节前核验固定目标、证书链、localhost 名称、期限、服务端用途及精确叶。禁止代理、重定向、TLS 恢复、系统信任写入和默认链回退。

#### Scenario: 原 Worker 读取报表

- **WHEN** 父进程按原四参数启动，stdin 为 64 字节小写十六进制凭据后立即 EOF，独立叶通道有效
- **THEN** 使用固定的 `https://localhost:7443/` 发现并按所选方式兑换，仅在兑换成功后经原私有 Unix 套接字读取并核对报表

#### Scenario: 通道、摘要或凭据不符

- **WHEN** 缺少公开叶、描述符无效、混入订单标记、摘要格式或内容不符、输入非单张自签非 CA 服务端叶，或凭据长度、字符、结束位置不符
- **THEN** 非零退出，不发起发现、兑换或资源访问，不从其他来源补取信任锚

#### Scenario: 证书或连接改变

- **WHEN** 连接目标错误、证书校验不通过，或发现后替换成同钥异叶或异钥证书
- **THEN** 错误对端收不到 HTTP 字节，Worker 非零退出，不再访问资源

#### Scenario: 仅核对 SDK

- **WHEN** 使用 `--verify-sdk` 核对来源
- **THEN** 不需要叶、凭据或网络，仅在实载版本和独立预期摘要均匹配时通过
