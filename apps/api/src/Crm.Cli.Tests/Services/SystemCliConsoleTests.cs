using System.Text;
using Crm.Cli.Services;
using Shouldly;

namespace Crm.Cli.Tests.Services;

/// <summary>
/// Verifies that piped standard input read by <see cref="SystemCliConsole"/> does not keep a byte order mark.
/// </summary>
public class SystemCliConsoleTests
{
    [Fact]
    public void PipedInputShouldSkipUtf8ByteOrderMark()
    {
        using var reader = ReadPiped([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("Changed-2b\nChanged-2b\n")]);

        reader.ReadLine().ShouldBe("Changed-2b");
        reader.ReadLine().ShouldBe("Changed-2b");
        reader.ReadLine().ShouldBeNull();
    }

    [Fact]
    public void PipedInputShouldDecodeUtf16WithByteOrderMark()
    {
        using var reader = ReadPiped([.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Пароль-1a\n")]);

        reader.ReadLine().ShouldBe("Пароль-1a");
    }

    [Fact]
    public void PipedInputWithoutByteOrderMarkShouldBeReadAsUtf8()
    {
        using var reader = ReadPiped(Encoding.UTF8.GetBytes("Пароль-1a\n"));

        reader.ReadLine().ShouldBe("Пароль-1a");
    }

    private static TextReader ReadPiped(byte[] bytes)
        => SystemCliConsole.CreatePipedInputReader(new MemoryStream(bytes));
}
