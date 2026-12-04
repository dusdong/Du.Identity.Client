namespace Du.Identity.Client.Desktop;

/// <summary>调用端在会话协调器的存储边界外绑定独占存储、安装代次和配置。</summary>
public interface IDesktopSessionStorage
{
    Task<DesktopSessionCredential?> ReadAsync(CancellationToken token);

    /// <summary>只有确认目标不存在时才返回 null。读取失败须保留错误并让协调器停止删除。</summary>
    Task<DesktopSessionCredential?> ReadForSignOutAsync(CancellationToken token) => ReadAsync(token);
    Task PrepareLoginAsync(CancellationToken token);
    Task WriteAsync(DesktopSessionCredential value, CancellationToken token);
    Task DeleteAsync(CancellationToken token);
    Task RequireReauthenticationAsync(CancellationToken token);
}

/// <summary>只持久化恢复所需字段。实现负责验证绑定并保护刷新凭据。</summary>
public sealed class DesktopSessionCredential
{
    public required string Subject { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTimeOffset AbsoluteExpiry { get; init; }
    public override string ToString() => nameof(DesktopSessionCredential);
}

/// <summary>返回已经应用调用端准入规则的结果。</summary>
public interface IDesktopSessionProtocol
{
    Task<DesktopIdentityTokens> LoginAsync(CancellationToken token);

    /// <summary>兑换已确认后发生取消时，抛出 REAUTHENTICATION_REQUIRED，使旧凭据失效。</summary>
    Task<DesktopIdentityTokens> RefreshAsync(string refreshToken, string subject, CancellationToken token);

    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken token);
    Task LogoutAsync(CancellationToken token);
}

public enum DesktopRefreshRevocation
{
    NoCredential,
    Accepted,
    Unconfirmed,
}

public sealed record DesktopSignOutResult(bool LocalRemovalConfirmed, DesktopRefreshRevocation RefreshRevocation,
    bool BrowserLogoutConfirmed)
{
    public bool LocalTargetKnown { get; init; } = true;
    public string? LocalFailureCode { get; init; }
}

public class DesktopSessionException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
