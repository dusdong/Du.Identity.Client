using Du.Identity.Client.Desktop;

internal interface IDesktopConsoleSession
{
    Task<int> ExecuteAsync(string command, CancellationToken token);
}

internal sealed class DesktopConsole(DesktopOidcClient identity, TextWriter output) : IDesktopConsoleSession
{
    internal const int Cancelled = 130;

    private DesktopIdentityTokens? _tokens;

    public async Task<int> ExecuteAsync(string command, CancellationToken cancellationToken)
    {
        switch (command)
        {
            case "status":
                output.WriteLine(_tokens switch
                {
                    null => "session=empty",
                    { ExpiresAt: var expiry } when expiry <= DateTimeOffset.UtcNow => "session=access-expired",
                    _ => "session=active",
                });
                return 0;
            case "refresh" when _tokens is null:
                output.WriteLine("refresh=no-session");
                return 3;
            case "login" or "refresh" or "logout":
                break;
            default:
                output.WriteLine("command=invalid");
                return 2;
        }

        var previous = _tokens;
        _tokens = null;
        try
        {
            switch (command)
            {
                case "login":
                    _tokens = await identity.LoginAsync(cancellationToken);
                    output.WriteLine("login=accepted");
                    break;
                case "refresh":
                    _tokens = await identity.RefreshAsync(previous!.RefreshToken, previous.Subject, cancellationToken);
                    output.WriteLine("refresh=accepted");
                    break;
                case "logout":
                    output.WriteLine("logout:memory=cleared");
                    var accepted = false;
                    if (previous is null)
                        output.WriteLine("logout:refresh=no-credential");
                    else
                    {
                        try
                        {
                            await identity.RevokeRefreshTokenAsync(previous.RefreshToken, cancellationToken);
                            accepted = true;
                        }
                        catch (DesktopSessionException)
                        {
                            // 刷新撤销未确认时仍单独请求浏览器注销。
                        }
                        output.WriteLine(accepted ? "logout:refresh=accepted" : "logout:refresh=unconfirmed");
                    }
                    try { await identity.LogoutAsync(cancellationToken); }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        output.WriteLine("logout:remote=cancelled");
                        throw;
                    }
                    output.WriteLine("logout:remote=confirmed");
                    return previous is null ? 3 : accepted ? 0 : 4;
            }
            return 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            output.WriteLine("operation=cancelled");
            return Cancelled;
        }
        catch (OperationCanceledException)
        {
            output.WriteLine("operation=failed");
            return 4;
        }
        catch (DesktopSessionException error)
        {
            output.WriteLine(SessionError(error.Code));
            return 4;
        }
    }

    internal static string SessionError(string code) => code switch
    {
        "DESKTOP_IDENTITY_DISCOVERY_REJECTED" => "operation=discovery-rejected",
        "DESKTOP_IDENTITY_CALLBACK_UNAVAILABLE" => "operation=callback-unavailable",
        "DESKTOP_IDENTITY_BROWSER_TIMEOUT" => "operation=browser-timeout",
        "DESKTOP_IDENTITY_BROWSER_FAILED" => "operation=browser-failed",
        "DESKTOP_IDENTITY_LOGOUT_UNCONFIRMED" => "logout:remote=unconfirmed",
        "DESKTOP_IDENTITY_REAUTHENTICATION_REQUIRED" => "session=reauthentication-required",
        "DESKTOP_IDENTITY_CALLBACK_REJECTED" or "DESKTOP_IDENTITY_LOGIN_REJECTED" or
        "DESKTOP_IDENTITY_REFRESH_REJECTED" or "DESKTOP_IDENTITY_SUBJECT_CHANGED" or
        "DESKTOP_IDENTITY_TOKEN_RESPONSE_INVALID" => "operation=rejected",
        "DESKTOP_IDENTITY_ADMISSION_REJECTED" => "operation=admission-rejected",
        "DESKTOP_IDENTITY_SESSION_EXPIRED" or "DESKTOP_IDENTITY_RESTORE_REJECTED" => "session=expired",
        "PORTABLE_LOCAL_STORAGE_FAILED" or "PORTABLE_LOCAL_CONTEXT_INVALID" or
        "DESKTOP_IDENTITY_CLEANUP_INCOMPLETE" => "operation=storage-failed",
        _ => "operation=failed",
    };
}
