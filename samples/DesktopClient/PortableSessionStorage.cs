using System.Security.Cryptography;
using System.Text.Json;
using Du.Identity.Client.Desktop;

internal sealed record PortableContext(string Root, Guid InstallationId, string Profile);

internal sealed class PortableSessionStorage : IDesktopSessionStorage, IDisposable
{
    private const int KeyLength = 32;
    private const int HeaderLength = 28;
    private const int MaximumPlaintext = 256 * 1024;
    private const string OpenError = "PORTABLE_LOCAL_CONTEXT_INVALID";
    private static readonly JsonSerializerOptions Json = new()
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    private readonly string _root;
    private readonly byte[] _binding;
    private readonly FileStream _lease;
    private readonly Action<string>? _trace;
    private readonly Action<string>? _boundary;
    private readonly object _gate = new();

    internal PortableSessionStorage(PortableContext context, DesktopOidcOptions identity, DesktopBinding binding, bool initialize,
        Action<string>? trace = null, Action<string>? boundary = null)
    {
        if (context.InstallationId == Guid.Empty || context.Profile is not { Length: > 0 and <= 100 } ||
            !context.Profile.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-') ||
            !Path.IsPathFullyQualified(context.Root))
            throw Failure(OpenError);

        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(context.Root));
        if (Path.GetDirectoryName(_root) is null)
            throw Failure(OpenError);

        _trace = trace;
        _boundary = boundary;
        _binding = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Version = 2, Backend = "PortableLocal", binding, Root = _root, context.InstallationId, context.Profile,
            identity.Issuer, identity.ClientId, identity.Scope,
        });

        try
        {
            if (initialize)
            {
                PortableFileProtection.CreateDirectory(_root);
                _lease = PortableFileProtection.CreateFile(At("lease"));
            }
            else
            {
                PortableFileProtection.RequirePath(_root);
                PortableFileProtection.Require(At("lease"), directory: false);
                try { _lease = new FileStream(At("lease"), FileMode.Open, FileAccess.ReadWrite, FileShare.None); }
                catch (IOException) { throw Failure("PORTABLE_LOCAL_LEASE_UNAVAILABLE"); }
            }

            try
            {
                if (initialize)
                {
                    var key = RandomNumberGenerator.GetBytes(KeyLength);
                    try
                    {
                        using var file = PortableFileProtection.CreateFile(At("key"));
                        file.Write(key);
                        file.Flush(flushToDisk: true);
                    }
                    finally { CryptographicOperations.ZeroMemory(key); }
                    WriteState(new(SessionState.Empty));
                }
                _ = ReadState();
            }
            catch
            {
                _lease.Dispose();
                throw;
            }
        }
        catch (Exception error) when (IsStorageFailure(error))
        {
            throw Failure(OpenError);
        }
    }

    public Task<DesktopSessionCredential?> ReadAsync(CancellationToken token) => Task.FromResult(Access(token, () =>
    {
        var state = ReadState();
        _trace?.Invoke("storage=read-" + state.State.ToString().ToLowerInvariant());
        return state.State switch
        {
            SessionState.Active => ReadCredential(state),
            SessionState.ExchangePending or SessionState.Reauthenticate =>
                throw Failure("DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED"),
            _ => null,
        };
    }));

    public Task PrepareLoginAsync(CancellationToken token) => Change(token, () =>
    {
        _ = ReadState();
        Revoke(SessionState.Empty);
    });

    internal void BeginExchange(string refreshToken, string subject, CancellationToken token) => Access(token, () =>
    {
        var current = ReadState();
        if (current.State != SessionState.Active)
            throw Failure("DESKTOP_IDENTITY_SESSION_CHANGED");
        var credential = ReadCredential(current);
        if (credential.Subject != subject || credential.RefreshToken != refreshToken)
            throw Failure("DESKTOP_IDENTITY_SESSION_CHANGED");
        token.ThrowIfCancellationRequested();
        WriteState(new(SessionState.ExchangePending));
        _trace?.Invoke("storage=exchange-pending");
        return true;
    });

    public Task WriteAsync(DesktopSessionCredential value, CancellationToken token) => Change(token, () =>
    {
        var current = ReadState();
        if (current.State is not (SessionState.Empty or SessionState.ExchangePending))
            throw Failure("DESKTOP_IDENTITY_SESSION_CHANGED");

        ValidateCredential(value);
        var digest = WritePacket("credential", value);
        _boundary?.Invoke("credential-written");
        token.ThrowIfCancellationRequested();
        WriteState(new(SessionState.Active, digest));
        _trace?.Invoke("storage=committed");
    });

    public Task DeleteAsync(CancellationToken token) => Change(token, () => Revoke(SessionState.Empty));

    public Task RequireReauthenticationAsync(CancellationToken token) =>
        Change(token, () => Revoke(SessionState.Reauthenticate));

    internal bool RevocationConfirmed { get; private set; }
    internal bool MaterialCleared { get; private set; }

    internal void StartLogoutObservation()
    {
        RevocationConfirmed = false;
        MaterialCleared = false;
    }

    private void Revoke(SessionState desired)
    {
        var state = ReadState();
        // 先认证拟清理对象，清理的成败不改变已完成持久撤销。
        WriteState(new(desired));
        RevocationConfirmed = true;
        _trace?.Invoke("storage=revoked");
        _boundary?.Invoke("revoked");
        if (Exists(At("credential")))
        {
            ValidateCredential(ReadPacket<DesktopSessionCredential>("credential", state.CredentialHash));
            File.Delete(At("credential"));
        }
        // 只清理由当前格式和上下文认证的中断材料。
        if (Exists(At("credential.next")))
        {
            ValidateCredential(ReadPacket<DesktopSessionCredential>("credential", fileName: "credential.next"));
            File.Delete(At("credential.next"));
        }
        MaterialCleared = true;
        _trace?.Invoke("storage=material-cleared");
    }

    private T Access<T>(CancellationToken token, Func<T> action)
    {
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            try { return action(); }
            catch (Exception error) when (IsStorageFailure(error)) { throw Failure("PORTABLE_LOCAL_STORAGE_FAILED"); }
        }
    }

    private Task Change(CancellationToken token, Action action)
    {
        Access(token, () => { action(); return true; });
        return Task.CompletedTask;
    }

    private StateRecord ReadState()
    {
        var state = ReadPacket<StateRecord>("state");
        if (!Enum.IsDefined(state.State) ||
            (state.State == SessionState.Active ? state.CredentialHash is not { Length: 64 } : state.CredentialHash is not null))
            throw Failure(OpenError);
        return state;
    }

    private DesktopSessionCredential ReadCredential(StateRecord state)
    {
        var value = ReadPacket<DesktopSessionCredential>("credential", state.CredentialHash);
        ValidateCredential(value);
        return value;
    }

    private static void ValidateCredential(DesktopSessionCredential value)
    {
        if (value.Subject is not { Length: > 0 and <= 200 } ||
            value.RefreshToken is not { Length: > 0 and <= 32768 } || value.AbsoluteExpiry == default)
            throw Failure(OpenError);
    }

    private void WriteState(StateRecord state) => WritePacket("state", state);

    private string WritePacket<T>(string purpose, T value)
    {
        PortableFileProtection.RequirePath(_root);
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(value, Json);
        try
        {
            if (plaintext.Length > MaximumPlaintext)
                throw Failure(OpenError);
            var packet = new byte[HeaderLength + plaintext.Length];
            var nonce = packet.AsSpan(0, 12);
            RandomNumberGenerator.Fill(nonce);
            var key = ReadKey();
            try
            {
                using var cipher = new AesGcm(key, 16);
                cipher.Encrypt(nonce, plaintext, packet.AsSpan(HeaderLength), packet.AsSpan(12, 16), Aad(purpose));
            }
            finally { CryptographicOperations.ZeroMemory(key); }

            var nextName = purpose + ".next";
            var next = At(nextName);
            if (Exists(next))
            {
                // 能认证的上次写入暂存是本上下文归属，可重试覆盖。
                _ = ReadPacket<T>(purpose, fileName: nextName);
                File.Delete(next);
            }
            var path = At(purpose);
            if (Exists(path))
                PortableFileProtection.Require(path, directory: false);
            using (var stream = PortableFileProtection.CreateFile(next))
            {
                stream.Write(packet);
                stream.Flush(flushToDisk: true);
            }
            _boundary?.Invoke(purpose + "-staged");
            File.Move(next, path, overwrite: true);
            return Convert.ToHexString(SHA256.HashData(packet));
        }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    private T ReadPacket<T>(string purpose, string? expectedHash = null, string? fileName = null)
    {
        PortableFileProtection.RequirePath(_root);
        var packet = ReadBounded(At(fileName ?? purpose), HeaderLength + 1, HeaderLength + MaximumPlaintext);
        if (expectedHash is not null && expectedHash != Convert.ToHexString(SHA256.HashData(packet)))
            throw Failure(OpenError);
        var plaintext = new byte[packet.Length - HeaderLength];
        try
        {
            var key = ReadKey();
            try
            {
                using var cipher = new AesGcm(key, 16);
                cipher.Decrypt(packet.AsSpan(0, 12), packet.AsSpan(HeaderLength), packet.AsSpan(12, 16), plaintext, Aad(purpose));
            }
            finally { CryptographicOperations.ZeroMemory(key); }
            return JsonSerializer.Deserialize<T>(plaintext, Json) ?? throw Failure(OpenError);
        }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    private byte[] ReadKey() => ReadBounded(At("key"), KeyLength, KeyLength);

    private static byte[] ReadBounded(string path, int minimum, int maximum)
    {
        PortableFileProtection.Require(path, directory: false);
        using var stream = File.OpenRead(path);
        if (stream.Length < minimum || stream.Length > maximum)
            throw Failure(OpenError);
        var bytes = new byte[(int)stream.Length];
        try
        {
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1)
                throw Failure(OpenError);
            return bytes;
        }
        catch { CryptographicOperations.ZeroMemory(bytes); throw; }
    }

    private byte[] Aad(string purpose) => [.. _binding, 0, .. System.Text.Encoding.UTF8.GetBytes(purpose)];
    private string At(string name) => Path.Combine(_root, name);

    private static bool Exists(string path)
    {
        try { _ = File.GetAttributes(path); return true; }
        catch (FileNotFoundException) { return false; }
    }

    private static bool IsStorageFailure(Exception error) =>
        error is IOException or UnauthorizedAccessException or CryptographicException or JsonException
            or PlatformNotSupportedException or EntryPointNotFoundException;

    private static DesktopSessionException Failure(string code) => new(code);
    public void Dispose() => _lease.Dispose();

    private enum SessionState { Empty, Active, ExchangePending, Reauthenticate }
    private sealed record StateRecord(SessionState State, string? CredentialHash = null);
}
