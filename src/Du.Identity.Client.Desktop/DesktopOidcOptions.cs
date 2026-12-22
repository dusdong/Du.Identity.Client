using System.Text.RegularExpressions;

namespace Du.Identity.Client.Desktop;

public sealed class DesktopOidcOptions
{
    public required string Issuer { get; init; }
    public required string ClientId { get; init; }
    public required string Scope { get; init; }
    public required string AuthorizeEndpoint { get; init; }
    public required string TokenEndpoint { get; init; }
    public required string RevocationEndpoint { get; init; }
    public required string EndSessionEndpoint { get; init; }
    public required string RedirectUri { get; init; }
    public required string PostLogoutRedirectUri { get; init; }
    public TimeSpan BrowserTimeout { get; init; } = TimeSpan.FromMinutes(2);

    internal void Validate()
    {
        if (!Uri.TryCreate(Issuer, UriKind.Absolute, out var issuer) || !IsCleanHttps(issuer) ||
            issuer.AbsolutePath != "/" || Issuer != issuer.AbsoluteUri ||
            string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(Scope) ||
            BrowserTimeout <= TimeSpan.Zero || BrowserTimeout > TimeSpan.FromMinutes(5) ||
            !IsEndpoint(AuthorizeEndpoint, issuer) || !IsEndpoint(TokenEndpoint, issuer) ||
            !IsEndpoint(RevocationEndpoint, issuer) || !IsEndpoint(EndSessionEndpoint, issuer) ||
            RevocationEndpoint == AuthorizeEndpoint || RevocationEndpoint == TokenEndpoint ||
            RevocationEndpoint == EndSessionEndpoint)
            throw new DesktopOidcException("DESKTOP_IDENTITY_CONFIGURATION_INVALID");

        var login = ParseCallback(RedirectUri);
        var logout = ParseCallback(PostLogoutRedirectUri);
        if (login.Authority != logout.Authority || login.AbsolutePath == logout.AbsolutePath)
            throw new DesktopOidcException("DESKTOP_IDENTITY_CALLBACK_INVALID");
    }

    private static bool IsEndpoint(string value, Uri issuer) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && IsCleanHttps(uri) &&
        value == uri.AbsoluteUri && uri.Authority == issuer.Authority && uri.AbsolutePath != "/";

    internal static bool IsCleanHttps(Uri uri) =>
        uri.Scheme == "https" && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0;

    internal static Uri ParseCallback(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != "http" || uri.Host != "127.0.0.1" ||
            uri.Port is < 1024 or > 65535 || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            uri.AbsolutePath == "/" || value != uri.AbsoluteUri ||
            !Regex.IsMatch(uri.AbsolutePath, "^/[A-Za-z0-9/-]{1,100}$"))
            throw new DesktopOidcException("DESKTOP_IDENTITY_CALLBACK_INVALID");
        return uri;
    }
}

public sealed class DesktopOidcException(string code) : DesktopSessionException(code);
