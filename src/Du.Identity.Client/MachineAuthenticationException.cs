using System.Net;

namespace Du.Identity.Client;

/// <summary>端点状态与可安全公开的 OAuth 错误码。</summary>
public sealed class MachineAuthenticationException : Exception
{
    internal MachineAuthenticationException(string message, HttpStatusCode? statusCode = null,
        string? error = null, string? errorDescription = null) : base(message)
    {
        StatusCode = statusCode;
        Error = error;
        ErrorDescription = errorDescription;
    }

    public HttpStatusCode? StatusCode { get; }
    public string? Error { get; }
    public string? ErrorDescription { get; }
}
