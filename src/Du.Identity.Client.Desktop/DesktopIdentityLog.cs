using Microsoft.Extensions.Logging;

namespace Du.Identity.Client.Desktop;

// 库可能把协议对象作为日志参数；仅转发类别、级别和事件编号。
internal sealed class DesktopIdentityLog(Action<string>? write) : ILoggerFactory, ILoggerProvider
{
    public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();
    public ILogger CreateLogger(string categoryName) => new SafeLogger(write);
    public void Dispose() { }
    private sealed class SafeLogger(Action<string>? write) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) write?.Invoke($"DESKTOP_IDENTITY_PROTOCOL_EVENT level={(int)logLevel} event={eventId.Id}");
        }
    }
}
