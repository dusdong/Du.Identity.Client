namespace Du.Identity.Client.Desktop.Tests;

public sealed class DesktopSessionCoordinatorTests
{
    private static DesktopIdentityTokens Tokens(string subject = "user-a", string suffix = "a", bool expired = false) => new()
    { Subject = subject, AccessToken = "access-" + suffix, RefreshToken = "refresh-" + suffix,
      ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(expired ? 10 : 300) };
    [Fact]
    public async Task SignOutCancelsPendingSwitchBeforeLateIdentityCanBePublished()
    {
        var protocol = new Protocol();
        var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var pending = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        protocol.Login = token =>
        {
            token.Register(() => requested.TrySetResult());
            return pending.Task;
        };
        var writes = 0;
        store.OnWrite = () => writes++;
        var switching = session.SwitchAccountAsync();
        var logout = session.SignOutAsync();
        await requested.Task.WaitAsync(TimeSpan.FromSeconds(3));
        pending.SetResult(Tokens("user-b", "b"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => switching);
        Assert.Equal(DesktopRefreshRevocation.NoCredential, (await logout).RefreshRevocation);
        Assert.Equal(0, writes);
        Assert.Null(store.Value);
        Assert.False(session.IsAuthenticated);
    }

    [Fact]
    public async Task CancelledBrowserDoesNotPreventLocalSignOut()
    {
        var protocol = new Protocol
        {
            Revoke = (_, token) => Task.FromCanceled(token),
            Logout = token => Task.FromCanceled(token)
        };
        var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var result = await session.SignOutAsync(new CancellationToken(true));
        Assert.Equal(new DesktopSignOutResult(true, DesktopRefreshRevocation.Unconfirmed, false), result);
        Assert.Null(store.Value);
        Assert.False(session.IsAuthenticated);
    }

    [Fact]
    public async Task ExplicitReauthenticationRequiresTheOriginalSubjectAndDoesNotRestoreOnMismatch()
    {
        var protocol = new Protocol();
        var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await Assert.ThrowsAsync<DesktopSessionException>(() => session.ReauthenticateAsync());
        Assert.Equal(0, protocol.Logins);
        await session.LoginAsync();
        protocol.Login = _ => Task.FromResult(Tokens(suffix: "verified"));
        await session.ReauthenticateAsync();
        Assert.Equal("access-verified", await session.GetAccessTokenAsync());
        protocol.Login = _ => Task.FromResult(Tokens("user-b", "b"));
        var error = await Assert.ThrowsAsync<DesktopSessionException>(() => session.ReauthenticateAsync());
        Assert.Equal("DESKTOP_IDENTITY_SUBJECT_CHANGED", error.Code);
        Assert.Null(store.Value);
        Assert.Null(await session.GetAccessTokenAsync());
        await using var reopened = new DesktopSessionCoordinator(protocol, store);
        await reopened.RestoreAsync();
        Assert.False(reopened.IsAuthenticated);
    }

    [Fact]
    public async Task SwitchClearsOldViewBeforePromptAndPublishesOnlyAfterCommit()
    {
        var protocol = new Protocol();
        var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var pending = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        protocol.Login = _ => pending.Task;
        var switching = session.SwitchAccountAsync();
        Assert.False(session.IsAuthenticated);
        Assert.Null(store.Value);
        store.OnWrite = () => Assert.False(session.IsAuthenticated);
        pending.SetResult(Tokens("user-b", "b"));
        await switching;
        Assert.Equal("user-b", store.Value?.Subject);
        Assert.Equal("access-b", await session.GetAccessTokenAsync());
        Assert.Equal(0, protocol.Logouts);
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("denied")]
    [InlineData("write")]
    public async Task FailedSwitchLeavesNeitherSubjectAvailable(string reason)
    {
        var protocol = new Protocol();
        var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        store.FailWrite = reason == "write";
        protocol.Login = _ => reason switch
        {
            "cancel" => throw new OperationCanceledException(),
            "denied" => throw new DesktopSessionException("DESKTOP_IDENTITY_ADMISSION_REJECTED"),
            _ => Task.FromResult(Tokens("user-b", "b"))
        };
        if (reason == "cancel")
            await Assert.ThrowsAsync<OperationCanceledException>(() => session.SwitchAccountAsync());
        else
            await Assert.ThrowsAsync<DesktopSessionException>(() => session.SwitchAccountAsync());
        Assert.Null(store.Value);
        Assert.False(session.IsAuthenticated);
        Assert.Null(await session.GetAccessTokenAsync());
    }

    [Fact]
    public async Task LoginStoresOnlyRefreshCredentialAndManagerExitRetainsRecovery()
    {
        var protocol = new Protocol(); var store = new Store();
        var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        Assert.Equal("access-a", await session.GetAccessTokenAsync());
        Assert.Equal("refresh-a", store.Value?.RefreshToken);
        Assert.DoesNotContain("refresh-a", store.Value!.ToString());
        await session.DisposeAsync();
        Assert.False(session.IsAuthenticated); Assert.NotNull(store.Value); Assert.Equal(0, protocol.Logouts);
        await using var reopened = new DesktopSessionCoordinator(protocol, store);
        await reopened.RestoreAsync();
        Assert.True(reopened.IsAuthenticated); Assert.Equal(1, protocol.Refreshes);
    }
    [Fact]
    public async Task RefreshIsSerializedAndAllWaitersUseNewToken()
    {
        var protocol = new Protocol { Login = _ => Task.FromResult(Tokens(expired: true)) }; var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var values = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => session.GetAccessTokenAsync()));
        Assert.All(values, value => Assert.Equal("access-new", value));
        Assert.Equal(1, protocol.Refreshes); Assert.Equal("refresh-new", store.Value?.RefreshToken);
    }
    [Fact]
    public async Task LogoutRevokesLateRotatedCredentialWithoutRestoringSession()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completion = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        var protocol = new Protocol { Login = _ => Task.FromResult(Tokens(expired: true)),
            Refresh = (_, _, _) => { entered.SetResult(); return completion.Task; } };
        var store = new Store(); await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var pending = session.GetAccessTokenAsync(); await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var localRemoved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        protocol.Logout = _ => { localRemoved.SetResult(); return Task.CompletedTask; };
        var signOut = session.SignOutAsync();
        await localRemoved.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.False(session.IsAuthenticated); Assert.Null(store.Value);
        Assert.False(signOut.IsCompleted);
        completion.SetResult(Tokens(suffix: "late"));
        await Assert.ThrowsAsync<DesktopSessionException>(() => pending);
        var result = await signOut.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(new DesktopSignOutResult(true, DesktopRefreshRevocation.Accepted, true), result);
        Assert.Equal(["refresh-late"], protocol.RevokedCredentials);
        Assert.Null(store.Value); Assert.Null(await session.GetAccessTokenAsync());
    }
    [Fact]
    public async Task UnknownExchangeOutcomeReportsUnconfirmedAndNeverSubmitsOldCredential()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completion = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        var protocol = new Protocol
        {
            Login = _ => Task.FromResult(Tokens(expired: true)),
            Refresh = (_, _, _) => { entered.SetResult(); return completion.Task; }
        };
        var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var refresh = session.GetAccessTokenAsync();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));

        var signOut = session.SignOutAsync();
        completion.SetException(new DesktopSessionException("DESKTOP_IDENTITY_REFRESH_FAILED"));
        await Assert.ThrowsAsync<DesktopSessionException>(() => refresh);
        Assert.Equal(new DesktopSignOutResult(true, DesktopRefreshRevocation.Unconfirmed, true), await signOut);
        Assert.Empty(protocol.RevokedCredentials);
        Assert.Null(store.Value);
    }

    [Fact]
    public async Task RevocationAndBrowserFailuresStillCommitLocalRemoval()
    {
        var protocol = new Protocol
        {
            Revoke = (_, _) => throw new HttpRequestException("offline"),
            Logout = _ => throw new DesktopSessionException("DESKTOP_IDENTITY_LOGOUT_UNCONFIRMED")
        };
        var store = new Store();
        await using (var original = new DesktopSessionCoordinator(protocol, store))
            await original.LoginAsync();

        await using (var reopened = new DesktopSessionCoordinator(protocol, store))
            Assert.Equal(new DesktopSignOutResult(true, DesktopRefreshRevocation.Unconfirmed, false), await reopened.SignOutAsync());

        Assert.Single(protocol.RevokedCredentials);
        Assert.Equal(1, protocol.Logouts);
        await using var third = new DesktopSessionCoordinator(protocol, store);
        await third.RestoreAsync();
        Assert.False(third.IsAuthenticated);
        Assert.Equal(0, protocol.Refreshes);
    }

    [Fact]
    public async Task SignOutReadFailurePreservesUnknownCredentialAndDoesNotCallDeleteOrNetwork()
    {
        var unknown = new DesktopSessionCredential
        {
            Subject = "fixture-unknown", RefreshToken = "fixture-unknown-refresh",
            AbsoluteExpiry = DateTimeOffset.UtcNow.AddHours(1),
        };
        var store = new Store { Value = unknown, ReadFailure = new DesktopSessionException("TEST_INITIAL_READ_FAILED") };
        var protocol = new Protocol();
        await using var session = new DesktopSessionCoordinator(protocol, store);

        var result = await session.SignOutAsync();

        Assert.False(result.LocalRemovalConfirmed);
        Assert.Equal(DesktopRefreshRevocation.Unconfirmed, result.RefreshRevocation);
        Assert.False(result.BrowserLogoutConfirmed);
        Assert.False(session.IsAuthenticated);
        Assert.False(result.LocalTargetKnown);
        Assert.Equal("TEST_INITIAL_READ_FAILED", result.LocalFailureCode);
        Assert.Same(unknown, store.Value);
        Assert.Equal(1, store.ReadAttempts);
        Assert.Equal(0, store.DeleteAttempts);
        Assert.Empty(protocol.RevokedCredentials);
        Assert.Equal(0, protocol.Logouts);
    }

    [Fact]
    public async Task SignOutWithoutCredentialDoesNotCallRevocationOrBrowser()
    {
        var store = new Store();
        var protocol = new Protocol();
        await using var session = new DesktopSessionCoordinator(protocol, store);

        var result = await session.SignOutAsync();

        Assert.Equal(new DesktopSignOutResult(true, DesktopRefreshRevocation.NoCredential, false), result);
        Assert.Equal(0, store.DeleteAttempts);
        Assert.Empty(protocol.RevokedCredentials);
        Assert.Equal(0, protocol.Logouts);
    }

    [Fact]
    public async Task RestoreTriggeredByRevocationDoesNotReadTheOldCredential()
    {
        var protocol = new Protocol();
        var store = new Store();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        Task? duringRevocation = null;
        session.Revoked += () => duringRevocation = session.RestoreAsync();

        await session.SignOutAsync();
        await Assert.IsAssignableFrom<Task>(duringRevocation);

        Assert.Equal(0, store.ReadAttempts);
        Assert.Equal(0, protocol.Refreshes);
        Assert.Null(store.Value);
        Assert.False(session.IsAuthenticated);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LateOldRefreshCannotDeleteOrOverwriteAnotherLogin(bool cancelLateRefresh)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completion = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        var protocol = new Protocol { Login = _ => Task.FromResult(Tokens(expired: true)),
            Refresh = (_, _, _) => { entered.SetResult(); return completion.Task; } };
        var store = new Store(); await using var session = new DesktopSessionCoordinator(protocol, store);
        using var cancellation = new CancellationTokenSource();
        await session.LoginAsync(); var pending = session.GetAccessTokenAsync(cancellation.Token); await entered.Task;
        protocol.Login = _ => Task.FromResult(Tokens("user-b", "b"));
        await session.LoginAsync();
        if (cancelLateRefresh) cancellation.Cancel();
        completion.SetResult(Tokens(suffix: "late"));
        var error = await Assert.ThrowsAsync<DesktopSessionException>(() => pending);
        Assert.Equal("DESKTOP_IDENTITY_SESSION_CHANGED", error.Code);
        Assert.False(store.ReauthenticationRequired);
        Assert.Equal("user-b", store.Value?.Subject); Assert.Equal("access-b", await session.GetAccessTokenAsync());
    }
    [Fact]
    public async Task RefreshFailureClearsMemoryAndStoredCredential()
    {
        var protocol = new Protocol { Login = _ => Task.FromResult(Tokens(expired: true)),
            Refresh = (_, _, _) => throw new DesktopSessionException("DESKTOP_IDENTITY_REFRESH_REJECTED") };
        var store = new Store(); await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        await Assert.ThrowsAsync<DesktopSessionException>(() => session.GetAccessTokenAsync());
        Assert.False(session.IsAuthenticated); Assert.Null(store.Value);
    }
    [Fact]
    public async Task ConsumedRefreshWithFailedLocalCommitRequiresReauthentication()
    {
        var store = new Store();
        var protocol = new Protocol();
        await using (var original = new DesktopSessionCoordinator(protocol, store))
            await original.LoginAsync();
        var originalRefresh = store.Value!.RefreshToken;
        store.FailWrite = true;
        protocol.Refresh = (refresh, subject, _) =>
        {
            Assert.Equal(originalRefresh, refresh);
            return Task.FromResult(Tokens(subject, "rotated"));
        };
        await using (var reopened = new DesktopSessionCoordinator(protocol, store))
        {
            var failure = await Assert.ThrowsAsync<DesktopSessionException>(() => reopened.RestoreAsync());
            Assert.Equal("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED", failure.Code);
            Assert.False(reopened.IsAuthenticated);
        }
        Assert.Null(store.Value);
        await using var again = new DesktopSessionCoordinator(protocol, store);
        var persisted = await Assert.ThrowsAsync<DesktopSessionException>(() => again.RestoreAsync());
        Assert.Equal("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED", persisted.Code);
        Assert.False(again.IsAuthenticated);
        Assert.Equal(1, protocol.Refreshes);
    }

    [Fact]
    public async Task RestorePreservesInitialReadErrorWithoutAttemptingCleanup()
    {
        var store = new Store();
        var protocol = new Protocol();
        await using (var original = new DesktopSessionCoordinator(protocol, store))
            await original.LoginAsync();
        var material = store.Value;
        var first = new IOException("TEST_READ_FAILED");
        store.ReadFailure = first;
        store.FailDelete = true;

        await using var reopened = new DesktopSessionCoordinator(protocol, store);
        Assert.Same(first, await Assert.ThrowsAsync<IOException>(() => reopened.RestoreAsync()));
        Assert.False(reopened.IsAuthenticated);
        Assert.Equal(0, protocol.Refreshes);
        Assert.Equal(1, store.DeleteAttempts); // 仅首次登录清理过存储。
        Assert.Same(material, store.Value);
    }

    [Fact]
    public async Task LoginPreservesInitialReadErrorWithoutStartingBrowserOrCleanup()
    {
        var store = new Store();
        var protocol = new Protocol();
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var material = store.Value;
        var first = new IOException("TEST_READ_FAILED");
        store.ReadFailure = first;
        store.FailDelete = true;

        Assert.Same(first, await Assert.ThrowsAsync<IOException>(() => session.LoginAsync()));
        Assert.False(session.IsAuthenticated);
        Assert.Equal(1, protocol.Logins);
        Assert.Equal(1, store.DeleteAttempts);
        Assert.Same(material, store.Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KnownExpiredSessionIsClearedWithoutRefresh(bool restoring)
    {
        var clock = new SessionClock { Now = DateTimeOffset.UtcNow };
        var store = new Store();
        var protocol = new Protocol();
        await using var original = new DesktopSessionCoordinator(protocol, store, clock);
        await original.LoginAsync();
        clock.Now = clock.Now.AddHours(8);
        if (restoring) await original.DisposeAsync();
        await using var reopened = new DesktopSessionCoordinator(protocol, store, clock);

        var error = await Assert.ThrowsAsync<DesktopSessionException>(() => restoring
            ? reopened.RestoreAsync()
            : original.GetAccessTokenAsync());
        Assert.Equal(restoring ? "DESKTOP_IDENTITY_RESTORE_REJECTED" : "DESKTOP_IDENTITY_SESSION_EXPIRED", error.Code);
        Assert.Null(store.Value);
        Assert.Equal(2, store.DeleteAttempts);
        Assert.Equal(0, protocol.Refreshes);
    }

    [Fact]
    public async Task ClosingManagerAfterConfirmedExchangePersistsReauthenticationBeforeReopen()
    {
        var store = new Store();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var protocol = new Protocol
        {
            Login = _ => Task.FromResult(Tokens(expired: true)),
            Refresh = async (_, subject, token) =>
            {
                var closing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                using var registration = token.Register(() => closing.TrySetResult());
                entered.SetResult();
                await closing.Task.WaitAsync(TimeSpan.FromSeconds(5));
                return Tokens(subject, "rotated");
            }
        };
        await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync();
        var refresh = session.GetAccessTokenAsync();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await session.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));

        protocol.Refresh = (_, _, _) => throw new InvalidOperationException("TEST_OLD_REFRESH_REPLAYED");
        await using var reopened = new DesktopSessionCoordinator(protocol, store);
        var persisted = await Assert.ThrowsAsync<DesktopSessionException>(() => reopened.RestoreAsync());
        Assert.Equal("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED", persisted.Code);
        var interrupted = await Assert.ThrowsAsync<DesktopSessionException>(() => refresh);
        Assert.Equal(persisted.Code, interrupted.Code);
        Assert.Equal(1, protocol.Refreshes);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ConsumedRefreshCancellationRequiresReauthenticationOnReopen(bool restoring, bool duringWrite)
    {
        var store = new Store();
        using var cancellation = new CancellationTokenSource();
        var protocol = new Protocol { Login = _ => Task.FromResult(Tokens(expired: true)) };
        await using var original = new DesktopSessionCoordinator(protocol, store);
        await original.LoginAsync();
        if (restoring) await original.DisposeAsync();
        await using var reopened = new DesktopSessionCoordinator(protocol, store);
        var active = restoring ? reopened : original;
        protocol.Refresh = (refresh, subject, _) =>
        {
            Assert.Equal("refresh-a", refresh);
            if (!duringWrite) cancellation.Cancel();
            return Task.FromResult(Tokens(subject, "rotated"));
        };
        if (duringWrite)
            store.OnWrite = cancellation.Cancel;

        var failure = await Assert.ThrowsAsync<DesktopSessionException>(() => restoring
            ? active.RestoreAsync(cancellation.Token)
            : active.GetAccessTokenAsync(cancellation.Token));
        Assert.Equal("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED", failure.Code);
        Assert.False(active.IsAuthenticated);
        Assert.True(store.ReauthenticationRequired);
        await using var again = new DesktopSessionCoordinator(protocol, store);
        var persisted = await Assert.ThrowsAsync<DesktopSessionException>(() => again.RestoreAsync());
        Assert.Equal(failure.Code, persisted.Code);
        Assert.Equal(1, protocol.Refreshes);
        store.OnWrite = null;
        protocol.Login = _ => Task.FromResult(Tokens("user-b", "fresh"));
        await again.LoginAsync();
        Assert.Equal("access-fresh", await again.GetAccessTokenAsync());
        Assert.Equal("user-b", store.Value?.Subject);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefreshCancelledBeforeConfirmedExchangePreservesSession(bool restoring)
    {
        var store = new Store();
        using var cancellation = new CancellationTokenSource();
        var protocol = new Protocol { Login = _ => Task.FromResult(Tokens(expired: true)) };
        await using var original = new DesktopSessionCoordinator(protocol, store);
        await original.LoginAsync();
        var material = store.Value;
        if (restoring) await original.DisposeAsync();
        await using var reopened = new DesktopSessionCoordinator(protocol, store);
        var active = restoring ? reopened : original;
        protocol.Refresh = (_, _, token) =>
        {
            cancellation.Cancel();
            return Task.FromCanceled<DesktopIdentityTokens>(token);
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => restoring
            ? active.RestoreAsync(cancellation.Token)
            : active.GetAccessTokenAsync(cancellation.Token));
        Assert.Same(material, store.Value);
        Assert.False(store.ReauthenticationRequired);
        Assert.Equal(!restoring, active.IsAuthenticated);
        protocol.Refresh = (_, subject, _) => Task.FromResult(Tokens(subject, "retry"));
        if (restoring) await active.RestoreAsync();
        Assert.Equal("access-retry", await active.GetAccessTokenAsync());
        Assert.Equal(2, protocol.Refreshes);
    }
    [Fact]
    public async Task StoreWriteFailureCannotLeaveMemoryAuthenticated()
    {
        var store = new Store { FailWrite = true };
        await using var session = new DesktopSessionCoordinator(new Protocol(), store);
        await Assert.ThrowsAsync<DesktopSessionException>(() => session.LoginAsync());
        Assert.False(session.IsAuthenticated); Assert.Null(store.Value);
    }
    [Fact]
    public async Task FailedDeletionReportsIncompleteCleanupButRevokesMemoryImmediately()
    {
        var store = new Store(); await using var session = new DesktopSessionCoordinator(new Protocol(), store);
        await session.LoginAsync(); store.FailDelete = true;
        Assert.Equal(new DesktopSignOutResult(false, DesktopRefreshRevocation.Accepted, true) { LocalFailureCode = "DESKTOP_IDENTITY_CLEANUP_INCOMPLETE" }, await session.SignOutAsync());
        Assert.NotNull(store.Value);
        Assert.False(session.IsAuthenticated); Assert.Null(await session.GetAccessTokenAsync());
        await session.RestoreAsync();
        Assert.False(session.IsAuthenticated);
        Assert.Equal(0, store.ReadAttempts);
    }
    [Fact]
    public async Task ClosingManagerDuringStorageWriteWaitsAndRemovesLateCredential()
    {
        var store = new DelayedStore();
        var session = new DesktopSessionCoordinator(new Protocol(), store);
        var login = session.LoginAsync();
        await store.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var close = session.DisposeAsync().AsTask();
        Assert.False(close.IsCompleted); Assert.False(session.IsAuthenticated);
        store.Complete.SetResult();
        await close.WaitAsync(TimeSpan.FromSeconds(3));
        await Assert.ThrowsAnyAsync<Exception>(() => login);
        Assert.Null(store.Value);
    }
    [Fact]
    public async Task CancelledRefreshWaiterDoesNotInvalidateSuccessfulOwner()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var complete = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        var protocol = new Protocol { Login = _ => Task.FromResult(Tokens(expired: true)),
            Refresh = (_, _, _) => { entered.SetResult(); return complete.Task; } };
        var store = new Store(); await using var session = new DesktopSessionCoordinator(protocol, store);
        await session.LoginAsync(); var first = session.GetAccessTokenAsync(); await entered.Task;
        using var cancelled = new CancellationTokenSource();
        var second = session.GetAccessTokenAsync(cancelled.Token); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);
        complete.SetResult(Tokens(suffix: "new"));
        Assert.Equal("access-new", await first); Assert.True(session.IsAuthenticated);
    }
    private sealed class SessionClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class DelayedStore : IDesktopSessionStorage
    {
        public readonly TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Complete = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public DesktopSessionCredential? Value;
        public Task<DesktopSessionCredential?> ReadAsync(CancellationToken token) => Task.FromResult(Value);
        public Task PrepareLoginAsync(CancellationToken token) => DeleteAsync(token);
        public async Task WriteAsync(DesktopSessionCredential value, CancellationToken token)
        { Entered.TrySetResult(); await Complete.Task; Value = value; }
        public Task DeleteAsync(CancellationToken token) { Value = null; return Task.CompletedTask; }
        public Task RequireReauthenticationAsync(CancellationToken token) => DeleteAsync(token);
    }
    private sealed class Store : IDesktopSessionStorage
    {
        public DesktopSessionCredential? Value; public bool FailWrite, FailDelete;
        public Exception? ReadFailure;
        public Action? OnWrite;
        public bool ReauthenticationRequired;
        public int DeleteAttempts, ReadAttempts;
        public Task<DesktopSessionCredential?> ReadAsync(CancellationToken token)
        {
            ReadAttempts++;
            if (ReadFailure is not null) throw ReadFailure;
            if (ReauthenticationRequired) throw new DesktopSessionException("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED");
            return Task.FromResult(Value);
        }
        public Task PrepareLoginAsync(CancellationToken token)
        {
            if (ReadFailure is not null) throw ReadFailure;
            return DeleteAsync(token);
        }
        public Task WriteAsync(DesktopSessionCredential value, CancellationToken token)
        { Value = value; OnWrite?.Invoke(); if (FailWrite) throw new DesktopSessionException("TEST_WRITE_FAILED"); return Task.CompletedTask; }
        public Task DeleteAsync(CancellationToken token)
        { DeleteAttempts++; if (FailDelete) throw new DesktopSessionException("TEST_DELETE_FAILED"); Value = null; ReauthenticationRequired = false; return Task.CompletedTask; }
        public Task RequireReauthenticationAsync(CancellationToken token)
        {
            ReauthenticationRequired = true;
            Value = null;
            return Task.CompletedTask;
        }
    }
    private sealed class Protocol : IDesktopSessionProtocol
    {
        public int Logins, Refreshes, Logouts;
        public Func<CancellationToken, Task<DesktopIdentityTokens>> Login = _ => Task.FromResult(Tokens());
        public Func<string, string, CancellationToken, Task<DesktopIdentityTokens>> Refresh = (_, sub, _) => Task.FromResult(Tokens(sub, "new"));
        public Task<DesktopIdentityTokens> LoginAsync(CancellationToken token)
        { Logins++; return Login(token); }
        public Task<DesktopIdentityTokens> RefreshAsync(string refreshToken, string subject, CancellationToken token)
        { Interlocked.Increment(ref Refreshes); return Refresh(refreshToken, subject, token); }
        public Func<CancellationToken, Task> Logout = _ => Task.CompletedTask;
        public List<string> RevokedCredentials { get; } = [];
        public Func<string, CancellationToken, Task> Revoke = (_, _) => Task.CompletedTask;
        public Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken token)
        {
            RevokedCredentials.Add(refreshToken);
            return Revoke(refreshToken, token);
        }
        public Task LogoutAsync(CancellationToken token) { Logouts++; return Logout(token); }
    }
}
