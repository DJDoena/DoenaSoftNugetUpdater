namespace DoenaSoft.NugetUpdater.Infrastructure;

internal interface ILogger
{
    void Write(string message = null);

    void WriteLine(string message = null);

    void WriteError(string message = null);

    void WriteErrorLine(string message = null);
}
