using System.Collections.Concurrent;
using Portify.Core.Interfaces;
using Portify.Core.Models;

namespace Portify.Infrastructure.Logging;

/// <summary>
/// Logger con buffer circolare in memoria + scrittura su file (opzionale).
/// </summary>
public sealed class FileLogger : IPortifyLogger
{
    private readonly ConcurrentQueue<LogEntry> _buffer = new();
    private readonly int _maxBuffer;
    private readonly string? _logFilePath;

    public FileLogger(string? logFilePath = null, int maxBuffer = 1000)
    {
        _maxBuffer = maxBuffer;
        if (!string.IsNullOrWhiteSpace(logFilePath))
        {
            _logFilePath = logFilePath;
            var dir = Path.GetDirectoryName(logFilePath);
            if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        }
    }

    public void Info(string source, string message) => Write("INFO", source, message, null);
    public void Warn(string source, string message) => Write("WARN", source, message, null);
    public void Error(string source, string message, Exception? ex = null) => Write("ERROR", source, message, ex);
    public void Debug(string source, string message) => Write("DEBUG", source, message, null);

    public IReadOnlyList<LogEntry> GetRecent(int count = 100)
        => _buffer.TakeLast(count).ToList();

    private void Write(string level, string source, string message, Exception? ex)
    {
        var entry = new LogEntry
        {
            Timestamp = DateTime.UtcNow,
            Level = level,
            Source = source,
            Message = message,
            Exception = ex?.ToString()
        };

        _buffer.Enqueue(entry);
        while (_buffer.Count > _maxBuffer && _buffer.TryDequeue(out _)) { }

        if (_logFilePath is null) return;
        try
        {
            var line = $"[{entry.Timestamp:O}] [{entry.Level}] [{entry.Source}] {entry.Message}";
            if (!string.IsNullOrEmpty(entry.Exception)) line += Environment.NewLine + entry.Exception;
            File.AppendAllText(_logFilePath, line + Environment.NewLine);
        }
        catch { /* best effort */ }
    }
}
