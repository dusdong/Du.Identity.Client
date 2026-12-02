namespace Du.Identity.Client;

/// <summary>单次令牌请求的访问令牌及可选的有效期秒数。</summary>
public sealed class MachineTokenResponse
{
    internal MachineTokenResponse(string value, int? expiresInSeconds)
    {
        Value = value;
        ExpiresInSeconds = expiresInSeconds;
    }

    public string Value { get; }
    public int? ExpiresInSeconds { get; }
}
