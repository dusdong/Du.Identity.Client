using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Cryptography;
using Duende.IdentityModel.Client;
using Duende.IdentityModel.OidcClient;
using Duende.IdentityModel.OidcClient.Results;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;

namespace Du.Identity.Client.Desktop;

public sealed class DesktopIdentityTokens
{
    public required string Subject { get; init; }
    public required string AccessToken { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public override string ToString() => nameof(DesktopIdentityTokens);
}

public sealed class DesktopOidcClient : IDisposable
{
    private readonly DesktopOidcOptions _identity;
    private readonly IDesktopBrowser _browser;
    private readonly HttpClient _http;
    private readonly DesktopIdentityLog _log;

    // 客户端接管 transport 的释放。自定义传输须执行证书链、主机名校验并禁用重定向与 Cookie。
    public DesktopOidcClient(DesktopOidcOptions identity, IDesktopBrowser browser, HttpMessageHandler? transport = null,
        Action<string>? log = null)
    {
        identity.Validate();
        _identity = identity;
        _browser = browser;
        _log = new DesktopIdentityLog(log);
        _http = new HttpClient(new OriginHandler(identity.Issuer)
        {
            InnerHandler = transport ?? new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }
        })
        { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 131072 };
    }

    private Task<DiscoveryDocumentResponse> DiscoverAsync(CancellationToken token) =>
        _http.GetDiscoveryDocumentAsync(new DiscoveryDocumentRequest
        {
            Address = _identity.Issuer,
            Policy = new DiscoveryPolicy { RequireHttps = true, ValidateIssuerName = true, ValidateEndpoints = true }
        }, token);

    private async Task<OidcClient> ClientAsync(CancellationToken token)
    {
        var discovery = await DiscoverAsync(token);
        if (discovery.IsError || discovery.Issuer != _identity.Issuer ||
            discovery.AuthorizeEndpoint != _identity.AuthorizeEndpoint ||
            discovery.TokenEndpoint != _identity.TokenEndpoint ||
            discovery.RevocationEndpoint != _identity.RevocationEndpoint ||
            discovery.EndSessionEndpoint != _identity.EndSessionEndpoint || discovery.KeySet?.Keys.Count is null or 0)
            throw new DesktopOidcException("DESKTOP_IDENTITY_DISCOVERY_REJECTED");
        return new OidcClient(new OidcClientOptions
        {
            Authority = _identity.Issuer, ClientId = _identity.ClientId, Scope = _identity.Scope,
            RedirectUri = _identity.RedirectUri, PostLogoutRedirectUri = _identity.PostLogoutRedirectUri,
            LoadProfile = false, FilterClaims = false, DisablePushedAuthorization = true,
            RefreshDiscoveryDocumentForLogin = false, RefreshDiscoveryOnSignatureFailure = false,
            ClockSkew = TimeSpan.FromSeconds(30),
            HttpClientFactory = _ => _http, LoggerFactory = _log,
            IdentityTokenValidator = new SignedIdentityTokenValidator(),
            Policy = new Policy { RequireIdentityTokenSignature = true, ValidateTokenIssuerName = true, ValidSignatureAlgorithms = ["RS256"] },
            ProviderInformation = new ProviderInformation
            {
                IssuerName = discovery.Issuer, AuthorizeEndpoint = discovery.AuthorizeEndpoint,
                TokenEndpoint = discovery.TokenEndpoint, EndSessionEndpoint = discovery.EndSessionEndpoint,
                KeySet = discovery.KeySet
            }
        });
    }

    public async Task<DesktopIdentityTokens> LoginAsync(CancellationToken token)
    {
        try
        {
            var client = await ClientAsync(token);
            var nonce = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
            var state = await client.PrepareLoginAsync(new Parameters { { "nonce", nonce }, { "prompt", "login" } }, token);
            if (state.IsError || state.RedirectUri != _identity.RedirectUri) throw new DesktopOidcException("DESKTOP_IDENTITY_LOGIN_REJECTED");
            var start = new Uri(state.StartUrl);
            var parameters = QueryHelpers.ParseQuery(start.Query);
            if (start.GetLeftPart(UriPartial.Path) != _identity.AuthorizeEndpoint ||
                parameters["code_challenge_method"] != "S256" || parameters["nonce"] != nonce)
                throw new DesktopOidcException("DESKTOP_IDENTITY_LOGIN_REJECTED");
            var callback = await _browser.InvokeAsync(start, new Uri(_identity.RedirectUri), state.State,
                _identity.BrowserTimeout, token);
            if (!IsExactCallback(callback, _identity.RedirectUri, out _))
                throw new DesktopOidcException("DESKTOP_IDENTITY_CALLBACK_REJECTED");
            var result = await client.ProcessResponseAsync(callback, state, cancellationToken: token);
            token.ThrowIfCancellationRequested();
            if (result.IsError || result.IdentityToken is not { Length: > 0 } || result.User.FindFirst("nonce")?.Value != nonce ||
                result.User.FindFirst("iss")?.Value != _identity.Issuer || result.User.FindAll("sub").Count() != 1 ||
                !string.Equals(result.TokenResponse?.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase))
                throw new DesktopOidcException("DESKTOP_IDENTITY_LOGIN_REJECTED");
            var subject = result.User.FindFirst("sub")!.Value;
            return Validate(subject, result.AccessToken, result.RefreshToken, result.AccessTokenExpiration);
        }
        catch (OperationCanceledException) { throw; }
        catch (DesktopOidcException) { throw; }
        catch { throw new DesktopOidcException("DESKTOP_IDENTITY_LOGIN_FAILED"); }
    }

    public async Task<DesktopIdentityTokens> RefreshAsync(string refreshToken, string subject, CancellationToken token)
    {
        try
        {
            var client = await ClientAsync(token);
            var result = await client.RefreshTokenAsync(refreshToken, cancellationToken: token);
            if (result.IsError) throw new DesktopOidcException("DESKTOP_IDENTITY_REFRESH_REJECTED");
            try
            {
                token.ThrowIfCancellationRequested();
                if (!string.IsNullOrEmpty(result.IdentityToken))
                {
                    // 标准客户端已执行签名/Issuer/Audience 校验；本层继续约束同一 Subject。
                    var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.IdentityToken);
                    if (jwt.Subject != subject || jwt.Issuer != _identity.Issuer) throw new DesktopOidcException("DESKTOP_IDENTITY_SUBJECT_CHANGED");
                }
                return Validate(subject, result.AccessToken, result.RefreshToken ?? refreshToken, result.AccessTokenExpiration);
            }
            catch (OperationCanceledException)
            {
                // 令牌端点已确认兑换；取消后不能把原刷新凭据当作仍可使用。
                throw new DesktopOidcException("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED");
            }
        }
        catch (OperationCanceledException) { throw; }
        catch (DesktopOidcException) { throw; }
        catch { throw new DesktopOidcException("DESKTOP_IDENTITY_REFRESH_FAILED"); }
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken token)
    {
        if (string.IsNullOrEmpty(refreshToken) || refreshToken.Length > 32768)
            throw new DesktopOidcException("DESKTOP_IDENTITY_REVOCATION_UNCONFIRMED");

        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(30));
            var discovery = await DiscoverAsync(deadline.Token);
            if (discovery.IsError || discovery.Issuer != _identity.Issuer ||
                discovery.RevocationEndpoint != _identity.RevocationEndpoint)
                throw new DesktopOidcException("DESKTOP_IDENTITY_REVOCATION_UNCONFIRMED");

            using var request = new HttpRequestMessage(HttpMethod.Post, _identity.RevocationEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = _identity.ClientId,
                    ["token"] = refreshToken,
                    ["token_type_hint"] = "refresh_token",
                })
            };
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (response.StatusCode != HttpStatusCode.OK)
                throw new DesktopOidcException("DESKTOP_IDENTITY_REVOCATION_UNCONFIRMED");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is not DesktopOidcException)
        {
            // 只传播固定错误码，避免外部响应或传输异常把表单内容带入诊断。
            throw new DesktopOidcException("DESKTOP_IDENTITY_REVOCATION_UNCONFIRMED");
        }
    }

    public async Task LogoutAsync(CancellationToken token)
    {
        try
        {
            var state = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
            var url = QueryHelpers.AddQueryString(_identity.EndSessionEndpoint, new Dictionary<string, string?>
            { ["client_id"] = _identity.ClientId, ["post_logout_redirect_uri"] = _identity.PostLogoutRedirectUri, ["state"] = state });
            var response = await _browser.InvokeAsync(new Uri(url), new Uri(_identity.PostLogoutRedirectUri), state,
                _identity.BrowserTimeout, token);
            if (!IsExactCallback(response, _identity.PostLogoutRedirectUri, out var uri))
                throw new DesktopOidcException("DESKTOP_IDENTITY_LOGOUT_UNCONFIRMED");
            var query = QueryHelpers.ParseQuery(uri!.Query);
            if (query["state"] != state || query.ContainsKey("error"))
                throw new DesktopOidcException("DESKTOP_IDENTITY_LOGOUT_UNCONFIRMED");
        }
        catch (OperationCanceledException) { throw; }
        catch { throw new DesktopOidcException("DESKTOP_IDENTITY_LOGOUT_UNCONFIRMED"); }
    }

    private static bool IsExactCallback(string response, string callback, out Uri? uri) =>
        Uri.TryCreate(response, UriKind.Absolute, out uri) && uri.Fragment.Length == 0 &&
        response.StartsWith(callback + "?", StringComparison.Ordinal) && !response.Contains('#');

    private static DesktopIdentityTokens Validate(string subject, string access, string refresh, DateTimeOffset expires)
    {
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 200 || string.IsNullOrEmpty(access) || access.Length > 32768 ||
            string.IsNullOrEmpty(refresh) || refresh.Length > 32768 || expires <= DateTimeOffset.UtcNow || expires > DateTimeOffset.UtcNow.AddHours(24))
            throw new DesktopOidcException("DESKTOP_IDENTITY_TOKEN_RESPONSE_INVALID");
        return new() { Subject = subject, AccessToken = access, RefreshToken = refresh, ExpiresAt = expires };
    }
    public void Dispose() => _http.Dispose();
    private sealed class OriginHandler(string issuer) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var origin = new Uri(issuer);
            if (request.RequestUri is not { } uri || !DesktopOidcOptions.IsCleanHttps(uri) || uri.Authority != origin.Authority)
                throw new DesktopOidcException("DESKTOP_IDENTITY_DESTINATION_REJECTED");
            return base.SendAsync(request, cancellationToken);
        }
    }
    private sealed class SignedIdentityTokenValidator : IIdentityTokenValidator
    {
        public Task<IdentityTokenValidationResult> ValidateAsync(string identityToken, OidcClientOptions options, CancellationToken cancellationToken = default)
        {
            try
            {
                // 这是本地同步校验。让调用方在读完兑换结果后按登录或刷新处理取消。
                var keys = options.ProviderInformation.KeySet.Keys.Where(k => k.Kty == "RSA" && (k.Use is null or "sig") && (k.Alg is null or "RS256"))
                    .Select(k => (SecurityKey)new RsaSecurityKey(new RSAParameters
                    { Modulus = Base64UrlEncoder.DecodeBytes(k.N), Exponent = Base64UrlEncoder.DecodeBytes(k.E) }) { KeyId = k.Kid });
                var handler = new JwtSecurityTokenHandler { MapInboundClaims = false, MaximumTokenSizeInBytes = 32768 };
                var user = handler.ValidateToken(identityToken, new TokenValidationParameters
                {
                    ValidIssuer = options.Authority, ValidateIssuer = true, ValidAudience = options.ClientId, ValidateAudience = true,
                    ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true, ValidateIssuerSigningKey = true,
                    IssuerSigningKeys = keys, ValidAlgorithms = ["RS256"], ClockSkew = TimeSpan.FromSeconds(30),
                }, out var validated);
                var jwt = (JwtSecurityToken)validated;
                if (jwt.Audiences.Count() != 1 || user.FindFirst("azp") is { } azp && azp.Value != options.ClientId)
                    return Task.FromResult(new IdentityTokenValidationResult { Error = "DESKTOP_IDENTITY_TOKEN_REJECTED" });
                return Task.FromResult(new IdentityTokenValidationResult { User = user, SignatureAlgorithm = jwt.Header.Alg });
            }
            catch { return Task.FromResult(new IdentityTokenValidationResult { Error = "DESKTOP_IDENTITY_TOKEN_REJECTED" }); }
        }
    }
}
