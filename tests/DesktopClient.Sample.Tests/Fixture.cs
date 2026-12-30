using Du.Identity.Client.Desktop;

internal sealed class Fixture : IDesktopSessionProtocol
{
    internal static DesktopOidcOptions Options => new()
    {
        Issuer = "https://identity.example/",
        ClientId = "sample-fixture",
        Scope = "openid offline_access",
        AuthorizeEndpoint = "https://identity.example/connect/authorize",
        TokenEndpoint = "https://identity.example/connect/token",
        RevocationEndpoint = "https://identity.example/connect/revocation",
        EndSessionEndpoint = "https://identity.example/connect/logout",
        RedirectUri = "http://127.0.0.1:18753/identity/callback",
        PostLogoutRedirectUri = "http://127.0.0.1:18753/identity/logout",
    };

    internal static readonly Guid Installation = new("572ec77a-bf66-4827-ac89-361e6cb69db0");
    internal static readonly DesktopBinding Binding = new(Installation,
        new Guid("e09df710-5db6-4cfe-83db-0e99a533f4fc"), new string('a', 64), new string('b', 64));
    internal Func<CancellationToken, Task<DesktopIdentityTokens>>? Login;
    internal Func<string, string, CancellationToken, Task<DesktopIdentityTokens>>? Refresh;
    internal bool RemoteFailure;
    internal int Exchanges;

    public Task<DesktopIdentityTokens> LoginAsync(CancellationToken token) =>
        Login?.Invoke(token) ?? Task.FromResult(Tokens());
    public Task<DesktopIdentityTokens> RefreshAsync(string refresh, string subject, CancellationToken token)
    {
        Interlocked.Increment(ref Exchanges);
        return Refresh?.Invoke(refresh, subject, token) ??
            Task.FromResult(Tokens(refresh: refresh == "fixture-r1" ? "fixture-r2" : "fixture-r3", subject: subject));
    }

    internal string? Revoked;
    internal bool RevocationFailure;
    public Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Revoked = refreshToken;
        return RevocationFailure ? Task.FromException(new HttpRequestException()) : Task.CompletedTask;
    }

    public Task LogoutAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return RemoteFailure ? Task.FromException(new DesktopSessionException("FIXTURE_REMOTE_UNCONFIRMED")) : Task.CompletedTask;
    }

    internal static DesktopIdentityTokens Tokens(string refresh = "fixture-r1", string subject = "fixture-user",
        DateTimeOffset? expires = null) => new()
    {
        Subject = subject, AccessToken = "fixture-access", RefreshToken = refresh,
        ExpiresAt = expires ?? DateTimeOffset.UtcNow.AddMinutes(5),
    };
}
