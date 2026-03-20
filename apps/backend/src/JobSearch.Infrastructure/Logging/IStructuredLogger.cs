namespace JobSearch.Infrastructure.Logging;

/// <summary>
/// Non-generic base interface for structured logging.
/// </summary>
public interface IStructuredLogger
{
    void LogTraceEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    void LogDebugEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    void LogInformationEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    void LogWarningEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    void LogErrorEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    void LogErrorEvent(Exception exception, string moduleName, string eventName, params (string Key, object? Value)[] properties);
    void LogCriticalEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    void LogCriticalEvent(Exception exception, string moduleName, string eventName, params (string Key, object? Value)[] properties);
}

/// <summary>
/// Generic interface for structured logging with category type.
/// </summary>
public interface IStructuredLogger<T> : IStructuredLogger
{
    new void LogTraceEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    new void LogDebugEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    new void LogInformationEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    new void LogWarningEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    new void LogErrorEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    new void LogErrorEvent(Exception exception, string moduleName, string eventName, params (string Key, object? Value)[] properties);
    new void LogCriticalEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties);
    new void LogCriticalEvent(Exception exception, string moduleName, string eventName, params (string Key, object? Value)[] properties);
}
