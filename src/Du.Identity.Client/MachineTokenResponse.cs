namespace Du.Identity.Client;

/// <summary>单次令牌请求的访问令牌及响应元数据。</summary>
public sealed class MachineTokenResponse
{
    internal MachineTokenResponse(string value, int? expiresInSeconds, string? tokenType, string? scope, bool hasRefreshToken)
    {
        Value = value;
        ExpiresInSeconds = expiresInSeconds;
        TokenType = tokenType;
        Scope = scope;
        HasRefreshToken = hasRefreshToken;
    }

    public string Value { get; }
    public int? ExpiresInSeconds { get; }

    /// <summary>原始 token_type 字符串，缺失时为空。</summary>
    public string? TokenType { get; }

    /// <summary>原始 scope 字符串，缺失时为空。</summary>
    public string? Scope { get; }

    /// <summary>是否存在 refresh_token 字段，包括值为空或 null 的情况。</summary>
    public bool HasRefreshToken { get; }
}
