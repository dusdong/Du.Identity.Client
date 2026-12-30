using Du.Identity.Client.Desktop;

if (args is not [var root, var operation, var failure])
    return 2;

var expectedRefresh = operation == "restore-rotated" ? "fixture-r2" : "fixture-r1";
var fixture = new Fixture
{
    RevocationFailure = failure == "offline",
    RemoteFailure = failure == "remote",
    Refresh = (refresh, subject, _) =>
    {
        if (refresh != expectedRefresh)
            throw new DesktopSessionException("FIXTURE_ROTATION_MISMATCH");
        Console.WriteLine("fixture:exchange=accepted");
        return Task.FromResult(Fixture.Tokens(refresh: "fixture-r2", subject: subject));
    },
};
var stage = "open";
void Boundary(string boundary)
{
    if (stage == "open")
        return;
    if (failure == "write" && boundary == "credential-written")
        throw new IOException("FIXTURE_WRITE_FAILED");
    if (failure == "revoke" && boundary == "state-staged")
        throw new IOException("FIXTURE_REVOCATION_FAILED");
    if (failure == "cleanup" && boundary == "revoked")
        throw new IOException("FIXTURE_CLEANUP_INTERRUPTED");
    if ((failure, boundary) is ("kill", "credential-written") or
        ("before-marker", "state-staged") or ("after-marker", "storage=exchange-pending"))
    {
        Console.WriteLine("fixture:kill-point=" + boundary);
        Console.Out.Flush();
        Thread.Sleep(Timeout.Infinite);
    }
}

Action<string> trace = value =>
{
    Console.WriteLine("event:" + value);
    if (value == "storage=exchange-pending") Boundary(value);
};
try
{
    using var storage = new PortableSessionStorage(new(root, Fixture.Installation, "fixture"), Fixture.Options, Fixture.Binding,
        operation == "init", trace, Boundary);
    await using var session = new PortableSession(fixture, storage, Console.Out, trace: trace);
    Console.WriteLine("ready");
    stage = "execute";
    return operation switch
    {
        "init" => await session.ExecuteAsync("login", default),
        "restore" or "restore-rotated" => await session.ExecuteAsync("restore", default),
        "logout" => await session.ExecuteAsync("logout", default),
        "hold" => Console.ReadLine() == "exit" ? 0 : 2,
        _ => 2,
    };
}
catch (DesktopSessionException error)
{
    Console.WriteLine("open=" + error.Code);
    return 4;
}
