namespace Du.Identity.Client.Desktop;

public sealed class DesktopSessionCoordinator : IAsyncDisposable
{
    private readonly IDesktopSessionProtocol _protocol;
    private readonly IDesktopSessionStorage _store;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _refresh = new(1, 1);
    private readonly SemaphoreSlim _persist = new(1, 1);
    private readonly object _gate = new();
    private readonly CancellationTokenSource _lifetime = new();
    private DesktopIdentityTokens? _tokens;
    private DesktopSessionCredential? _stored;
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

    public async Task LoginAsync(CancellationToken token = default)
    {
        var generation = Revoke();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
        await _persist.WaitAsync(linked.Token);
        try
        {
            EnsureCurrent(generation);
            await _store.PrepareLoginAsync(linked.Token);
        }
        finally { _persist.Release(); }

        try
        {
            var tokens = await _protocol.LoginAsync(linked.Token);
            var stored = Store(tokens, _time.GetUtcNow().AddHours(8));
            await CommitAsync(generation, tokens, stored, linked.Token);
        }
        catch { await InvalidateAsync(generation); throw; }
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

    public async Task SignOutAsync(CancellationToken token = default)
    {
        var generation = Revoke();
        await DeleteAsync(generation);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
        await _protocol.LogoutAsync(linked.Token);
    }
    public async Task InvalidateAsync() => await DeleteAsync(Revoke());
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
    private long Revoke()
    {
        long value;
        lock (_gate) { ThrowDisposed(); value = RevokeUnderLock(); }
        NotifyRevoked(); return value;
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
        EnsureCurrent(generation);
        token.ThrowIfCancellationRequested();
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

        try { await CommitAsync(generation, tokens, Store(tokens, stored.AbsoluteExpiry), token, refresh: true); }
        catch (DesktopSessionException error) when (error.Code == "DESKTOP_IDENTITY_SESSION_CHANGED") { throw; }
        catch
        {
            // 远端已确认兑换，提交前或提交中的取消也须持久化重新认证状态。
            throw await RequireReauthenticationAsync(generation);
        }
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
        // 正常关闭保留已完成提交的恢复凭据。
    }
}
