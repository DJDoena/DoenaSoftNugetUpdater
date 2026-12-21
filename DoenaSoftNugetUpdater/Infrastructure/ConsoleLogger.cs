namespace DoenaSoft.NugetUpdater.Infrastructure;

internal class ConsoleLogger : ILogger
{
    public void Write(string message = null)
        => Console.Write(message);

    public void WriteLine(string message = null)
        => Console.WriteLine(message);

    public void WriteError(string message = null)
        => Console.Error.Write(message);

    public void WriteErrorLine(string message = null)
        => Console.Error.WriteLine(message);
}
