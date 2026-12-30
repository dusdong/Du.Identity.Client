using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Du.Identity.Client.Desktop;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;

public sealed class RefreshIdentityTests
{
    [Theory]
    [InlineData("same")]
    [InlineData("no-id")]
    [InlineData("no-refresh")]
    [InlineData("neither")]
    public async Task SignedOrOmittedRefreshIdentityMaintainsSubjectAndCredential(string response)
    {
        using var issuer = new RefreshIssuer(response);
        using var oidc = issuer.Client();
        var result = await oidc.RefreshAsync("fixture-original", "fixture-subject", default);
        Assert.Equal("fixture-subject", result.Subject);
        Assert.Equal(response is "no-refresh" or "neither" ? "fixture-original" : "fixture-rotated", result.RefreshToken);
        Assert.Equal(1, issuer.Exchanges);
    }

    [Theory]
    [InlineData("signature", "DESKTOP_IDENTITY_REFRESH_REJECTED")]
    [InlineData("issuer", "DESKTOP_IDENTITY_REFRESH_REJECTED")]
    [InlineData("audience", "DESKTOP_IDENTITY_REFRESH_REJECTED")]
    [InlineData("subject", "DESKTOP_IDENTITY_SUBJECT_CHANGED")]
    public async Task InvalidRefreshIdentityIsRejectedWithoutRetry(string response, string expected)
    {
        using var issuer = new RefreshIssuer(response);
        using var oidc = issuer.Client();
        Assert.Equal(expected, (await Assert.ThrowsAsync<DesktopOidcException>(() =>
            oidc.RefreshAsync("fixture-original", "fixture-subject", default))).Code);
        Assert.Equal(1, issuer.Exchanges);
    }

    private sealed class RefreshIssuer(string response) : HttpMessageHandler, IDesktopBrowser
    {
        private readonly RSA _signer = RSA.Create(2048);
        private readonly RSA _untrusted = RSA.Create(2048);
        private readonly DesktopOidcOptions _options = Fixture.Options;
        internal int Exchanges { get; private set; }

        internal DesktopOidcClient Client() => new(_options, this, this);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal(new Uri(_options.Issuer).Host, request.RequestUri!.Host);
            switch (request.RequestUri.AbsolutePath)
            {
                case "/.well-known/openid-configuration":
                    return Json(new
                    {
                        issuer = _options.Issuer, authorization_endpoint = _options.AuthorizeEndpoint,
                        token_endpoint = _options.TokenEndpoint, end_session_endpoint = _options.EndSessionEndpoint,
                        revocation_endpoint = _options.RevocationEndpoint,
                        jwks_uri = _options.Issuer + "keys", response_types_supported = new[] { "code" },
                        response_modes_supported = new[] { "query" }, grant_types_supported = new[] { "refresh_token" },
                        subject_types_supported = new[] { "public" }, id_token_signing_alg_values_supported = new[] { "RS256" },
                        token_endpoint_auth_methods_supported = new[] { "none" }, code_challenge_methods_supported = new[] { "S256" },
                    });
                case "/keys":
                    var key = _signer.ExportParameters(false);
                    return Json(new
                    {
                        keys = new[] { new { kty = "RSA", kid = "test", use = "sig", alg = "RS256",
                            n = Base64UrlEncoder.Encode(key.Modulus!), e = Base64UrlEncoder.Encode(key.Exponent!) } },
                    });
                case "/connect/token":
                    Exchanges++;
                    var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(token));
                    Assert.Equal("refresh_token", form["grant_type"]);
                    Assert.False(form.ContainsKey("client_secret"));
                    Assert.True(form["refresh_token"] == "fixture-original");
                    var output = new Dictionary<string, object>
                    {
                        ["access_token"] = "fixture-access", ["token_type"] = "Bearer", ["expires_in"] = 300,
                    };
                    if (response is not ("no-refresh" or "neither"))
                        output["refresh_token"] = "fixture-rotated";
                    if (response is not ("no-id" or "neither"))
                        output["id_token"] = IdToken();
                    return Json(output);
                default:
                    throw new InvalidOperationException("FIXTURE_UNEXPECTED_ENDPOINT");
            }
        }

        private string IdToken()
        {
            var signer = new RsaSecurityKey(response == "signature" ? _untrusted : _signer) { KeyId = "test" };
            var claims = new[]
            {
                new Claim("sub", response == "subject" ? "fixture-other-subject" : "fixture-subject"),
                new Claim("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            };
            var jwt = new JwtSecurityToken(response == "issuer" ? "https://foreign.example/" : _options.Issuer,
                response == "audience" ? "fixture-wrong-client" : _options.ClientId, claims,
                DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5),
                new SigningCredentials(signer, SecurityAlgorithms.RsaSha256));
            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }

        private static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };

        public Task<string> InvokeAsync(Uri start, Uri callback, string state, TimeSpan timeout, CancellationToken token) =>
            throw new InvalidOperationException("FIXTURE_BROWSER_UNEXPECTED");

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _signer.Dispose();
                _untrusted.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
