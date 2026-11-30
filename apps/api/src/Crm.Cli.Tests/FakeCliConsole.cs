using Crm.Cli.Abstractions;

namespace Crm.Cli.Tests;

/// <summary>
/// In-memory <see cref="ICliConsole"/> whose standard input is piped from a string.
/// </summary>
/// <param name="input">The text that commands read from standard input.</param>
internal sealed class FakeCliConsole(string input = "") : ICliConsole, IDisposable
{
    private readonly StringReader _in = new(input);
    private readonly StringWriter _out = new();
    private readonly StringWriter _error = new();

    public TextReader In => _in;

    public TextWriter Out => _out;

    public TextWriter Error => _error;

    public bool IsInputRedirected => true;

    public string Output => _out.ToString();

    public void Dispose()
    {
        _in.Dispose();
        _out.Dispose();
        _error.Dispose();
    }
}
