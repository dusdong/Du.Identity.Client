using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.Versioning;
using Du.Identity.Client.Desktop;
using Xunit.Abstractions;

public sealed class PortableSessionTests(ITestOutputHelper output)
{
    [Fact]
    public async Task EmptyProfileDoesNotReportRevocationOrBrowserSuccess()
    {
        using var root = new Context();
        using var storage = root.Open(initialize: true);
        var fixture = new Fixture();
        using var output = new StringWriter();
        await using var session = new PortableSession(fixture, storage, output);
        Assert.Equal(3, await session.ExecuteAsync("logout", default));
        Assert.Contains("logout:refresh=no-credential", output.ToString());
        Assert.Contains("logout:remote=skipped", output.ToString());
        Assert.Null(fixture.Revoked);
    }

    [Theory]
    [InlineData("reauthenticate", true, false)]
    [InlineData("switch", false, false)]
    [InlineData("switch", true, true)]
    public async Task ExplicitIntentControlsWhichSubjectCanReopen(string command, bool allow, bool accepted)
    {
        using var root = new Context();
        var fixture = new Fixture();
        using (var storage = root.Open(initialize: true))
        {
            await using var session = new PortableSession(fixture, storage, TextWriter.Null);
            await session.LoginAsync();
            Assert.Equal(0, await session.ExecuteAsync("reauthenticate", default));
            if (!allow) await session.ExecuteAsync("admission deny", default);
            fixture.Login = _ => Task.FromResult(Fixture.Tokens(subject: "fixture-b"));
            Assert.Equal(accepted ? 0 : 4, await session.ExecuteAsync(command, default));
            Assert.Equal(accepted, session.IsAuthenticated);
        }
        using var reopened = root.Open(initialize: false);
        Assert.Equal(accepted ? "fixture-b" : null, (await reopened.ReadAsync(default))?.Subject);
    }

    [Fact]
    public async Task DisconnectedRevocationStillClearsLocalStateAndConfirmsBrowser()
    {
        using var root = new Context();
        await Run(root, "init", "none", 0, "login=accepted");
        await Run(root, "logout", "offline", 4, "logout:persistent=revoked", "logout:material=cleared",
            "logout:refresh=unconfirmed", "logout:remote=confirmed");
        await Run(root, "restore", "none", 3, "restore=no-session");
    }

    [Theory]
    [InlineData("login")]
    [InlineData("refresh")]
    [InlineData("restore")]
    public async Task AdmissionRejectionPreventsPublication(string operation)
    {
        using var root = new Context();
        var fixture = new Fixture { Login = _ => Task.FromResult(Fixture.Tokens(expires: DateTimeOffset.UtcNow.AddSeconds(20))) };
        var events = new List<string>();
        var admitted = operation != "login";
        using (var storage = root.Open(initialize: true, trace: events.Add))
        {
            await using var early = new PortableSession(fixture, storage, TextWriter.Null, _ => admitted, trace: events.Add);
            if (operation == "login")
            {
                Assert.Equal("DESKTOP_IDENTITY_ADMISSION_REJECTED",
                    (await Assert.ThrowsAsync<DesktopSessionException>(() => early.LoginAsync())).Code);
            }
            else
            {
                await early.LoginAsync();
                AssertAfter(events, "login:protocol=accepted", "login:admission=accepted", "storage=committed", "session=published");
                events.Clear();
                if (operation == "refresh")
                {
                    admitted = false;
                    Assert.Equal("DESKTOP_IDENTITY_ADMISSION_REJECTED",
                        (await Assert.ThrowsAsync<DesktopSessionException>(() => early.GetAccessTokenAsync())).Code);
                }
            }
            if (operation != "restore")
                Assert.False(early.IsAuthenticated);
        }
        using var reopened = root.Open(trace: events.Add);
        await using var later = new PortableSession(fixture, reopened, TextWriter.Null, _ => false, trace: events.Add);
        if (operation == "restore")
        {
            Assert.Equal("DESKTOP_IDENTITY_ADMISSION_REJECTED",
                (await Assert.ThrowsAsync<DesktopSessionException>(() => later.RestoreAsync())).Code);
        }
        Assert.False(later.IsAuthenticated);
        AssertAfter(events, operation + ":protocol=accepted", operation + ":admission=rejected", "storage=revoked");
        Assert.DoesNotContain("storage=committed", events);
        Assert.DoesNotContain("session=published", events);
        Assert.Null(await reopened.ReadAsync(default));
    }

    [Fact]
    public async Task RefreshCoalescesShortLivedResultWhenFirstWaiterCancels()
    {
        using var root = new Context();
        var clock = new Clock();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var complete = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        var fixture = new Fixture
        {
            Login = _ => Task.FromResult(Fixture.Tokens(expires: clock.Now.AddMinutes(1))),
            Refresh = (_, _, _) => { entered.SetResult(); return complete.Task; },
        };
        using var cancellation = new CancellationTokenSource();
        using var storage = root.Open(initialize: true);
        await using var session = new PortableSession(fixture, storage, TextWriter.Null, time: clock);
        await session.LoginAsync();
        var first = session.GetAccessTokenAsync(cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var others = Enumerable.Range(0, 10).Select(_ => session.GetAccessTokenAsync()).ToArray();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        complete.SetResult(Fixture.Tokens(refresh: "fixture-r2", expires: clock.Now.AddMinutes(1)));
        Assert.All(await Task.WhenAll(others), token => Assert.Equal("fixture-access", token));
        Assert.Equal(1, fixture.Exchanges);
        Assert.Equal("fixture-r2", (await storage.ReadAsync(default))?.RefreshToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LateExchangeCannotPublishOrClearNewGeneration(bool newLogin)
    {
        using var root = new Context();
        var clock = new Clock();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var complete = new TaskCompletionSource<DesktopIdentityTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
        var fixture = new Fixture
        {
            Login = _ => Task.FromResult(Fixture.Tokens(expires: clock.Now.AddMinutes(1))),
            Refresh = (_, _, _) => { entered.SetResult(); return complete.Task; },
        };
        using var storage = root.Open(initialize: true);
        await using var session = new PortableSession(fixture, storage, TextWriter.Null, time: clock);
        await session.LoginAsync();
        var stale = session.GetAccessTokenAsync();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        if (newLogin)
        {
            fixture.Login = _ => Task.FromResult(Fixture.Tokens(subject: "fixture-next-user", refresh: "fixture-r3"));
            await session.LoginAsync();
        }
        else
        {
            var logout = session.LogoutAsync();
            Assert.False(session.IsAuthenticated);
            complete.SetResult(Fixture.Tokens(refresh: "fixture-r2"));
            Assert.True((await logout.WaitAsync(TimeSpan.FromSeconds(5))).Complete);
            Assert.Equal("fixture-r2", fixture.Revoked);
        }
        if (newLogin) complete.SetResult(Fixture.Tokens(refresh: "fixture-r2"));
        Assert.Equal("DESKTOP_IDENTITY_SESSION_CHANGED", (await Assert.ThrowsAsync<DesktopSessionException>(() => stale)).Code);
        Assert.Equal(newLogin ? "fixture-next-user" : null, (await storage.ReadAsync(default))?.Subject);
        Assert.Equal(newLogin, session.IsAuthenticated);
    }

    [Fact]
    public async Task ThresholdAndAbsoluteExpirySurviveRotationAndRestore()
    {
        using var root = new Context();
        var clock = new Clock();
        var expiration = clock.Now.AddHours(8);
        var fixture = new Fixture { Login = _ => Task.FromResult(Fixture.Tokens(expires: clock.Now.AddMinutes(2))) };
        using (var storage = root.Open(initialize: true))
        {
            await using var early = new PortableSession(fixture, storage, TextWriter.Null, time: clock);
            await early.LoginAsync();
            var started = await storage.ReadAsync(default);
            Assert.Equal(expiration, started?.AbsoluteExpiry);
            clock.Now = clock.Now.AddMinutes(1).AddTicks(-1);
            Assert.NotNull(await early.GetAccessTokenAsync());
            Assert.Equal(0, fixture.Exchanges);
            clock.Now = clock.Now.AddTicks(1);
            Assert.NotNull(await early.GetAccessTokenAsync());
            Assert.Equal(1, fixture.Exchanges);
            Assert.Equal(expiration, (await storage.ReadAsync(default))?.AbsoluteExpiry);
        }
        using var reopened = root.Open();
        await using var later = new PortableSession(fixture, reopened, TextWriter.Null, time: clock);
        await later.RestoreAsync();
        Assert.Equal(2, fixture.Exchanges);
        Assert.Equal(expiration, (await reopened.ReadAsync(default))?.AbsoluteExpiry);
        clock.Now = expiration;
        Assert.Equal("DESKTOP_IDENTITY_SESSION_EXPIRED",
            (await Assert.ThrowsAsync<DesktopSessionException>(() => later.GetAccessTokenAsync())).Code);
        Assert.Equal(2, fixture.Exchanges);
        Assert.Null(await reopened.ReadAsync(default));
    }

    [Fact]
    public async Task CancellationBeforeExchangePreservesAndNetworkFailureRevokes()
    {
        using var root = new Context();
        var clock = new Clock();
        var fixture = new Fixture
        {
            Login = _ => Task.FromResult(Fixture.Tokens(expires: clock.Now.AddMinutes(1))),
            Refresh = (_, _, _) => throw new DesktopSessionException("FIXTURE_NETWORK_UNAVAILABLE"),
        };
        using var storage = root.Open(initialize: true);
        await using var session = new PortableSession(fixture, storage, TextWriter.Null, time: clock);
        await session.LoginAsync();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await session.GetAccessTokenAsync(cancelled.Token));
        Assert.Equal(0, fixture.Exchanges);
        Assert.Equal("fixture-r1", (await storage.ReadAsync(default))?.RefreshToken);
        Assert.Equal("FIXTURE_NETWORK_UNAVAILABLE",
            (await Assert.ThrowsAsync<DesktopSessionException>(() => session.GetAccessTokenAsync())).Code);
        Assert.False(session.IsAuthenticated);
        Assert.Null(await storage.ReadAsync(default));
        Assert.Equal(1, fixture.Exchanges);
    }

    [Fact]
    public async Task CancellationAfterConfirmedRestoreExchangeRequiresReauthentication()
    {
        using var root = new Context();
        var fixture = new Fixture();
        await Seed(root, fixture);
        using var cancellation = new CancellationTokenSource();
        fixture.Refresh = (_, _, _) =>
        {
            cancellation.Cancel();
            return Task.FromResult(Fixture.Tokens("fixture-r2"));
        };
        using (var storage = root.Open())
        {
            await using var session = new PortableSession(fixture, storage, TextWriter.Null);
            Assert.Equal("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED",
                (await Assert.ThrowsAsync<DesktopSessionException>(() => session.RestoreAsync(cancellation.Token))).Code);
            Assert.False(session.IsAuthenticated);
        }
        using var reopened = root.Open();
        Assert.Equal("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED",
            (await Assert.ThrowsAsync<DesktopSessionException>(() => reopened.ReadAsync(default))).Code);
        Assert.Equal(1, fixture.Exchanges);
    }

    [Theory]
    [InlineData("missing-key")]
    [InlineData("record-damaged")]
    [InlineData("profile")]
    [InlineData("other-install")]
    [InlineData("other-issuer")]
    [InlineData("other-client")]
    [InlineData("directory-access")]
    [InlineData("wide-directory")]
    [InlineData("wide-file")]
    public async Task InvalidContextNeverExchangesOrRecreatesKey(string fault)
    {
        using var root = new Context();
        var fixture = new Fixture();
        await Seed(root, fixture);
        var key = Path.Combine(root.Path, "key");
        var file = Path.Combine(root.Path, "credential");
        var binding = root.Binding;
        var options = Fixture.Options;
        Action? revert = null;

        switch (fault)
        {
            case "missing-key": File.Delete(key); break;
            case "record-damaged": File.WriteAllBytes(file, new byte[45]); break;
            case "profile": binding = binding with { Profile = "fixture-other" }; break;
            case "other-install": binding = binding with { InstallationId = Guid.NewGuid() }; break;
            case "other-issuer": options = ChangeIdentity("https://other.example/", options.ClientId); break;
            case "other-client": options = ChangeIdentity(options.Issuer, "other-client"); break;
            case "directory-access": revert = SetFaultyAccess(root.Path, directory: true, deny: true); break;
            case "wide-directory": revert = SetFaultyAccess(root.Path, directory: true, deny: false); break;
            case "wide-file": revert = SetFaultyAccess(file, directory: false, deny: false); break;
        }

        try
        {
            await Assert.ThrowsAsync<DesktopSessionException>(async () =>
            {
                using var storage = new PortableSessionStorage(binding, options, Fixture.Binding, false);
                await using var session = new PortableSession(fixture, storage, TextWriter.Null);
                await session.RestoreAsync();
            });
            Assert.Equal(0, fixture.Exchanges);
            if (fault == "missing-key")
                Assert.False(File.Exists(key));
        }
        finally { revert?.Invoke(); }
    }

    [Fact]
    public async Task NewContextRefusesToOverwriteExistingDirectoryAndDoesNotContainPlaintext()
    {
        using var root = new Context();
        await Seed(root, new Fixture());
        var record = Path.Combine(root.Path, "credential");
        var before = File.ReadAllBytes(record);
        Assert.DoesNotContain("fixture-r1", System.Text.Encoding.UTF8.GetString(before));
        Assert.DoesNotContain("fixture-user", System.Text.Encoding.UTF8.GetString(before));
        Assert.Throws<DesktopSessionException>(() => root.Open(initialize: true));
        Assert.Equal(before, File.ReadAllBytes(record));

        if (OperatingSystem.IsWindows())
            AssertWindowsPrivate(root.Path, record);
        else
        {
            Assert.Equal((UnixFileMode)448, File.GetUnixFileMode(root.Path));
            Assert.Equal((UnixFileMode)384, File.GetUnixFileMode(record));
        }
    }

    [Fact]
    public async Task ProcessesRestoreRotateHoldLeaseAndReopenAfterFullLogout()
    {
        using var root = new Context();
        await Run(root, "init", "none", 0, "login=accepted");
        var opened = await Run(root, "restore", "none", 0, "restore=accepted");
        AssertAfter(opened, "event:storage=read-active", "fixture:exchange=accepted", "event:restore:admission=accepted",
            "event:storage=committed", "restore=accepted");
        using (var owner = ProcessFor(root, "hold", "none"))
        {
            try
            {
                Assert.Equal("ready", await owner.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15)));
                await Run(root, "restore-rotated", "none", 4, "open=PORTABLE_LOCAL_LEASE_UNAVAILABLE");
                using var otherProfile = new Context();
                await Run(otherProfile, "init", "none", 0, "login=accepted");
                await owner.StandardInput.WriteLineAsync("exit");
                await owner.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
                Assert.Equal(0, owner.ExitCode);
            }
            finally { await StopIfRunning(owner); }
        }
        await Run(root, "restore-rotated", "none", 0, "restore=accepted");
        await Run(root, "logout", "none", 0, "logout:memory=cleared", "logout:persistent=revoked",
            "logout:material=cleared", "logout:refresh=accepted", "logout:remote=confirmed");
        Assert.False(File.Exists(Path.Combine(root.Path, "credential")));
        var empty = await Run(root, "restore", "none", 3, "restore=no-session");
        Assert.DoesNotContain("fixture:exchange=accepted", empty);
    }

    [Theory]
    [InlineData("write")]
    [InlineData("kill")]
    [InlineData("before-marker")]
    [InlineData("after-marker")]
    public async Task ReopeningDependsOnCommittedExchangeMarker(string failure)
    {
        using var root = new Context();
        await Run(root, "init", "none", 0, "login=accepted");
        if (failure == "write")
        {
            var failed = await Run(root, "restore", "write", 4, "fixture:exchange=accepted", "session=reauthentication-required");
            Assert.DoesNotContain("restore=accepted", failed);
        }
        else
        {
            var point = failure switch
            {
                "before-marker" => "state-staged",
                "after-marker" => "storage=exchange-pending",
                _ => "credential-written",
            };
            using var interrupted = ProcessFor(root, "restore", failure);
            var lines = new List<string>();
            try
            {
                do
                {
                    lines.Add(await interrupted.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15)) ??
                        throw new IOException("Fixture ended before interrupt."));
                } while (lines[^1] != "fixture:kill-point=" + point);
            }
            finally { await StopIfRunning(interrupted); }
            Assert.NotEqual(0, interrupted.ExitCode);
            Assert.Equal(failure == "kill", lines.Contains("fixture:exchange=accepted"));
            Assert.DoesNotContain("event:session=published", lines);
            output.WriteLine($"restore/{failure} pid={interrupted.Id} reached={point} exit={interrupted.ExitCode}");
        }
        if (failure == "before-marker")
        {
            await Run(root, "restore", "none", 0, "event:storage=read-active", "fixture:exchange=accepted", "restore=accepted");
            return;
        }
        var reopened = await Run(root, "restore", "none", 4, "session=reauthentication-required",
            failure == "write" ? "event:storage=read-reauthenticate" : "event:storage=read-exchangepending");
        Assert.DoesNotContain("fixture:exchange=accepted", reopened);
    }

    [Theory]
    [InlineData("cleanup", "revoked", "incomplete", "confirmed", 3)]
    [InlineData("revoke", "unconfirmed", "incomplete", "confirmed", 0)]
    [InlineData("remote", "revoked", "cleared", "unconfirmed", 3)]
    public async Task LogoutReportsIndependentDurableMaterialAndRemoteResults(string fault, string persistent,
        string material, string remote, int restore)
    {
        using var root = new Context();
        await Run(root, "init", "none", 0, "login=accepted");
        await Run(root, "logout", fault, 4, "logout:memory=cleared", "logout:persistent=" + persistent,
            "logout:material=" + material, "logout:remote=" + remote);
        Assert.Equal(material == "incomplete", File.Exists(Path.Combine(root.Path, "credential")));
        var reopened = await Run(root, "restore", "none", restore, restore == 3 ? "restore=no-session" : "restore=accepted");
        Assert.Equal(restore == 0, reopened.Contains("fixture:exchange=accepted"));
    }

    [Fact]
    public async Task UnreadableSignOutTargetIsPreservedAcrossReopen()
    {
        using var root = new Context();
        await Seed(root, new Fixture());
        var path = Path.Combine(root.Path, "credential");
        var damaged = File.ReadAllBytes(path);
        damaged[^1] ^= 1;
        File.WriteAllBytes(path, damaged);
        var state = File.ReadAllBytes(Path.Combine(root.Path, "state"));
        var lines = await Run(root, "logout", "none", 4, "logout:memory=cleared", "logout:persistent=unconfirmed",
            "logout:material=incomplete", "logout:refresh=unconfirmed", "logout:remote=skipped");
        Assert.DoesNotContain("event:storage=revoked", lines);
        Assert.Equal(damaged, File.ReadAllBytes(path));
        Assert.Equal(state, File.ReadAllBytes(Path.Combine(root.Path, "state")));
        using var reopened = root.Open();
        await Assert.ThrowsAsync<DesktopSessionException>(() => reopened.ReadAsync(default));
    }

    [Fact]
    public async Task NewInstanceAtSameAuthorityCannotReadOrReplacePreviousSession()
    {
        using var root = new Context();
        await Seed(root, new Fixture());
        foreach (var binding in new[]
        {
            Fixture.Binding with { InstanceId = Guid.NewGuid() },
            Fixture.Binding with { DecisionId = Guid.NewGuid() },
            Fixture.Binding with { LeafSha256 = new string('c', 64) },
            Fixture.Binding with { RegistrationSha256 = new string('d', 64) },
        })
            Assert.Throws<DesktopSessionException>(() => new PortableSessionStorage(root.Binding, Fixture.Options, binding, false));

        using var reopened = root.Open();
        Assert.True((await reopened.ReadAsync(default))?.RefreshToken == "fixture-r1");
    }

    private static async Task Seed(Context root, Fixture fixture)
    {
        using var storage = root.Open(initialize: true);
        await using var session = new PortableSession(fixture, storage, TextWriter.Null);
        await session.LoginAsync();
    }

    private static DesktopOidcOptions ChangeIdentity(string issuer, string client) => new()
    {
        Issuer = issuer, ClientId = client, Scope = Fixture.Options.Scope,
        AuthorizeEndpoint = issuer + "connect/authorize", TokenEndpoint = issuer + "connect/token",
        RevocationEndpoint = issuer + "connect/revocation",
        EndSessionEndpoint = issuer + "connect/logout", RedirectUri = Fixture.Options.RedirectUri,
        PostLogoutRedirectUri = Fixture.Options.PostLogoutRedirectUri,
    };

    private static Process ProcessFor(Context root, string verb, string fault)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        info.ArgumentList.Add(typeof(Fixture).Assembly.Location);
        info.ArgumentList.Add(root.Path);
        info.ArgumentList.Add(verb);
        info.ArgumentList.Add(fault);
        return Process.Start(info) ?? throw new IOException("Fixture process unavailable.");
    }

    private async Task<string[]> Run(Context root, string verb, string fault, int exit, params string[] expected)
    {
        using var process = ProcessFor(root, verb, fault);
        try
        {
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
            Assert.Empty(await stderr);
            var lines = (await stdout).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
            Assert.True(process.ExitCode == exit, $"Exit {process.ExitCode}. Output {string.Join(", ", lines)}");
            Assert.All(expected, line => Assert.Contains(line, lines));
            output.WriteLine($"{verb}/{fault} pid={process.Id} exit={process.ExitCode} {string.Join(" ", lines)}");
            return lines;
        }
        finally { await StopIfRunning(process); }
    }

    private static async Task StopIfRunning(Process process)
    {
        if (!process.HasExited)
            process.Kill(entireProcessTree: true);
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
    }

    private static void AssertAfter(IReadOnlyList<string> events, params string[] expected)
    {
        var remainder = events.AsEnumerable();
        foreach (var value in expected)
        {
            remainder = remainder.SkipWhile(item => item != value).ToArray();
            Assert.True(remainder.Any(), "Absent or out of order: " + value);
            remainder = remainder.Skip(1);
        }
    }

    private static Action SetFaultyAccess(string path, bool directory, bool deny)
    {
        if (OperatingSystem.IsWindows())
            return AlterWindowsAcl(path, directory, deny);
        var previous = File.GetUnixFileMode(path);
        File.SetUnixFileMode(path, deny ? UnixFileMode.None : previous | UnixFileMode.OtherRead);
        return () =>
        {
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(path, previous);
        };
    }

    [SupportedOSPlatform("windows")]
    private static Action AlterWindowsAcl(string path, bool directory, bool deny)
    {
        FileSystemSecurity Read() => directory ? new DirectoryInfo(path).GetAccessControl() : new FileInfo(path).GetAccessControl();
        void Write(FileSystemSecurity acl)
        {
            if (directory)
                new DirectoryInfo(path).SetAccessControl((DirectorySecurity)acl);
            else
                new FileInfo(path).SetAccessControl((FileSecurity)acl);
        }
        var changed = Read();
        using var identity = WindowsIdentity.GetCurrent();
        var sid = deny ? identity.User! : new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        var injected = new FileSystemAccessRule(sid, FileSystemRights.ReadData,
            deny ? AccessControlType.Deny : AccessControlType.Allow);
        changed.AddAccessRule(injected);
        Write(changed);
        return () =>
        {
            changed.RemoveAccessRuleSpecific(injected);
            Write(changed);
        };
    }

    [SupportedOSPlatform("windows")]
    private static void AssertWindowsPrivate(string directory, string file)
    {
        using var identity = WindowsIdentity.GetCurrent();
        Assert.All(new FileSystemSecurity[] { new DirectoryInfo(directory).GetAccessControl(), new FileInfo(file).GetAccessControl() },
            acl =>
            {
                Assert.Equal(identity.User, acl.GetOwner(typeof(SecurityIdentifier)));
                var rules = acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).OfType<FileSystemAccessRule>();
                Assert.NotEmpty(rules);
                Assert.All(rules, rule => Assert.Equal(identity.User, rule.IdentityReference));
            });
    }

    private sealed class Context : IDisposable
    {
        private readonly string _parent = Directory.CreateTempSubdirectory("desktop-sample-tests-").FullName;
        internal string Path => System.IO.Path.Combine(_parent, "new");
        internal PortableContext Binding => new(Path, Fixture.Installation, "fixture");

        internal Context()
        {
            // macOS 的 TMPDIR 有时通过 /var 符号链接暴露，按实际路径创建样例根。
            if (OperatingSystem.IsMacOS() && _parent.StartsWith("/var/", StringComparison.Ordinal))
                _parent = "/private" + _parent;
            if (OperatingSystem.IsWindows())
            {
                var info = new DirectoryInfo(_parent);
                var acl = new DirectorySecurity();
                using var identity = WindowsIdentity.GetCurrent();
                acl.SetOwner(identity.User!);
                acl.SetAccessRuleProtection(true, false);
                acl.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                info.SetAccessControl(acl);
            }
        }

        internal PortableSessionStorage Open(bool initialize = false, Action<string>? trace = null) =>
            new(Binding, Fixture.Options, Fixture.Binding, initialize, trace);

        public void Dispose() => Directory.Delete(_parent, recursive: true);
    }

    private sealed class Clock : TimeProvider
    {
        internal DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
