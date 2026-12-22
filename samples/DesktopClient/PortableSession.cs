using Du.Identity.Client.Desktop;

internal sealed class PortableSession : IDesktopSessionProtocol, IDesktopConsoleSession, IAsyncDisposable
{
    private readonly PortableSessionStorage _store;
    private readonly DesktopSessionCoordinator _coordinator;
    private readonly IDesktopSessionProtocol _identity;
    private readonly TextWriter _output;
    private readonly Action<string>? _trace;
    private readonly Func<string, bool> _admit;
    private readonly AsyncLocal<string?> _operation = new();
    private readonly object _refreshGate = new();
    private Task<string?>? _refresh;
    private bool _admissionEnabled = true;

    internal PortableSession(IDesktopSessionProtocol identity, PortableSessionStorage store, TextWriter output,
        Func<string, bool>? admit = null, TimeProvider? time = null, Action<string>? trace = null)
    {
        _identity = identity;
        _store = store;
        _output = output;
        _trace = trace;
        _admit = admit ?? (_ => true);
        _coordinator = new(this, store, time, trace);
        _coordinator.Revoked += () =>
        {
            lock (_refreshGate) _refresh = null;
            _trace?.Invoke("session=revoked");
        };
    }

    internal bool IsAuthenticated => _coordinator.IsAuthenticated;

    internal async Task LoginAsync(CancellationToken token = default)
    {
        await _coordinator.LoginAsync(token);
        _trace?.Invoke("session=published");
    }

    internal async Task RestoreAsync(CancellationToken token = default)
    {
        _operation.Value = "restore";
        try
        {
            await _coordinator.RestoreAsync(token);
            if (IsAuthenticated)
                _trace?.Invoke("session=published");
        }
        finally { _operation.Value = null; }
    }

    internal Task<string?> GetAccessTokenAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        Task<string?> shared;
        lock (_refreshGate)
        {
            if (_refresh is null)
            {
                _refresh = shared = _coordinator.GetAccessTokenAsync();
                if (shared.IsCompleted)
                    _refresh = null;
                else
                    _ = ReleaseRefreshAsync(shared);
            }
            else
            {
                shared = _refresh;
            }
        }
        return shared.WaitAsync(token);
    }

    private async Task ReleaseRefreshAsync(Task<string?> shared)
    {
        try { await shared; }
        catch (Exception) when (shared.IsFaulted || shared.IsCanceled)
        {
            // 共享任务的实际异常由等待方观察。
        }
        finally
        {
            lock (_refreshGate)
                if (ReferenceEquals(shared, _refresh))
                    _refresh = null;
        }
    }

    async Task<DesktopIdentityTokens> IDesktopSessionProtocol.LoginAsync(CancellationToken token)
    {
        var tokens = await _identity.LoginAsync(token);
        return Admit("login", tokens, token);
    }

    async Task<DesktopIdentityTokens> IDesktopSessionProtocol.RefreshAsync(string refreshToken, string subject,
        CancellationToken token)
    {
        _store.BeginExchange(refreshToken, subject, token);
        DesktopIdentityTokens tokens;
        try { tokens = await _identity.RefreshAsync(refreshToken, subject, token); }
        catch (OperationCanceledException)
        {
            // 发起交换后无法确认是否已兑换。持久标记仍禁止用旧凭据恢复。
            throw new DesktopSessionException("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED");
        }
        if (tokens.Subject != subject)
            throw new DesktopSessionException("DESKTOP_IDENTITY_SUBJECT_CHANGED");
        if (token.IsCancellationRequested)
            throw new DesktopSessionException("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED");
        var admitted = Admit(_operation.Value ?? "refresh", tokens, token);
        _trace?.Invoke("refresh=exchange-accepted");
        return admitted;
    }

    Task IDesktopSessionProtocol.RevokeRefreshTokenAsync(string refreshToken, CancellationToken token) =>
        _identity.RevokeRefreshTokenAsync(refreshToken, token);

    Task IDesktopSessionProtocol.LogoutAsync(CancellationToken token) => _identity.LogoutAsync(token);

    private DesktopIdentityTokens Admit(string operation, DesktopIdentityTokens tokens, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        _trace?.Invoke(operation + ":protocol=accepted");
        if (!_admissionEnabled || !_admit(tokens.Subject))
        {
            _trace?.Invoke(operation + ":admission=rejected");
            throw new DesktopSessionException("DESKTOP_IDENTITY_ADMISSION_REJECTED");
        }
        _trace?.Invoke(operation + ":admission=accepted");
        return tokens;
    }

    internal async Task<LogoutResult> LogoutAsync(CancellationToken token = default)
    {
        _store.StartLogoutObservation();
        var result = await _coordinator.SignOutAsync(token);
        var browser = result.BrowserLogoutConfirmed ? "confirmed" :
            result.RefreshRevocation == DesktopRefreshRevocation.NoCredential || !result.LocalTargetKnown ? "skipped" :
            token.IsCancellationRequested ? "cancelled" : "unconfirmed";
        return new LogoutResult(!IsAuthenticated, _store.RevocationConfirmed, _store.MaterialCleared,
            result.RefreshRevocation, browser);
    }

    public async Task<int> ExecuteAsync(string command, CancellationToken token)
    {
        try
        {
            switch (command)
            {
                case "admission allow":
                case "admission deny":
                    _admissionEnabled = command == "admission allow";
                    _output.WriteLine(_admissionEnabled ? "admission=allow" : "admission=deny");
                    return 0;
                case "login":
                    await LoginAsync(token);
                    _output.WriteLine("login=accepted");
                    return 0;
                case "reauthenticate":
                case "switch":
                    if (command == "reauthenticate") await _coordinator.ReauthenticateAsync(token);
                    else await _coordinator.SwitchAccountAsync(token);
                    _trace?.Invoke("session=published");
                    _output.WriteLine(command + "=accepted");
                    return 0;
                case "restore":
                    await RestoreAsync(token);
                    _output.WriteLine(IsAuthenticated ? "restore=accepted" : "restore=no-session");
                    return IsAuthenticated ? 0 : 3;
                case "refresh":
                case "access":
                    var access = await GetAccessTokenAsync(token);
                    _output.WriteLine(access is not null ? "access=available" : "access=no-session");
                    return access is not null ? 0 : 3;
                case "status":
                    _output.WriteLine(IsAuthenticated ? "session=active" : "session=empty");
                    return 0;
                case "logout":
                    var result = await LogoutAsync(token);
                    _output.WriteLine($"logout:memory={(result.MemoryCleared ? "cleared" : "active")}");
                    _output.WriteLine($"logout:persistent={(result.PersistentRevoked ? "revoked" : "unconfirmed")}");
                    _output.WriteLine($"logout:material={(result.MaterialCleared ? "cleared" : "incomplete")}");
                    _output.WriteLine("logout:refresh=" + (result.Refresh switch
                    {
                        DesktopRefreshRevocation.Accepted => "accepted",
                        DesktopRefreshRevocation.NoCredential => "no-credential",
                        _ => "unconfirmed",
                    }));
                    _output.WriteLine($"logout:remote={result.Remote}");
                    if (result.Refresh == DesktopRefreshRevocation.NoCredential) return 3;
                    return result.Remote == "cancelled" ? DesktopConsole.Cancelled : result.Complete ? 0 : 4;
                default:
                    _output.WriteLine("command=invalid");
                    return 2;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            _output.WriteLine("operation=cancelled");
            return DesktopConsole.Cancelled;
        }
        catch (OperationCanceledException)
        {
            _output.WriteLine("operation=failed");
            return 4;
        }
        catch (DesktopSessionException error)
        {
            _output.WriteLine(DesktopConsole.SessionError(error.Code));
            return 4;
        }
    }

    public ValueTask DisposeAsync() => _coordinator.DisposeAsync();

    internal sealed record LogoutResult(bool MemoryCleared, bool PersistentRevoked, bool MaterialCleared,
        DesktopRefreshRevocation Refresh, string Remote)
    {
        internal bool Complete => MemoryCleared && PersistentRevoked && MaterialCleared &&
            Refresh == DesktopRefreshRevocation.Accepted && Remote == "confirmed";
    }
}

internal sealed class BrowserSessionProtocol(DesktopOidcClient client) : IDesktopSessionProtocol
{
    public Task<DesktopIdentityTokens> LoginAsync(CancellationToken token) => client.LoginAsync(token);
    public Task<DesktopIdentityTokens> RefreshAsync(string refreshToken, string subject, CancellationToken token) =>
        client.RefreshAsync(refreshToken, subject, token);
    public Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken token) =>
        client.RevokeRefreshTokenAsync(refreshToken, token);
    public Task LogoutAsync(CancellationToken token) => client.LogoutAsync(token);
}
