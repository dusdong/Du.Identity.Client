using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Du.Identity.Client;

/// <summary>使用固定客户端身份取令牌，每个实例独立缓存。</summary>
public sealed class MachineTokenClient
{
    private const int MaximumPostBodyResponseBytes = 65_536;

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
        ValidateEndpoint(endpoint);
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

    /// <summary>使用 client_secret_post 发送一次令牌请求，并按传入顺序提交 scope。</summary>
    /// <param name="httpClient">由调用方持有的 HttpClient，需禁用自动重定向且不配置默认 Authorization。</param>
    /// <param name="endpoint">绝对 HTTPS Token Endpoint。</param>
    /// <param name="clientId">当前客户端身份。</param>
    /// <param name="clientSecret">本次请求使用的凭据。</param>
    /// <param name="scopes">本次请求使用的 scope。</param>
    /// <param name="cancellationToken">取消本次请求。</param>
    public static Task<MachineTokenResponse> RequestWithPostBodyAsync(
        HttpClient httpClient,
        Uri endpoint,
        string clientId,
        string clientSecret,
        IReadOnlyCollection<string> scopes,
        CancellationToken cancellationToken = default) =>
        RequestWithPostBodyCoreAsync(httpClient, endpoint, clientId, clientSecret, scopes, null, cancellationToken);

    /// <summary>使用 client_secret_post，并在读取正文前要求指定的成功状态码。</summary>
    public static Task<MachineTokenResponse> RequestWithPostBodyAsync(
        HttpClient httpClient,
        Uri endpoint,
        string clientId,
        string clientSecret,
        IReadOnlyCollection<string> scopes,
        CancellationToken cancellationToken,
        HttpStatusCode expectedStatusCode) =>
        RequestWithPostBodyCoreAsync(httpClient, endpoint, clientId, clientSecret, scopes, expectedStatusCode, cancellationToken);

    private static async Task<MachineTokenResponse> RequestWithPostBodyCoreAsync(
        HttpClient httpClient,
        Uri endpoint,
        string clientId,
        string clientSecret,
        IReadOnlyCollection<string> scopes,
        HttpStatusCode? expectedStatusCode,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ValidateEndpoint(endpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientSecret);
        ArgumentNullException.ThrowIfNull(scopes);
        if (httpClient.DefaultRequestHeaders.Contains("Authorization"))
        {
            throw new ArgumentException("表单认证要求 HttpClient 不含默认 Authorization。", nameof(httpClient));
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("grant_type", "client_credentials"),
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("scope", string.Join(' ', scopes))
        ]);

        var (document, statusCode) = await SendTokenRequestAsync(
            httpClient, request, readEndpointError: false, cancellationToken, expectedStatusCode).ConfigureAwait(false);
        using (document)
        {
            return ReadPostBodyToken(document.RootElement, statusCode);
        }
    }

    private static MachineTokenResponse ReadPostBodyToken(JsonElement root, HttpStatusCode statusCode)
    {
        try
        {
            if (!TryGetNonEmptyString(root, "access_token", out var tokenValue))
            {
                throw new MachineAuthenticationException("Token Endpoint 成功响应缺少有效的 access_token。", statusCode);
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
            {
                if (!names.Add(property.Name))
                {
                    throw new MachineAuthenticationException("Token Endpoint 成功响应包含重复字段。", statusCode);
                }
            }

            int? expiresIn = null;
            if (root.TryGetProperty("expires_in", out var expires))
            {
                if (expires.ValueKind != JsonValueKind.Number || !expires.TryGetInt32(out var seconds))
                {
                    throw new MachineAuthenticationException("Token Endpoint 成功响应包含无效的 expires_in。", statusCode);
                }
                expiresIn = seconds;
            }

            return new MachineTokenResponse(tokenValue!, expiresIn,
                ReadOptionalString(root, "token_type", statusCode), ReadOptionalString(root, "scope", statusCode),
                root.TryGetProperty("refresh_token", out _));
        }
        catch (InvalidOperationException)
        {
            throw new MachineAuthenticationException("Token Endpoint 成功响应包含无效字段。", statusCode);
        }
    }

    private static string? ReadOptionalString(JsonElement root, string name, HttpStatusCode statusCode)
    {
        if (!root.TryGetProperty(name, out var property))
        {
            return null;
        }
        if (property.ValueKind != JsonValueKind.String)
        {
            throw new MachineAuthenticationException("Token Endpoint 成功响应包含无效字段。", statusCode);
        }
        return property.GetString();
    }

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

        var (document, statusCode) = await SendTokenRequestAsync(
            client, request, readEndpointError: true, cancellationToken).ConfigureAwait(false);
        using (document)
        {
            string? tokenValue;
            double expiresIn = 0;
            bool hasValidFields;
            try
            {
                var root = document.RootElement;
                hasValidFields = TryGetNonEmptyString(root, "access_token", out tokenValue)
                    && TryGetPositiveExpiresIn(root, out expiresIn);
            }
            catch (InvalidOperationException)
            {
                throw new MachineAuthenticationException(
                    "Token Endpoint 成功响应包含无效的 access_token 或 expires_in。", statusCode);
            }

            if (!hasValidFields || expiresIn >= (DateTimeOffset.MaxValue - requestedAt).TotalSeconds)
            {
                throw new MachineAuthenticationException(
                    "Token Endpoint 成功响应缺少有效的 access_token 或 expires_in。", statusCode);
            }

            return new MachineAccessToken(tokenValue!, requestedAt.AddSeconds(expiresIn));
        }
    }

    private static async Task<(JsonDocument Document, HttpStatusCode StatusCode)> SendTokenRequestAsync(
        HttpClient client,
        HttpRequestMessage request,
        bool readEndpointError,
        CancellationToken cancellationToken,
        HttpStatusCode? expectedStatusCode = null)
    {
        try
        {
            using var response = await client.SendAsync(request,
                readEndpointError ? HttpCompletionOption.ResponseContentRead : HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);
            if (!readEndpointError && (!response.IsSuccessStatusCode ||
                expectedStatusCode is { } expected && response.StatusCode != expected))
            {
                throw new MachineAuthenticationException(
                    $"Token Endpoint 拒绝客户端，HTTP {(int)response.StatusCode}。", response.StatusCode);
            }

            var document = await ReadResponseAsync(response, limitBody: !readEndpointError, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                using (document)
                {
                    throw CreateEndpointError(document.RootElement, response.StatusCode);
                }
            }

            return (document, response.StatusCode);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MachineAuthenticationException("Token Endpoint 请求超时。");
        }
        catch (OperationCanceledException) when (!readEndpointError)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException
            || !readEndpointError && exception is IOException)
        {
            throw new MachineAuthenticationException("Token Endpoint 网络请求失败。");
        }
    }

    private static async Task<JsonDocument> ReadResponseAsync(
        HttpResponseMessage response,
        bool limitBody,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            if (!limitBody)
            {
                return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            var bytes = new byte[MaximumPostBodyResponseBytes + 1];
            var length = 0;
            while (length < bytes.Length)
            {
                var read = await stream.ReadAsync(bytes.AsMemory(length), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    return JsonDocument.Parse(bytes.AsMemory(0, length));
                }
                length += read;
            }

            throw new MachineAuthenticationException("Token Endpoint 响应超过允许的大小。", response.StatusCode);
        }
        catch (JsonException)
        {
            throw new MachineAuthenticationException("Token Endpoint 返回了无效 JSON。", response.StatusCode);
        }
    }

    private static void ValidateEndpoint(Uri endpoint)
    {
        if (endpoint is not { IsAbsoluteUri: true } || endpoint.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("需要绝对 HTTPS Token Endpoint。", nameof(endpoint));
        }
    }

    private static MachineAuthenticationException CreateEndpointError(JsonElement root, HttpStatusCode statusCode)
    {
        _ = TryGetNonEmptyString(root, "error", out var code);
        var error = code is "invalid_request" or "invalid_client" or "invalid_grant"
            or "unauthorized_client" or "unsupported_grant_type" or "invalid_scope" ? code : null;
        var description = TryGetNonEmptyString(root, "error_description", out _) ? "[REDACTED]" : null;
        var message = string.IsNullOrWhiteSpace(error)
            ? $"Token Endpoint 拒绝客户端，HTTP {(int)statusCode}。"
            : $"Token Endpoint 拒绝客户端：{error}（HTTP {(int)statusCode}）。";
        return new MachineAuthenticationException(message, statusCode, error, description);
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
