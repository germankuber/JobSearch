using Serilog.Events;
using Serilog.Formatting;

namespace JobSearch.Api.Infrastructure.Logging;

public class StructuredLogFormatter(bool enableColors = true) : ITextFormatter
{
    // ANSI color codes
    private const string Reset = "\x1b[0m";
    private const string Gray = "\x1b[38;5;241m";
    private const string Cyan = "\x1b[36m";
    private const string Yellow = "\x1b[33m";
    private const string BrightYellow = "\x1b[93m";
    private const string Red = "\x1b[31m";
    private const string RedBold = "\x1b[1;31m";
    private const string Green = "\x1b[32m";
    private const string Magenta = "\x1b[35m";
    private const string BrightMagenta = "\x1b[95m";

    public void Format(LogEvent logEvent, TextWriter output)
    {
        // Timestamp
        var gray = enableColors ? Gray : string.Empty;
        var reset = enableColors ? Reset : string.Empty;

        output.Write($"{gray}[{logEvent.Timestamp:HH:mm:ss} ");

        // Level with color
        var levelColor = enableColors ? GetLevelColor(logEvent.Level) : string.Empty;
        output.Write($"{levelColor}{GetShortLevel(logEvent.Level)}{gray}]{reset} ");

        // Check if it's a structured log with event.module
        var hasEventModule = logEvent.Properties.TryGetValue("event.module", out var moduleValue);
        var hasEventName = logEvent.Properties.TryGetValue("event.name", out var eventValue);

        if (hasEventModule && hasEventName)
        {
            // Structured log - use custom format
            var module = moduleValue?.ToString().Trim('"') ?? "unknown";
            var eventName = eventValue?.ToString().Trim('"') ?? "unknown";

            var brightMagenta = enableColors ? BrightMagenta : string.Empty;
            var brightYellow = enableColors ? BrightYellow : string.Empty;

            output.Write($"{brightMagenta}module{reset}={brightYellow}{module}{reset} {brightMagenta}event{reset}={brightYellow}{eventName}{reset}");

            // Other properties (excluding event.module, event.name and SourceContext)
            var excludedKeys = new[] { "event.module", "event.name", "SourceContext" };

            var magenta = enableColors ? Magenta : string.Empty;
            var green = enableColors ? Green : string.Empty;

            foreach (var prop in logEvent.Properties)
            {
                if (!excludedKeys.Contains(prop.Key))
                {
                    var key = prop.Key.Replace(".", "_");
                    var value = prop.Value.ToString().Trim('"');
                    output.Write($" {magenta}{key}{reset}={green}{value}{reset}");
                }
            }
        }
        else
        {
            // Normal ASP.NET Core log - use standard message
            output.Write(logEvent.RenderMessage());

            // Add properties if they exist (excluding SourceContext which is verbose)
            var props = logEvent.Properties.Where(p => p.Key != "SourceContext").ToList();
            if (props.Count != 0)
            {
                var magenta = enableColors ? Magenta : string.Empty;
                var green = enableColors ? Green : string.Empty;

                output.Write(" ");
                foreach (var prop in props)
                {
                    var key = prop.Key.Replace(".", "_");
                    var value = prop.Value.ToString().Trim('"');
                    output.Write($"{magenta}{key}{reset}={green}{value}{reset} ");
                }
            }
        }

        output.WriteLine();

        // Exception if exists (in red)
        if (logEvent.Exception != null)
        {
            var red = enableColors ? Red : string.Empty;

            output.Write(red);
            output.WriteLine(logEvent.Exception.ToString());
            output.Write(reset);
        }
    }

    private static string GetShortLevel(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose => "VRB",
        LogEventLevel.Debug => "DBG",
        LogEventLevel.Information => "INF",
        LogEventLevel.Warning => "WRN",
        LogEventLevel.Error => "ERR",
        LogEventLevel.Fatal => "FTL",
        _ => level.ToString()[..3].ToUpper()
    };

    private static string GetLevelColor(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose => Gray,
        LogEventLevel.Debug => Gray,
        LogEventLevel.Information => Cyan,
        LogEventLevel.Warning => Yellow,
        LogEventLevel.Error => Red,
        LogEventLevel.Fatal => RedBold,
        _ => Reset
    };
}
