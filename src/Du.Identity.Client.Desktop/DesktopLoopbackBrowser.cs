using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Du.Identity.Client.Desktop;

public interface IDesktopBrowser
{
    Task<string> InvokeAsync(Uri start, Uri callback, string state, TimeSpan timeout, CancellationToken cancellationToken);
}

public sealed class DesktopLoopbackBrowser(
    Func<Uri, CancellationToken, Task>? launch = null,
    Action<string>? log = null,
    string acceptedMessage = "身份响应已收到。可以关闭此页并返回应用。",
    string rejectedMessage = "身份回调未被接受。请返回应用重新登录。") : IDesktopBrowser
{
    private readonly Func<Uri, CancellationToken, Task> _launch = launch ?? OpenBrowserAsync;
    public async Task<string> InvokeAsync(Uri start, Uri callback, string state, TimeSpan timeout, CancellationToken cancellationToken)
    {
        DesktopOidcOptions.ParseCallback(callback.OriginalString);
        if (start.Scheme != "https" || start.UserInfo.Length != 0 || string.IsNullOrEmpty(state) || timeout <= TimeSpan.Zero || timeout > TimeSpan.FromMinutes(5))
            throw new DesktopOidcException("DESKTOP_IDENTITY_BROWSER_REQUEST_INVALID");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [], EnvironmentName = "Production" });
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(new DesktopIdentityLog(log));
        builder.WebHost.UseKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Listen(IPAddress.Loopback, callback.Port);
            options.Limits.MaxRequestBodySize = 0;
            options.Limits.MaxRequestLineSize = 8192;
            options.Limits.MaxRequestHeadersTotalSize = 8192;
            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(5);
        });
        await using var app = builder.Build();
        var response = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var accepted = 0;
        app.Run(async context =>
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers.Pragma = "no-cache";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.ContentType = "text/plain; charset=utf-8";
            var query = context.Request.Query;
            var rawTarget = context.Features.Get<IHttpRequestFeature>()?.RawTarget;
            var separator = rawTarget?.IndexOf('?') ?? -1;
            var exactPath = rawTarget is not null &&
                rawTarget.AsSpan(0, separator < 0 ? rawTarget.Length : separator).SequenceEqual(callback.AbsolutePath);
            var correct = context.Request.Method == "GET" && context.Request.Host.Value == callback.Authority &&
                exactPath && context.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip) &&
                context.Request.ContentLength is null or 0 && !context.Request.Headers.ContainsKey("Transfer-Encoding") &&
                query.TryGetValue("state", out var candidate) && candidate.Count == 1 && candidate[0] == state &&
                query.All(p => p.Value.Count == 1 && p.Key is "code" or "state" or "error" or "error_description" or "error_uri" or "iss" or "session_state") &&
                (!query.TryGetValue("iss", out var issuer) || issuer[0] == start.GetLeftPart(UriPartial.Authority) + "/");
            if (!correct || Interlocked.CompareExchange(ref accepted, 1, 0) != 0)
            {
                context.Response.StatusCode = 400;
                log?.Invoke("DESKTOP_IDENTITY_CALLBACK_REJECTED");
                await context.Response.WriteAsync(rejectedMessage, context.RequestAborted);
                return;
            }
            await context.Response.WriteAsync(acceptedMessage, context.RequestAborted);
            await context.Response.CompleteAsync();
            response.TrySetResult(callback.AbsoluteUri + context.Request.QueryString.Value);
        });
        try
        {
            try { await app.StartAsync(deadline.Token); }
            catch (OperationCanceledException) { throw; }
            catch { throw new DesktopOidcException("DESKTOP_IDENTITY_CALLBACK_UNAVAILABLE"); }
            await _launch(start, deadline.Token).WaitAsync(deadline.Token);
            var result = await response.Task.WaitAsync(deadline.Token);
            log?.Invoke("DESKTOP_IDENTITY_CALLBACK_ACCEPTED");
            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DesktopOidcException("DESKTOP_IDENTITY_BROWSER_TIMEOUT");
        }
        catch (OperationCanceledException) { throw; }
        catch (DesktopOidcException) { throw; }
        catch { throw new DesktopOidcException("DESKTOP_IDENTITY_BROWSER_FAILED"); }
        finally
        {
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await app.StopAsync(stop.Token);
        }
    }

    private static Task OpenBrowserAsync(Uri uri, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var process = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        return Task.CompletedTask;
    }
}
