using System.Net;
using System.Net.Sockets;
using Du.Identity.Client.Desktop;

namespace Du.Identity.Client.Desktop.Tests;

public sealed class DesktopLoopbackTests
{
    private static int FreePort() { using var socket = new TcpListener(IPAddress.Loopback, 0); socket.Start(); return ((IPEndPoint)socket.LocalEndpoint).Port; }
    [Fact]
    public async Task RealListenerRejectsWrongPathHostStateAndDuplicateThenAcceptsOnce()
    {
        var port = FreePort(); var callback = new Uri($"http://127.0.0.1:{port}/identity/callback");
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
        var browser = new DesktopLoopbackBrowser(async (_, token) =>
        {
            foreach (var path in new[] { "/wrong?state=expected", "/identity/callback?state=wrong", "/identity/callback?state=expected&state=expected" })
                using (var denied = await http.GetAsync(new Uri(callback, path), token)) Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
            var escapedPath = new Uri(callback.GetLeftPart(UriPartial.Authority) + "/%69dentity/callback?state=expected",
                new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true });
            using (var denied = await http.GetAsync(escapedPath, token)) Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
            using var foreign = new HttpRequestMessage(HttpMethod.Get, callback + "?state=expected"); foreign.Headers.Host = "other.example";
            using (var denied = await http.SendAsync(foreign, token)) Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
            using var accepted = await http.GetAsync(callback + "?state=expected&code=code-sentinel", token);
            Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
            Assert.True(accepted.Headers.CacheControl?.NoStore);
            Assert.DoesNotContain("code-sentinel", await accepted.Content.ReadAsStringAsync(token));
            using var duplicate = await http.GetAsync(callback + "?state=expected&code=replay", token);
            Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        });
        var response = await browser.InvokeAsync(new Uri("https://localhost:7443/connect/authorize"), callback, "expected", TimeSpan.FromSeconds(10), CancellationToken.None);
        Assert.Contains("code=code-sentinel", response);
        using var rebound = new TcpListener(IPAddress.Loopback, port); rebound.Start();
    }
    [Fact]
    public async Task ConflictFailsWithoutLaunchingBrowserOrChoosingAnotherPort()
    {
        using var occupied = new TcpListener(IPAddress.Loopback, 0); occupied.Start();
        var port = ((IPEndPoint)occupied.LocalEndpoint).Port; var launches = 0;
        var browser = new DesktopLoopbackBrowser((_, _) => { launches++; return Task.CompletedTask; });
        var error = await Assert.ThrowsAsync<DesktopOidcException>(() => browser.InvokeAsync(new Uri("https://localhost:7443/connect/authorize"),
            new Uri($"http://127.0.0.1:{port}/identity/callback"), "expected", TimeSpan.FromSeconds(10), CancellationToken.None));
        Assert.Equal("DESKTOP_IDENTITY_CALLBACK_UNAVAILABLE", error.Code); Assert.Equal(0, launches);
    }
    [Fact]
    public async Task TimeoutDisposesListener()
    {
        var port = FreePort(); var browser = new DesktopLoopbackBrowser((_, _) => Task.CompletedTask);
        var error = await Assert.ThrowsAsync<DesktopOidcException>(() => browser.InvokeAsync(new Uri("https://localhost:7443/connect/authorize"),
            new Uri($"http://127.0.0.1:{port}/identity/callback"), "expected", TimeSpan.FromMilliseconds(100), CancellationToken.None));
        Assert.Equal("DESKTOP_IDENTITY_BROWSER_TIMEOUT", error.Code);
        using var rebound = new TcpListener(IPAddress.Loopback, port); rebound.Start();
    }
    [Fact]
    public async Task TimeoutBoundsAnUnresponsiveBrowserLauncher()
    {
        var port = FreePort();
        var launcher = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var browser = new DesktopLoopbackBrowser((_, _) => launcher.Task);
        try
        {
            var invocation = browser.InvokeAsync(new Uri("https://localhost:7443/connect/authorize"),
                new Uri($"http://127.0.0.1:{port}/identity/callback"), "expected", TimeSpan.FromMilliseconds(200), CancellationToken.None);
            var error = await Assert.ThrowsAsync<DesktopOidcException>(() => invocation.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Equal("DESKTOP_IDENTITY_BROWSER_TIMEOUT", error.Code);
            using var rebound = new TcpListener(IPAddress.Loopback, port);
            rebound.Start();
        }
        finally { launcher.TrySetResult(); }
    }

    [Fact]
    public async Task CancellationDisposesListenerAndDoesNotExposeUrl()
    {
        var port = FreePort(); using var cancel = new CancellationTokenSource();
        var browser = new DesktopLoopbackBrowser((_, _) => { cancel.Cancel(); return Task.CompletedTask; });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => browser.InvokeAsync(new Uri("https://localhost:7443/connect/authorize?state=sentinel"),
            new Uri($"http://127.0.0.1:{port}/identity/callback"), "expected", TimeSpan.FromSeconds(10), cancel.Token));
        using var rebound = new TcpListener(IPAddress.Loopback, port); rebound.Start();
    }
}
