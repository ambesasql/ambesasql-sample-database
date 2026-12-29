using Avalonia.Logging;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

internal sealed class AvaloniaWarningCollector : ILogSink
{
    private readonly List<string> CollectedWarnings = [];

    public IReadOnlyList<string> Warnings
    {
        get
        {
            List<string> warnings;
            lock (CollectedWarnings)
            {
                warnings = [.. CollectedWarnings];
            }
            return warnings;
        }
    }

    public bool IsEnabled(LogEventLevel level, string area)
    {
        bool enabled = level >= LogEventLevel.Warning;
        return enabled;
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
        Collect(level, area, source, messageTemplate, []);
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        Collect(level, area, source, messageTemplate, propertyValues);
    }

    private void Collect(LogEventLevel level, string area, object? source, string messageTemplate, object?[] propertyValues)
    {
        if (IsEnabled(level, area))
        {
            lock (CollectedWarnings)
            {
                CollectedWarnings.Add($"{level} {area} {source?.GetType().Name}: {messageTemplate} [{string.Join(", ", propertyValues)}]");
            }
        }
    }
}
