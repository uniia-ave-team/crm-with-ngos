using System.Text;
using Crm.Cli.Abstractions;

namespace Crm.Cli.Services;

/// <summary>
/// Default <see cref="ICliConsole"/> implementation backed by <see cref="Console"/>.
/// </summary>
public sealed class SystemCliConsole : ICliConsole
{
    private readonly Lazy<TextReader> _in = new(CreateInputReader);

    /// <inheritdoc />
    public TextReader In => _in.Value;

    /// <inheritdoc />
    public TextWriter Out => Console.Out;

    /// <inheritdoc />
    public TextWriter Error => Console.Error;

    /// <inheritdoc />
    public bool IsInputRedirected => Console.IsInputRedirected;

    /// <summary>
    /// Creates a reader for piped standard input that reads UTF-8 and skips a byte order mark at the start.
    /// Windows PowerShell 5.1 adds one when it pipes text to a native command; <see cref="Console.In"/>
    /// would return it as part of the first line, for example of a password.
    /// </summary>
    /// <param name="input">The standard input stream.</param>
    /// <returns>A reader over <paramref name="input"/>.</returns>
    internal static TextReader CreatePipedInputReader(Stream input)
        => new StreamReader(input, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: true);

    private static TextReader CreateInputReader()
        => Console.IsInputRedirected ? CreatePipedInputReader(Console.OpenStandardInput()) : Console.In;
}
