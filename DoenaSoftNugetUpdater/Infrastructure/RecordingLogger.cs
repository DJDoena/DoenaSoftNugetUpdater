using System.Diagnostics;
using System.Text;

namespace DoenaSoft.NugetUpdater.Infrastructure;

/// <summary>
/// Forwards everything to an inner logger and keeps a copy of the output
/// so it can be saved to a log file later.
/// </summary>
internal sealed class RecordingLogger : ILogger
{
    private readonly ILogger _inner;
    private readonly StringBuilder _buffer;

    [DebuggerStepThrough]
    public RecordingLogger(ILogger inner)
    {
        _inner = inner;
        _buffer = new StringBuilder();
    }

    public void Write(string message = null)
    {
        _buffer.Append(message);

        _inner.Write(message);
    }

    public void WriteLine(string message = null)
    {
        _buffer.AppendLine(message);

        _inner.WriteLine(message);
    }

    public void WriteError(string message = null)
    {
        _buffer.Append(message);

        _inner.WriteError(message);
    }

    public void WriteErrorLine(string message = null)
    {
        _buffer.AppendLine(message);

        _inner.WriteErrorLine(message);
    }

    public void SaveTo(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);

        Directory.CreateDirectory(directory);

        File.WriteAllText(filePath, _buffer.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
