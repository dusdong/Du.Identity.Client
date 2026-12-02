using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Du.Identity.Client;

/// <summary>使用固定客户端身份取令牌，每个实例独立缓存。</summary>
public sealed class MachineTokenClient
{
    private readonly Func<HttpClient> createClient;
    private readonly Uri endpoint;
    private readonly string basicCredentials;
    private readonly TimeSpan refreshBeforeExpiry;
    private readonly TimeProvider timeProvider;

    /// <param name="createClient">每次请求创建可独立释放的 HttpClient。</param>
    public MachineTokenClient(Func<HttpClient> createClient, Uri endpoint, string clientId,
        string clientSecret, TimeSpan refreshBeforeExpiry, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(createClient);
        if (endpoint is not { IsAbsoluteUri: true } || endpoint.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("需要绝对 HTTPS Token Endpoint。", nameof(endpoint));
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientSecret);
        ArgumentOutOfRangeException.ThrowIfLessThan(refreshBeforeExpiry, TimeSpan.Zero);
        this.createClient = createClient;
        this.endpoint = endpoint;
        this.refreshBeforeExpiry = refreshBeforeExpiry;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        basicCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(
            $"{WebUtility.UrlEncode(clientId)}:{WebUtility.UrlEncode(clientSecret)}"));
    }

    private readonly ConcurrentDictionary<string, TokenCacheSlot> _cache = new(StringComparer.Ordinal);

    public async ValueTask<MachineAccessToken> GetAccessTokenAsync(
        IReadOnlyCollection<string> scopes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scopes);

        var normalizedScopes = scopes
            .Where(scope => !string.IsNullOrWhiteSpace(scope))
            .Select(scope => scope.Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(scope => scope, StringComparer.Ordinal)
            .ToArray();
        var cacheKey = string.Join(' ', normalizedScopes);
        var slot = _cache.GetOrAdd(cacheKey, static _ => new TokenCacheSlot());
        var now = timeProvider.GetUtcNow();
        if (IsUsable(slot.Token, now))
        {
            return slot.Token!;
        }

        await slot.RefreshGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            now = timeProvider.GetUtcNow();
            if (IsUsable(slot.Token, now))
            {
                return slot.Token!;
            }

            slot.Token = await RequestTokenAsync(normalizedScopes, now, cancellationToken)
                .ConfigureAwait(false);
            return slot.Token;
        }
        finally
        {
            slot.RefreshGate.Release();
        }
    }

    private bool IsUsable(MachineAccessToken? token, DateTimeOffset now)
    {
        return token is not null && token.ExpiresAt - now > refreshBeforeExpiry;
    }

    private async Task<MachineAccessToken> RequestTokenAsync(
        IReadOnlyCollection<string> scopes,
        DateTimeOffset requestedAt,
        CancellationToken cancellationToken)
    {
        using var client = createClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicCredentials);
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("grant_type", "client_credentials"),
            new KeyValuePair<string, string>("scope", string.Join(' ', scopes))
        ]);

        HttpResponseMessage response;
        try
        {
            response = await client
                .SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MachineAuthenticationException("Token Endpoint 请求超时。");
        }
        catch (HttpRequestException)
        {
            throw new MachineAuthenticationException(
                "Token Endpoint 网络请求失败。");
        }

        using (response)
        {
            JsonDocument document;
            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken)
                    .ConfigureAwait(false);
                document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (JsonException)
            {
                throw new MachineAuthenticationException(
                    "Token Endpoint 返回了无效 JSON。",
                    response.StatusCode);
            }

            using (document)
            {
                if (!response.IsSuccessStatusCode)
                {
                    ThrowEndpointError(document.RootElement, response.StatusCode);
                }

                if (!TryGetNonEmptyString(document.RootElement, "access_token", out var tokenValue)
                    || !TryGetPositiveExpiresIn(document.RootElement, out var expiresIn)
                    || expiresIn >= (DateTimeOffset.MaxValue - requestedAt).TotalSeconds)
                {
                    throw new MachineAuthenticationException(
                        "Token Endpoint 成功响应缺少有效的 access_token 或 expires_in。",
                        response.StatusCode);
                }

                return new MachineAccessToken(tokenValue!, requestedAt.AddSeconds(expiresIn));
            }
        }
    }

    private static void ThrowEndpointError(JsonElement root, HttpStatusCode statusCode)
    {
        _ = TryGetNonEmptyString(root, "error", out var code);
        var error = code is "invalid_request" or "invalid_client" or "invalid_grant"
            or "unauthorized_client" or "unsupported_grant_type" or "invalid_scope" ? code : null;
        var description = TryGetNonEmptyString(root, "error_description", out _) ? "[REDACTED]" : null;
        var message = string.IsNullOrWhiteSpace(error)
            ? $"Token Endpoint 拒绝客户端，HTTP {(int)statusCode}。"
            : $"Token Endpoint 拒绝客户端：{error}（HTTP {(int)statusCode}）。";
        throw new MachineAuthenticationException(message, statusCode, error, description);
    }

    private static bool TryGetNonEmptyString(JsonElement root, string propertyName, out string? value)
    {
        value = null;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString();
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryGetPositiveExpiresIn(JsonElement root, out double expiresIn)
    {
        expiresIn = 0;
        if (!root.TryGetProperty("expires_in", out var property))
        {
            return false;
        }

        return (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out expiresIn)
                || property.ValueKind == JsonValueKind.String
                && double.TryParse(
                    property.GetString(),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out expiresIn))
            && double.IsFinite(expiresIn)
            && expiresIn > 0;
    }

    private sealed class TokenCacheSlot
    {
        public SemaphoreSlim RefreshGate { get; } = new(1, 1);

        public volatile MachineAccessToken? Token;
    }
}
