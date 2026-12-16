using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Common;

/// <summary>
/// Logger writing to the debugger output (e.g., the Visual Studio Output window) in a compact format:
///   HouzLinc: Info: First line of the message
///                   Next lines of the message, aligned with the first one
/// Like Microsoft.Extensions.Logging.Debug, it only writes when a debugger is attached.
/// </summary>
public sealed class DebugLogger : ILogger
{
    public DebugLogger(string category)
    {
        this.category = category;
    }

    private readonly string category;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel != LogLevel.None && Debugger.IsAttached;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var prefix = $"{category}: {GetLogLevelString(logLevel)}: ";
        var message = formatter(state, exception);
        if (exception != null)
        {
            message += Environment.NewLine + exception;
        }

        // Indent the next lines of the message to align them with the first one
        message = message.TrimEnd('\r', '\n').ReplaceLineEndings(Environment.NewLine + new string(' ', prefix.Length));

        Debugger.Log(0, null, prefix + message + Environment.NewLine);
    }

    private static string GetLogLevelString(LogLevel logLevel)
    {
        return logLevel switch
        {
            LogLevel.Trace => "Trace",
            LogLevel.Debug => "Debug",
            LogLevel.Information => "Info",
            LogLevel.Warning => "Warning",
            LogLevel.Error => "Error",
            LogLevel.Critical => "Critical",
            _ => logLevel.ToString()
        };
    }
}

public sealed class DebugLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName)
    {
        return new DebugLogger(categoryName);
    }

    public void Dispose()
    {
    }
}
