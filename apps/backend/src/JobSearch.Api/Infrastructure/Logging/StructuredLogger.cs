using JobSearch.Api.Interfaces;
using Microsoft.Extensions.Logging;

namespace JobSearch.Api.Infrastructure.Logging;

public class StructuredLogger<T>(ILogger<T> logger) : IStructuredLogger<T>
{
    private readonly ILogger<T> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public void LogTraceEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties) =>
        LogEvent(moduleName, eventName, LogLevel.Trace, properties);

    public void LogDebugEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties) =>
        LogEvent(moduleName, eventName, LogLevel.Debug, properties);

    public void LogInformationEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties) =>
        LogEvent(moduleName, eventName, LogLevel.Information, properties);

    public void LogWarningEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties) =>
        LogEvent(moduleName, eventName, LogLevel.Warning, properties);

    public void LogErrorEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties) =>
        LogEvent(moduleName, eventName, LogLevel.Error, properties);

    public void LogErrorEvent(Exception exception, string moduleName, string eventName, params (string Key, object? Value)[] properties)
    {
        var allProps = new List<(string, object?)>(properties)
        {
            ("exception.type", exception.GetType().Name),
            ("exception.message", exception.Message),
            ("exception.stackTrace", exception.StackTrace),
            ("exception.source", exception.Source)
        };

        if (exception.InnerException != null)
        {
            allProps.Add(("exception.innerException.type", exception.InnerException.GetType().Name));
            allProps.Add(("exception.innerException.message", exception.InnerException.Message));
        }

        LogEvent(moduleName, eventName, LogLevel.Error, allProps.ToArray());
    }

    public void LogCriticalEvent(string moduleName, string eventName, params (string Key, object? Value)[] properties) =>
        LogEvent(moduleName, eventName, LogLevel.Critical, properties);

    public void LogCriticalEvent(Exception exception, string moduleName, string eventName, params (string Key, object? Value)[] properties)
    {
        var allProps = new List<(string, object?)>(properties)
        {
            ("exception.type", exception.GetType().Name),
            ("exception.message", exception.Message),
            ("exception.stackTrace", exception.StackTrace),
            ("exception.source", exception.Source)
        };

        if (exception.InnerException != null)
        {
            allProps.Add(("exception.innerException.type", exception.InnerException.GetType().Name));
            allProps.Add(("exception.innerException.message", exception.InnerException.Message));
        }

        LogEvent(moduleName, eventName, LogLevel.Critical, allProps.ToArray());
    }

    private void LogEvent(
        string moduleName,
        string eventName,
        LogLevel level,
        params (string Key, object? Value)[] properties)
    {
        var dict = properties.ToDictionary(
            p => p.Key.Replace("_", "."),
            p => p.Value ?? "null");

        dict["event.module"] = moduleName;
        dict["event.name"] = eventName;

        var state = dict.Select(kv => new KeyValuePair<string, object>(kv.Key, kv.Value));
        _logger.Log(level, 0, state, null, (s, _) => eventName);
    }
}
