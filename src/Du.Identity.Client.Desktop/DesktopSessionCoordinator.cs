namespace Du.Identity.Client.Desktop;

public sealed class DesktopSessionCoordinator : IAsyncDisposable
{
    private readonly IDesktopSessionProtocol _protocol;
    private readonly IDesktopSessionStorage _store;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _interaction = new(1, 1);
    private readonly SemaphoreSlim _refresh = new(1, 1);
    private readonly SemaphoreSlim _persist = new(1, 1);
    private readonly object _gate = new();
    private readonly CancellationTokenSource _lifetime = new();
    private DesktopIdentityTokens? _tokens;
    private DesktopSessionCredential? _stored;
    private RefreshExchange? _exchange;
    private bool _signingOut;
    private CancellationTokenSource? _pendingLogin;
    private long _generation;
    private bool _disposed;
    private bool _restorePermitted = true;
    private readonly Action<string>? _log;
    public event Action? Revoked;
    public DesktopSessionCoordinator(IDesktopSessionProtocol protocol, IDesktopSessionStorage store,
        TimeProvider? time = null, Action<string>? log = null)
    {
        _protocol = protocol ?? throw new ArgumentNullException(nameof(protocol));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _time = time ?? TimeProvider.System;
        _log = log;
    }
    public bool IsAuthenticated { get { lock (_gate) return !_disposed && _tokens is not null && _stored?.AbsoluteExpiry > _time.GetUtcNow(); } }

    public Task LoginAsync(CancellationToken token = default) => LoginCoreAsync(null, token);

    /// <summary>重新验证调用时的主体，不能把排队期间切换到的用户当作本人。</summary>
    public Task ReauthenticateAsync(CancellationToken token = default)
    {
        (long, string) current;
        lock (_gate)
        {
            ThrowDisposed();
            if (_tokens is null || _stored is null || _stored.AbsoluteExpiry <= _time.GetUtcNow())
                throw new DesktopSessionException("DESKTOP_IDENTITY_SESSION_EXPIRED");
            current = (_generation, _stored.Subject);
        }
        return LoginCoreAsync(current, token);
    }

    /// <summary>保留浏览器上下文，允许经重新认证和业务准入的另一个主体。</summary>
    public Task SwitchAccountAsync(CancellationToken token = default) => LoginCoreAsync(null, token);

    private async Task LoginCoreAsync((long Generation, string Subject)? current, CancellationToken token)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
        await _interaction.WaitAsync(linked.Token);
        try
        {
            long generation;
            lock (_gate)
            {
                ThrowDisposed();
                if (current is { } expected) EnsureCurrent(expected.Generation);
                _pendingLogin = linked;
                generation = RevokeUnderLock();
            }
            NotifyRevoked();
            // 开始替换后，即使用户取消交互，也先完成旧会话的持久失效。
            await _persist.WaitAsync();
            try
            {
                EnsureCurrent(generation);
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                await _store.PrepareLoginAsync(cleanup.Token);
            }
            finally { _persist.Release(); }

            try
            {
                linked.Token.ThrowIfCancellationRequested();
                var tokens = await _protocol.LoginAsync(linked.Token);
                linked.Token.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(tokens.Subject) ||
                    (current is { } original && tokens.Subject != original.Subject))
                    throw new DesktopSessionException("DESKTOP_IDENTITY_SUBJECT_CHANGED");
                var stored = Store(tokens, _time.GetUtcNow().AddHours(8));
                await CommitAsync(generation, tokens, stored, linked.Token);
            }
            catch { await InvalidateAsync(generation); throw; }
        }
        finally
        {
            lock (_gate) _pendingLogin = null;
            _interaction.Release();
        }
    }

    public async Task RestoreAsync(CancellationToken token = default)
    {
        long generation;
        lock (_gate) { ThrowDisposed(); if (!_restorePermitted || _tokens is not null) return; generation = _generation; }
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
        await _refresh.WaitAsync(linked.Token);
        try
        {
            lock (_gate) { EnsureCurrent(generation); if (!_restorePermitted || _tokens is not null) return; }
            DesktopSessionCredential? stored;
            await _persist.WaitAsync(linked.Token);
            try { EnsureCurrent(generation); stored = await _store.ReadAsync(linked.Token); }
            finally { _persist.Release(); }
            if (stored is null) return;
            var now = _time.GetUtcNow();
            if (stored.AbsoluteExpiry > now.AddHours(8) ||
                string.IsNullOrWhiteSpace(stored.Subject) || string.IsNullOrEmpty(stored.RefreshToken))
                throw new DesktopSessionException("DESKTOP_IDENTITY_RESTORE_REJECTED");
            if (stored.AbsoluteExpiry <= now)
            {
                await InvalidateAsync(generation);
                throw new DesktopSessionException("DESKTOP_IDENTITY_RESTORE_REJECTED");
            }
            await RefreshAndCommitAsync(generation, stored, linked.Token);
        }
        finally { _refresh.Release(); }
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
        await _refresh.WaitAsync(linked.Token);
        try
        {
            long generation;
            bool expired;
            DesktopSessionCredential? stored;
            lock (_gate)
            {
                ThrowDisposed(); generation = _generation; stored = _stored;
                if (_tokens is null || stored is null) return null;
                var now = _time.GetUtcNow();
                expired = stored.AbsoluteExpiry <= now;
                if (!expired && _tokens.ExpiresAt > now.AddMinutes(1)) return _tokens.AccessToken;
            }
            if (expired)
            {
                await InvalidateAsync(generation);
                throw new DesktopSessionException("DESKTOP_IDENTITY_SESSION_EXPIRED");
            }
            await RefreshAndCommitAsync(generation, stored, linked.Token);
            lock (_gate) { EnsureCurrent(generation); return _tokens?.AccessToken; }
        }
        finally { _refresh.Release(); }
    }

    public async Task<DesktopSignOutResult> SignOutAsync(CancellationToken token = default)
    {
        // 正在等待浏览器时收到退出，不能先发布迟到的身份再清除。
        Task? cancellation;
        lock (_gate) cancellation = _pendingLogin?.CancelAsync();
        if (cancellation is not null)
        {
            try { await cancellation; }
            catch (AggregateException) { _log?.Invoke("DESKTOP_IDENTITY_OBSERVER_FAILED"); }
        }
        // 即使取消浏览器等待，也要完成本地提交。
        await _interaction.WaitAsync();
        try
        {
            DesktopSessionCredential? credential;
            RefreshExchange? exchange;
            lock (_gate)
            {
                ThrowDisposed();
                _signingOut = true;
                credential = _stored;
                exchange = _exchange?.Generation == _generation ? _exchange : null;
                RevokeUnderLock();
            }
            NotifyRevoked();

            var local = await RemoveForSignOutAsync(credential, exchange);
            if (!local.TargetKnown)
                return new(false, DesktopRefreshRevocation.Unconfirmed, false)
                { LocalTargetKnown = false, LocalFailureCode = local.FailureCode };
            if (local.Credential is null && exchange is null)
                return new(true, DesktopRefreshRevocation.NoCredential, false);

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
            var browser = ConfirmBrowserLogoutAsync(linked.Token);
            var remote = await RevokeForSignOutAsync(local.Credential, exchange, linked.Token);
            return new(local.FailureCode is null, remote, await browser) { LocalFailureCode = local.FailureCode };
        }
        finally
        {
            lock (_gate) _signingOut = false;
            _interaction.Release();
        }
    }

    private async Task<(bool TargetKnown, string? FailureCode, DesktopSessionCredential? Credential)> RemoveForSignOutAsync(
        DesktopSessionCredential? credential, RefreshExchange? exchange)
    {
        await _persist.WaitAsync();
        try
        {
            if (credential is null && exchange is null)
            {
                // 显式注销也可在尚未恢复的进程中执行。只能读取当前存储绑定。
                try
                {
                    using var readTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    credential = await _store.ReadForSignOutAsync(readTimeout.Token);
                    if (credential is not null && (string.IsNullOrWhiteSpace(credential.Subject) || string.IsNullOrEmpty(credential.RefreshToken)))
                        throw new DesktopSessionException("DESKTOP_IDENTITY_RESTORE_REJECTED");
                }
                catch (Exception failure)
                {
                    var code = (failure as DesktopSessionException)?.Code ?? "DESKTOP_IDENTITY_SIGNOUT_TARGET_UNCONFIRMED";
                    _log?.Invoke(code);
                    return (false, code, null);
                }
                if (credential is null) return (true, null, null);
            }

            try
            {
                using var deleteTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                await _store.DeleteAsync(deleteTimeout.Token);
                return (true, null, credential);
            }
            catch (Exception)
            {
                _log?.Invoke("DESKTOP_IDENTITY_CLEANUP_INCOMPLETE");
                return (true, "DESKTOP_IDENTITY_CLEANUP_INCOMPLETE", credential);
            }
        }
        finally { _persist.Release(); }
    }

    private async Task<DesktopRefreshRevocation> RevokeForSignOutAsync(
        DesktopSessionCredential? credential,
        RefreshExchange? exchange, CancellationToken token)
    {
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(30));
            // 一旦发起兑换，旧令牌的 HTTP 200 不能证明当前轮换令牌失效。
            var refresh = exchange is null
                ? credential?.RefreshToken
                : await exchange.Latest.Task.WaitAsync(deadline.Token);
            if (!string.IsNullOrEmpty(refresh))
            {
                await _protocol.RevokeRefreshTokenAsync(refresh, deadline.Token);
                return DesktopRefreshRevocation.Accepted;
            }
        }
        catch (Exception)
        {
            // 服务不可达、取消或未知兑换结果均保留未确认状态。
        }
        _log?.Invoke("DESKTOP_IDENTITY_REVOCATION_UNCONFIRMED");
        return DesktopRefreshRevocation.Unconfirmed;
    }

    private async Task<bool> ConfirmBrowserLogoutAsync(CancellationToken token)
    {
        try
        {
            await _protocol.LogoutAsync(token);
            return true;
        }
        catch (Exception)
        {
            _log?.Invoke("DESKTOP_IDENTITY_LOGOUT_UNCONFIRMED");
            return false;
        }
    }

    public async Task InvalidateAsync()
    {
        long generation;
        lock (_gate)
        {
            ThrowDisposed();
            if (_signingOut) return;
            generation = RevokeUnderLock();
        }
        NotifyRevoked();
        await DeleteAsync(generation);
    }
    private async Task<bool> InvalidateAsync(long expected, bool reauthenticate = false)
    {
        long generation;
        lock (_gate)
        {
            if (_generation != expected || (_disposed && !reauthenticate)) return false;
            generation = RevokeUnderLock();
        }
        NotifyRevoked();
        await DeleteAsync(generation, reauthenticate);
        return true;
    }
    private long RevokeUnderLock()
    {
        // 注销开始后，即使持久删除尚未完成，本实例也不再读取旧恢复凭据。
        _restorePermitted = false;
        _tokens = null;
        _stored = null;
        return ++_generation;
    }

    private void NotifyRevoked()
    {
        foreach (var callback in Revoked?.GetInvocationList() ?? [])
            try { ((Action)callback)(); } catch { _log?.Invoke("DESKTOP_IDENTITY_OBSERVER_FAILED"); }
    }
    private async Task DeleteAsync(long generation, bool reauthenticate = false)
    {
        await _persist.WaitAsync();
        try
        {
            lock (_gate) if (_generation != generation) return;
            // 注销持久化不受 UI 取消影响，失败时明确保留清理错误。
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            if (reauthenticate) await _store.RequireReauthenticationAsync(timeout.Token);
            else await _store.DeleteAsync(timeout.Token);
        }
        catch { throw new DesktopSessionException("DESKTOP_IDENTITY_CLEANUP_INCOMPLETE"); }
        finally { _persist.Release(); }
    }
    private async Task RefreshAndCommitAsync(long generation, DesktopSessionCredential stored, CancellationToken token)
    {
        var exchange = new RefreshExchange(generation);
        lock (_gate)
        {
            EnsureCurrent(generation);
            token.ThrowIfCancellationRequested();
            _exchange = exchange;
        }
        try
        {
            DesktopIdentityTokens tokens;
            try { tokens = await _protocol.RefreshAsync(stored.RefreshToken, stored.Subject, token); }
            catch (OperationCanceledException) { throw; }
            catch (DesktopSessionException error) when (error.Code is "DESKTOP_IDENTITY_REFRESH_REJECTED" or "DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED")
            {
                throw await RequireReauthenticationAsync(generation);
            }
            catch
            {
                await InvalidateAsync(generation);
                throw;
            }
            if (tokens.Subject != stored.Subject)
            {
                await InvalidateAsync(generation);
                throw new DesktopSessionException("DESKTOP_IDENTITY_SUBJECT_CHANGED");
            }

            exchange.Latest.TrySetResult(tokens.RefreshToken);
            try { await CommitAsync(generation, tokens, Store(tokens, stored.AbsoluteExpiry), token, refresh: true); }
            catch (DesktopSessionException error) when (error.Code == "DESKTOP_IDENTITY_SESSION_CHANGED") { throw; }
            catch
            {
                // 远端已确认兑换，提交前或提交中的取消也须持久化重新认证状态。
                throw await RequireReauthenticationAsync(generation);
            }
        }
        finally
        {
            exchange.Latest.TrySetResult(null);
            lock (_gate) _exchange = null;
        }
    }

    private sealed class RefreshExchange(long generation)
    {
        public long Generation { get; } = generation;
        public TaskCompletionSource<string?> Latest { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private async Task<DesktopSessionException> RequireReauthenticationAsync(long generation)
    {
        try
        {
            if (!await InvalidateAsync(generation, reauthenticate: true))
                return new("DESKTOP_IDENTITY_SESSION_CHANGED");
        }
        catch (DesktopSessionException error) when (error.Code == "DESKTOP_IDENTITY_CLEANUP_INCOMPLETE")
        { _log?.Invoke(error.Code); }
        return new("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED");
    }

    private async Task CommitAsync(long generation, DesktopIdentityTokens tokens, DesktopSessionCredential stored, CancellationToken token,
        bool refresh = false)
    {
        await _persist.WaitAsync(token);
        try
        {
            EnsureCurrent(generation);
            await _store.WriteAsync(stored, token);
            try
            {
                lock (_gate)
                {
                    EnsureCurrent(generation);
                    token.ThrowIfCancellationRequested();
                    _tokens = tokens;
                    _stored = stored;
                }
            }
            catch (Exception error) when (!refresh || error is DesktopSessionException { Code: "DESKTOP_IDENTITY_SESSION_CHANGED" })
            {
                // 持久化仍持有独占门；清理本次迟到写入后新登录才可提交。
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                await _store.DeleteAsync(cleanup.Token);
                throw;
            }
        }
        finally { _persist.Release(); }
    }
    private DesktopSessionCredential Store(DesktopIdentityTokens tokens, DateTimeOffset expiry) => new()
    {
        Subject = tokens.Subject, RefreshToken = tokens.RefreshToken, AbsoluteExpiry = expiry
    };
    private void EnsureCurrent(long value)
    {
        lock (_gate)
        {
            ThrowDisposed();
            if (value != _generation) throw new DesktopSessionException("DESKTOP_IDENTITY_SESSION_CHANGED");
        }
    }
    private void ThrowDisposed() { if (_disposed) throw new DesktopSessionException("DESKTOP_IDENTITY_SESSION_CLOSED"); }

    public async ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true; _tokens = null; _stored = null;
        }
        _lifetime.Cancel(); NotifyRevoked();
        // 先收口已确认的刷新，再允许另一个管理器接管相同存储。
        await _refresh.WaitAsync();
        _refresh.Release();
        await _persist.WaitAsync();
        _persist.Release();
        await _interaction.WaitAsync();
        _interaction.Release();
        // 正常关闭保留已完成提交的恢复凭据。
    }
}
