// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Printing.Spooling.Ipp;
using System.Text;

namespace RPF.Printing.Tests;

/// <summary>Tests the reader and writer of IPP messages.</summary>
public sealed class IppCodecTests
{
    /// <summary>The operation code of Get-Printer-Attributes.</summary>
    private const int GetPrinterAttributes = 0x000B;

    /// <summary>A request number.</summary>
    private const int RequestId = 42;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The value of the printer state "idle".</summary>
    private const int Idle = 3;

    /// <summary>The width of A4 media in hundredths of a millimeter.</summary>
    private const int A4Width = 21_000;

    /// <summary>The height of A4 media in hundredths of a millimeter.</summary>
    private const int A4Height = 29_700;

    /// <summary>A resolution in dots per inch.</summary>
    private const int Dpi = 600;

    /// <summary>The unit code of dots per inch.</summary>
    private const int DotsPerInch = 3;

    /// <summary>The name of the printer state attribute.</summary>
    private const string PrinterState = "printer-state";

    /// <summary>The name of the printer time attribute.</summary>
    private const string PrinterTime = "printer-current-time";

    /// <summary>The name of the media source member.</summary>
    private const string MediaSource = "media-source";

    /// <summary>The number of groups, and of collection values, the test messages hold.</summary>
    private const int Two = 2;

    /// <summary>The version bytes of an IPP message.</summary>
    private static readonly byte[] Version = [2, 0];

    /// <summary>The encoded time of the test message.</summary>
    private static readonly byte[] StampBytes = [0x07, 0xEA, 11, 13, 9, 30, 15, 0, (byte)'+', 2, 0];

    /// <summary>The text "Bür" with the language "de", encoded.</summary>
    private static readonly byte[] GermanText = [0, 2, (byte)'d', (byte)'e', 0, 4, (byte)'B', 0xC3, 0xBC, (byte)'r'];

    /// <summary>A message that ends in the middle of an attribute.</summary>
    private static readonly byte[] Truncated = [2, 0, 0, 0, 0, 0, 0, 1, (byte)IppTag.OperationGroup, (byte)IppTag.Keyword, 0];

    /// <summary>The attributes a request asks for.</summary>
    private static readonly object[] Requested = ["printer-name", PrinterState];

    /// <summary>The media sources of the first media of the test message.</summary>
    private static readonly object[] Sources = ["main", "manual"];

    /// <summary>The time a test message carries: 13 November 2026, 09:30:15 at two hours east of universal time.</summary>
    private static readonly DateTimeOffset Stamp = new(2026, 11, 13, 9, 30, 15, TimeSpan.FromHours(2));

    /// <summary>Verifies a message that is written is read back with its groups, names, types and values.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WrittenMessageIsReadBack()
    {
        var request = new IppMessage(GetPrinterAttributes, RequestId);
        _ = request.AddGroup(IppTag.OperationGroup)
            .Add("attributes-charset", IppTag.Charset, "utf-8")
            .Add("attributes-natural-language", IppTag.Language, "en")
            .Add("printer-uri", IppTag.Uri, "ipp://localhost/printers/Office")
            .Add("requested-attributes", IppTag.Keyword, Requested);
        _ = request.AddGroup(IppTag.JobGroup)
            .Add("copies", IppTag.Integer, Copies)
            .Add(PrinterState, IppTag.Enum, Idle)
            .Add("fit-to-page", IppTag.Boolean, true)
            .Add("page-ranges", IppTag.Range, (1, Copies))
            .Add("job-name", IppTag.Name, "Bericht für Müller");
        await using var stream = new MemoryStream();

        IppCodec.Write(stream, request);
        stream.Position = 0;
        var read = IppCodec.Read(stream);
        var operation = read.Find(IppTag.OperationGroup)!;
        var job = read.Find(IppTag.JobGroup)!;

        await Assert.That(read.Code).IsEqualTo(GetPrinterAttributes);
        await Assert.That(read.RequestId).IsEqualTo(RequestId);
        await Assert.That(read.IsSuccessful).IsTrue();
        await Assert.That(read.Groups.Count).IsEqualTo(Two);
        await Assert.That(operation.Find("attributes-charset")!.Tag).IsEqualTo(IppTag.Charset);
        await Assert.That(operation.Find("printer-uri")!.Text).IsEqualTo("ipp://localhost/printers/Office");
        await Assert.That(operation.Find("requested-attributes")!.Values).IsEquivalentTo(Requested);
        await Assert.That(job.Find("copies")!.Number).IsEqualTo(Copies);
        await Assert.That(job.Find(PrinterState)!.Tag).IsEqualTo(IppTag.Enum);
        await Assert.That(job.Find("fit-to-page")!.Flag).IsTrue();
        await Assert.That(job.Find("page-ranges")!.Values[0]).IsEqualTo((1, Copies));
        await Assert.That(job.Find("job-name")!.Text).IsEqualTo("Bericht für Müller");
        await Assert.That(job.Find("missing")).IsNull();
        await Assert.That(read.Find(IppTag.PrinterGroup)).IsNull();
        await Assert.That(stream.Position).IsEqualTo(stream.Length);
    }

    /// <summary>Verifies collections, sets of values, dates, resolutions and text with a language are read, and the document data is left unread.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResponseValuesAreDecoded()
    {
        await using var stream = new MemoryStream();
        WriteHeader(stream, IppStatus.Ok);
        stream.WriteByte((byte)IppTag.PrinterGroup);
        WriteValue(stream, IppTag.BeginCollection, "media-col-database", []);
        WriteMember(stream, "media-size");
        WriteValue(stream, IppTag.BeginCollection, string.Empty, []);
        WriteMember(stream, "x-dimension");
        WriteValue(stream, IppTag.Integer, string.Empty, Number(A4Width));
        WriteMember(stream, "y-dimension");
        WriteValue(stream, IppTag.Integer, string.Empty, Number(A4Height));
        WriteValue(stream, IppTag.EndCollection, string.Empty, []);
        WriteMember(stream, MediaSource);
        WriteValue(stream, IppTag.Keyword, string.Empty, "main"u8.ToArray());
        WriteValue(stream, IppTag.Keyword, string.Empty, "manual"u8.ToArray());
        WriteValue(stream, IppTag.EndCollection, string.Empty, []);
        WriteValue(stream, IppTag.BeginCollection, string.Empty, []);
        WriteMember(stream, MediaSource);
        WriteValue(stream, IppTag.Keyword, string.Empty, "tray-2"u8.ToArray());
        WriteValue(stream, IppTag.EndCollection, string.Empty, []);
        WriteValue(stream, IppTag.DateTime, PrinterTime, StampBytes);
        WriteValue(stream, IppTag.Resolution, "printer-resolution-default", [.. Number(Dpi), .. Number(Dpi), DotsPerInch]);
        WriteValue(stream, IppTag.TextWithLanguage, "printer-info", GermanText);
        WriteValue(stream, IppTag.NoValue, "printer-message", []);
        stream.WriteByte((byte)IppTag.End);
        stream.Write("%PDF"u8);
        stream.Position = 0;

        var response = IppCodec.Read(stream);
        var printer = response.Find(IppTag.PrinterGroup)!;
        var database = printer.Find("media-col-database")!;
        var first = (List<IppAttribute>)database.Values[0];
        var size = (List<IppAttribute>)IppGroup.Find(first, "media-size")!.Values[0];
        var second = (List<IppAttribute>)database.Values[1];
        var rest = new byte[sizeof(int)];
        await stream.ReadExactlyAsync(rest);

        await Assert.That(database.Tag).IsEqualTo(IppTag.BeginCollection);
        await Assert.That(database.Values.Count).IsEqualTo(Two);
        await Assert.That(IppGroup.Find(size, "x-dimension")!.Number).IsEqualTo(A4Width);
        await Assert.That(IppGroup.Find(size, "y-dimension")!.Number).IsEqualTo(A4Height);
        await Assert.That(IppGroup.Find(first, MediaSource)!.Values).IsEquivalentTo(Sources);
        await Assert.That(IppGroup.Find(second, MediaSource)!.Text).IsEqualTo("tray-2");
        await Assert.That(printer.Find(PrinterTime)!.Values[0]).IsEqualTo(Stamp);
        await Assert.That(printer.Find("printer-resolution-default")!.Values[0]).IsEqualTo((Dpi, Dpi, DotsPerInch));
        await Assert.That(printer.Find("printer-info")!.Text).IsEqualTo("Bür");
        await Assert.That(printer.Find("printer-message")!.Text).IsNull();
        await Assert.That(Encoding.ASCII.GetString(rest)).IsEqualTo("%PDF");
    }

    /// <summary>Verifies an error status is told apart and malformed messages are rejected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ErrorsAndMalformedMessagesAreRecognized()
    {
        await using var error = new MemoryStream();
        WriteHeader(error, IppStatus.NotFound);
        error.WriteByte((byte)IppTag.End);
        error.Position = 0;
        await using var truncated = new MemoryStream(Truncated);
        await using var orphan = new MemoryStream();
        WriteHeader(orphan, IppStatus.Ok);
        WriteValue(orphan, IppTag.Keyword, "sides", "one-sided"u8.ToArray());
        orphan.Position = 0;
        await using var unbalanced = new MemoryStream();
        WriteHeader(unbalanced, IppStatus.Ok);
        unbalanced.WriteByte((byte)IppTag.JobGroup);
        WriteValue(unbalanced, IppTag.EndCollection, string.Empty, []);
        unbalanced.Position = 0;

        var response = IppCodec.Read(error);

        await Assert.That(response.Code).IsEqualTo(IppStatus.NotFound);
        await Assert.That(response.IsSuccessful).IsFalse();
        await Assert.That(() => IppCodec.Read(truncated)).Throws<InvalidDataException>();
        await Assert.That(() => IppCodec.Read(orphan)).Throws<InvalidDataException>();
        await Assert.That(() => IppCodec.Read(unbalanced)).Throws<InvalidDataException>();
        await Assert.That(static () => IppCodec.Write(Stream.Null, WithUnsendableValue())).Throws<NotSupportedException>();
    }

    /// <summary>Creates a message with a value the writer cannot encode.</summary>
    /// <returns>The message.</returns>
    private static IppMessage WithUnsendableValue()
    {
        var message = new IppMessage(GetPrinterAttributes, RequestId);
        _ = message.AddGroup(IppTag.OperationGroup).Add(PrinterTime, IppTag.DateTime, Stamp);
        return message;
    }

    /// <summary>Writes the version, the status and the request number of a response.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="status">The status code.</param>
    private static void WriteHeader(MemoryStream stream, int status)
    {
        stream.Write(Version);
        Span<byte> code = stackalloc byte[sizeof(short)];
        BinaryPrimitives.WriteUInt16BigEndian(code, (ushort)status);
        stream.Write(code);
        stream.Write(Number(RequestId));
    }

    /// <summary>Writes one tagged value.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="tag">The type of the value.</param>
    /// <param name="name">The name of the attribute; empty for another value.</param>
    /// <param name="value">The bytes of the value.</param>
    private static void WriteValue(MemoryStream stream, IppTag tag, string name, byte[] value)
    {
        stream.WriteByte((byte)tag);
        var nameBytes = Encoding.UTF8.GetBytes(name);
        Span<byte> length = stackalloc byte[sizeof(short)];
        BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)nameBytes.Length);
        stream.Write(length);
        stream.Write(nameBytes);
        BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)value.Length);
        stream.Write(length);
        stream.Write(value);
    }

    /// <summary>Writes the name of the next member of a collection.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="name">The name of the member.</param>
    private static void WriteMember(MemoryStream stream, string name) => WriteValue(stream, IppTag.MemberName, string.Empty, Encoding.UTF8.GetBytes(name));

    /// <summary>Encodes a whole number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The four bytes of the number.</returns>
    private static byte[] Number(int value)
    {
        var bytes = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        return bytes;
    }
}
