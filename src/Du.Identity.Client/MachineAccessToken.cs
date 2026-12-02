namespace Du.Identity.Client;

/// <summary>机器令牌及其绝对到期时间。</summary>
public sealed class MachineAccessToken(string value, DateTimeOffset expiresAt)
{
    public string Value { get; } = value;
    public DateTimeOffset ExpiresAt { get; } = expiresAt;
}
