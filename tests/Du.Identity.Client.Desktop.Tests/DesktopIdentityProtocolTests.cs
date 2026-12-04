using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using Du.Identity.Client.Desktop;

namespace Du.Identity.Client.Desktop.Tests;

public sealed class DesktopIdentityProtocolTests
{
    [Fact]
    public async Task StandardClientPerformsPkceAndValidatesSignedUserBeforeReturningTokens()
    {
        using var fixture = new Fixture();
        var tokens = await fixture.Client.LoginAsync(CancellationToken.None);
        Assert.Equal("user-a", tokens.Subject); Assert.Equal("access-sentinel", tokens.AccessToken);
        Assert.Equal(1, fixture.Exchanges);
        Assert.DoesNotContain("sentinel", tokens.ToString());
        Assert.NotEmpty(fixture.Diagnostics);
        Assert.All(fixture.Diagnostics, message =>
        {
            Assert.StartsWith("DESKTOP_IDENTITY_PROTOCOL_EVENT ", message);
            Assert.DoesNotContain("sentinel", message);
            Assert.DoesNotContain("localhost", message);
        });
    }
    [Theory]
    [InlineData("state")]
    [InlineData("callback")]
    [InlineData("normalized-callback")]
    [InlineData("nonce")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("signature")]
    [InlineData("expired")]
    [InlineData("discovery-issuer")]
    [InlineData("external-jwks")]
    [InlineData("external-token")]
    public async Task InvalidProtocolResponsesFailClosed(string fault)
    {
        using var fixture = new Fixture { Fault = fault };
        var error = await Assert.ThrowsAsync<DesktopOidcException>(() => fixture.Client.LoginAsync(CancellationToken.None));
        Assert.StartsWith("DESKTOP_IDENTITY_", error.Code); Assert.DoesNotContain("sentinel", error.ToString());
        if (fault is "state" or "callback" or "normalized-callback" or "discovery-issuer" or "external-jwks" or "external-token") Assert.Equal(0, fixture.Exchanges);
    }
    [Fact]
    public async Task RefreshDoesNotReplayAndRejectsSubjectChange()
    {
        using var fixture = new Fixture(); await fixture.Client.LoginAsync(CancellationToken.None);
        fixture.Fault = "refresh-subject";
        await Assert.ThrowsAsync<DesktopOidcException>(() => fixture.Client.RefreshAsync("refresh-sentinel", "user-a", CancellationToken.None));
        Assert.Equal(2, fixture.Exchanges);
    }

    [Fact]
    public async Task CancellationAfterConfirmedRefreshRequiresReauthentication()
    {
        using var fixture = new Fixture();
        var loggedIn = await fixture.Client.LoginAsync(CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        fixture.OnRefreshResponse = cancellation.Cancel;

        var error = await Assert.ThrowsAsync<DesktopOidcException>(() =>
            fixture.Client.RefreshAsync(loggedIn.RefreshToken, loggedIn.Subject, cancellation.Token));

        Assert.Equal("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED", error.Code);
        Assert.Equal(2, fixture.Exchanges);
    }

    [Fact]
    public async Task InvalidGrantIsNotRetriedOrExposed()
    {
        using var fixture = new Fixture { Fault = "invalid-grant" };
        var error = await Assert.ThrowsAsync<DesktopOidcException>(() => fixture.Client.RefreshAsync("refresh-sentinel", "user-a", CancellationToken.None));
        Assert.Equal(1, fixture.Exchanges); Assert.DoesNotContain("private-provider-sentinel", error.ToString());
    }
    [Fact]
    public async Task LogoutSendsOnlyRegisteredIdentifiersAndCorrelation()
    {
        using var fixture = new Fixture();
        await fixture.Client.LogoutAsync(CancellationToken.None);
        Assert.Equal(0, fixture.Exchanges); Assert.DoesNotContain("token", fixture.LastStart!.Query);
        Assert.Equal("https://localhost:7443/connect/logout", fixture.LastStart.GetLeftPart(UriPartial.Path));
    }

    [Fact]
    public async Task RevocationPostsOnlyPublicClientAndRefreshTokenToExactDiscoveredEndpoint()
    {
        using var fixture = new Fixture();
        await fixture.Client.RevokeRefreshTokenAsync("refresh-sentinel", CancellationToken.None);
        Assert.Equal(1, fixture.Revocations);
        Assert.Equal(0, fixture.Exchanges);
        Assert.Null(fixture.LastStart);
    }

    [Theory]
    [InlineData("discovery-issuer")]
    [InlineData("revocation-missing")]
    [InlineData("revocation-external")]
    [InlineData("revocation-path")]
    [InlineData("revocation-http")]
    [InlineData("revocation-query")]
    [InlineData("revocation-redirect")]
    public async Task RevocationRejectsUntrustedDestinationOrRedirect(string fault)
    {
        using var fixture = new Fixture { Fault = fault };
        var error = await Assert.ThrowsAsync<DesktopOidcException>(() =>
            fixture.Client.RevokeRefreshTokenAsync("refresh-sentinel", CancellationToken.None));
        Assert.Equal("DESKTOP_IDENTITY_REVOCATION_UNCONFIRMED", error.Code);
        Assert.Equal(fault == "revocation-redirect" ? 1 : 0, fixture.Revocations);
        Assert.Equal(0, fixture.Exchanges);
        Assert.DoesNotContain("refresh-sentinel", error.ToString());
    }

    private sealed class Fixture : IDisposable
    {
        private readonly RSA _key = RSA.Create(2048);
        private readonly RSA _wrongKey = RSA.Create(2048);
        private readonly DesktopOidcOptions _options = new()
        {
            Issuer = "https://localhost:7443/",
            ClientId = "public-desktop-client",
            Scope = "openid profile offline_access",
            AuthorizeEndpoint = "https://localhost:7443/connect/authorize",
            TokenEndpoint = "https://localhost:7443/connect/token",
            RevocationEndpoint = "https://localhost:7443/connect/revocation",
            EndSessionEndpoint = "https://localhost:7443/connect/logout",
            RedirectUri = "http://127.0.0.1:18573/identity/callback",
            PostLogoutRedirectUri = "http://127.0.0.1:18573/identity/logout",
        };
        public string? Fault;
        public int Exchanges;
        public int Revocations;
        public Uri? LastStart;
        public Action? OnRefreshResponse;
        private string _nonce = "";
        private string _challenge = "";
        public DesktopOidcClient Client { get; }
        public List<string> Diagnostics { get; } = [];

        public Fixture() => Client = new(_options, new Browser(this), new Transport(this), Diagnostics.Add);

        private HttpResponseMessage Json(object value, HttpStatusCode status = HttpStatusCode.OK) => new(status)
        { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
        private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
        {
            Assert.Equal("localhost", request.RequestUri!.Host); Assert.Equal(7443, request.RequestUri.Port);
            if (request.RequestUri.AbsolutePath == "/.well-known/openid-configuration")
                return Json(new
                { issuer = Fault == "discovery-issuer" ? "https://wrong.invalid/" : _options.Issuer, authorization_endpoint = _options.Issuer + "connect/authorize",
                  token_endpoint = Fault == "external-token" ? "https://outside.invalid/token" : _options.Issuer + "connect/token",
                  revocation_endpoint = Fault switch
                  {
                      "revocation-external" => "https://wrong.invalid/connect/revocation",
                      "revocation-path" => _options.Issuer + "connect/other",
                      "revocation-http" => "http://localhost:7443/connect/revocation",
                      "revocation-query" => _options.RevocationEndpoint + "?extra=true",
                      "revocation-missing" => null,
                      _ => _options.RevocationEndpoint,
                  },
                  end_session_endpoint = _options.Issuer + "connect/logout",
                  jwks_uri = Fault == "external-jwks" ? "https://outside.invalid/keys" : _options.Issuer + "keys",
                  response_types_supported = new[] { "code" }, response_modes_supported = new[] { "query" },
                  grant_types_supported = new[] { "authorization_code", "refresh_token" },
                  subject_types_supported = new[] { "public" }, id_token_signing_alg_values_supported = new[] { "RS256" },
                  token_endpoint_auth_methods_supported = new[] { "none" }, code_challenge_methods_supported = new[] { "S256" } });
            if (request.RequestUri.AbsolutePath == "/keys")
            {
                var key = _key.ExportParameters(false);
                return Json(new { keys = new[] { new { kty = "RSA", kid = "test", use = "sig", alg = "RS256",
                    n = Base64UrlEncoder.Encode(key.Modulus!), e = Base64UrlEncoder.Encode(key.Exponent!) } } });
            }
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync());
            if (request.RequestUri.AbsolutePath == "/connect/revocation")
            {
                Revocations++;
                Assert.Equal(HttpMethod.Post, request.Method);
                Assert.Equal("application/x-www-form-urlencoded", request.Content!.Headers.ContentType?.MediaType);
                Assert.Null(request.Headers.Authorization);
                Assert.Equal(3, form.Count);
                Assert.Equal(_options.ClientId, form["client_id"]);
                Assert.Equal("refresh_token", form["token_type_hint"]);
                Assert.Equal("refresh-sentinel", form["token"]);
                return Fault == "revocation-redirect"
                    ? new(HttpStatusCode.TemporaryRedirect) { Headers = { Location = new Uri(_options.TokenEndpoint) } }
                    : new(HttpStatusCode.OK);
            }
            Assert.Equal("/connect/token", request.RequestUri.AbsolutePath);
            Exchanges++; Assert.False(form.ContainsKey("client_secret")); Assert.Null(request.Headers.Authorization);
            Assert.Equal(_options.ClientId, form["client_id"]);
            if (form["grant_type"] == "authorization_code")
            {
                Assert.Equal(_options.RedirectUri, form["redirect_uri"]);
                Assert.Equal("code-sentinel", form["code"]);
                Assert.Equal(_challenge, Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString()))));
            }
            else Assert.Equal("refresh_token", form["grant_type"]);
            if (Fault == "invalid-grant") return Json(new { error = "invalid_grant", error_description = "private-provider-sentinel" }, HttpStatusCode.BadRequest);
            var claims = new List<Claim> { new("sub", Fault == "refresh-subject" ? "user-b" : "user-a"),
                new("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64) };
            if (_nonce.Length > 0) claims.Add(new("nonce", Fault == "nonce" ? "wrong" : _nonce));
            var jwt = new JwtSecurityToken(Fault == "issuer" ? "https://wrong.invalid/" : _options.Issuer,
                Fault == "audience" ? "wrong-client" : _options.ClientId, claims,
                DateTime.UtcNow.AddHours(-2), Fault == "expired" ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddMinutes(5),
                new SigningCredentials(new RsaSecurityKey(Fault == "signature" ? _wrongKey : _key) { KeyId = "test" }, SecurityAlgorithms.RsaSha256));
            var response = Json(new { access_token = "access-sentinel", refresh_token = "refresh-sentinel",
                id_token = new JwtSecurityTokenHandler().WriteToken(jwt), token_type = "Bearer", expires_in = 300 });
            if (form["grant_type"] == "refresh_token") OnRefreshResponse?.Invoke();
            return response;
        }
        private sealed class Transport(Fixture fixture) : HttpMessageHandler
        { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => fixture.SendAsync(request); }
        private sealed class Browser(Fixture fixture) : IDesktopBrowser
        {
            public Task<string> InvokeAsync(Uri start, Uri callback, string state, TimeSpan timeout, CancellationToken token)
            {
                fixture.LastStart = start;
                var query = QueryHelpers.ParseQuery(start.Query);
                if (start.AbsolutePath == "/connect/logout") return Task.FromResult(callback + "?state=" + state);
                Assert.Equal("code", query["response_type"]); Assert.Equal("S256", query["code_challenge_method"]);
                Assert.Equal("login", query["prompt"]); Assert.Equal(fixture._options.RedirectUri, query["redirect_uri"]);
                fixture._nonce = query["nonce"].ToString(); fixture._challenge = query["code_challenge"].ToString();
                var target = fixture.Fault switch
                {
                    "callback" => "http://127.0.0.1:9999/foreign",
                    "normalized-callback" => callback.AbsoluteUri.Replace("/identity/", "/identity/other/../", StringComparison.Ordinal),
                    _ => callback.AbsoluteUri,
                };
                return Task.FromResult(QueryHelpers.AddQueryString(target, new Dictionary<string, string?>
                { ["state"] = fixture.Fault == "state" ? "wrong" : state, ["code"] = "code-sentinel" }));
            }
        }
        public void Dispose() { Client.Dispose(); _key.Dispose(); _wrongKey.Dispose(); }
    }
}
