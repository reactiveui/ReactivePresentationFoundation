// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Printing;
using System.Printing.Interop;
using System.Text;

namespace RPF.Printing.Tests;

/// <summary>Tests the conversion between print tickets and the DEVMODE structure of Windows printer drivers.</summary>
public sealed class PrintTicketConverterTests
{
    /// <summary>The size of the public part of a DEVMODE.</summary>
    private const int DevModeSize = 220;

    /// <summary>The offset of the size of the public part.</summary>
    private const int SizeOffset = 68;

    /// <summary>The offset of the flags that say which fields are set.</summary>
    private const int FieldsOffset = 72;

    /// <summary>The offset of the orientation.</summary>
    private const int OrientationOffset = 76;

    /// <summary>The offset of the paper size code.</summary>
    private const int PaperSizeOffset = 78;

    /// <summary>The offset of the paper length.</summary>
    private const int PaperLengthOffset = 80;

    /// <summary>The offset of the paper width.</summary>
    private const int PaperWidthOffset = 82;

    /// <summary>The offset of the scale.</summary>
    private const int ScaleOffset = 84;

    /// <summary>The offset of the number of copies.</summary>
    private const int CopiesOffset = 86;

    /// <summary>The offset of the paper source.</summary>
    private const int SourceOffset = 88;

    /// <summary>The offset of the print quality.</summary>
    private const int QualityOffset = 90;

    /// <summary>The offset of the color mode.</summary>
    private const int ColorOffset = 92;

    /// <summary>The offset of the duplex mode.</summary>
    private const int DuplexOffset = 94;

    /// <summary>The offset of the vertical resolution.</summary>
    private const int YResolutionOffset = 96;

    /// <summary>The offset of the TrueType option.</summary>
    private const int TrueTypeOffset = 98;

    /// <summary>The offset of the collation.</summary>
    private const int CollateOffset = 100;

    /// <summary>The offset of the media type.</summary>
    private const int MediaTypeOffset = 196;

    /// <summary>The field flags of the copies, the duplex mode and the collation.</summary>
    private const uint JobFields = 0x0000_9100;

    /// <summary>The field flags of the paper length and width, the scale, the paper source, the print quality, the vertical resolution, the TrueType option and the media type.</summary>
    private const uint PageFields = 0x0200_661C;

    /// <summary>The name of the test printer.</summary>
    private const string DeviceName = "Test Printer";

    /// <summary>The orientation code of a landscape page.</summary>
    private const short Landscape = 2;

    /// <summary>The color code of color output.</summary>
    private const short ColorOutput = 2;

    /// <summary>The duplex code of two-sided output turned on the long edge.</summary>
    private const short LongEdge = 2;

    /// <summary>The duplex code of two-sided output turned on the short edge.</summary>
    private const short ShortEdge = 3;

    /// <summary>The paper source code of a manual feed.</summary>
    private const short ManualSource = 4;

    /// <summary>The TrueType code that substitutes device fonts.</summary>
    private const short SubstituteFonts = 3;

    /// <summary>The media type code of glossy paper.</summary>
    private const uint GlossyMedia = 3;

    /// <summary>The print quality code of high quality.</summary>
    private const short HighQuality = -4;

    /// <summary>The paper size code of A4.</summary>
    private const short A4 = 9;

    /// <summary>The number of copies of the test settings.</summary>
    private const int Copies = 3;

    /// <summary>The scale of the test settings in percent.</summary>
    private const short HalfScale = 50;

    /// <summary>The scale that changes nothing.</summary>
    private const short FullScale = 100;

    /// <summary>The width of A4 in tenths of a millimeter.</summary>
    private const short A4Width = 2100;

    /// <summary>The length of A4 in tenths of a millimeter.</summary>
    private const short A4Length = 2970;

    /// <summary>The width of A4 in device-independent units.</summary>
    private const double A4WidthUnits = 793.7;

    /// <summary>The tolerance of a converted length.</summary>
    private const double LengthTolerance = 0.1;

    /// <summary>The horizontal resolution of the test settings.</summary>
    private const short HorizontalResolution = 600;

    /// <summary>The vertical resolution of the test settings.</summary>
    private const short VerticalResolution = 300;

    /// <summary>A version of the Print Schema that is not supported.</summary>
    private const int UnsupportedVersion = 2;

    /// <summary>A value that is no scope and no base type.</summary>
    private const int InvalidEnumValue = 7;

    /// <summary>Verifies the settings of a print ticket are written into the fields of a DEVMODE and read back unchanged.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TicketSettingsRoundTripThroughADevMode()
    {
        using var converter = CreateConverter();
        var ticket = new PrintTicket
        {
            Collation = Collation.Collated,
            CopyCount = Copies,
            Duplexing = Duplexing.TwoSidedLongEdge,
            InputBin = InputBin.Cassette,
            OutputColor = OutputColor.Color,
            PageMediaSize = new(PageMediaSizeName.ISOA4),
            PageOrientation = PageOrientation.Landscape,
            PageMediaType = PageMediaType.Transparency,
        };

        var devMode = converter.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.UserDefault);
        var back = converter.ConvertDevModeToPrintTicket(devMode);

        await Assert.That(devMode.Length).IsEqualTo(DevModeSize);
        await Assert.That(Encoding.Unicode.GetString(devMode, 0, DeviceName.Length * sizeof(char))).IsEqualTo(DeviceName);
        await Assert.That(ReadInt16(devMode, SizeOffset)).IsEqualTo((short)DevModeSize);
        await Assert.That(ReadInt16(devMode, OrientationOffset)).IsEqualTo(Landscape);
        await Assert.That(ReadInt16(devMode, PaperSizeOffset)).IsEqualTo(A4);
        await Assert.That(ReadInt16(devMode, ScaleOffset)).IsEqualTo(FullScale);
        await Assert.That(ReadInt16(devMode, CopiesOffset)).IsEqualTo((short)Copies);
        await Assert.That(ReadInt16(devMode, ColorOffset)).IsEqualTo(ColorOutput);
        await Assert.That(ReadInt16(devMode, DuplexOffset)).IsEqualTo(LongEdge);
        await Assert.That(ReadInt16(devMode, CollateOffset)).IsEqualTo((short)1);
        await Assert.That(back.Collation).IsEqualTo(Collation.Collated);
        await Assert.That(back.CopyCount).IsEqualTo(Copies);
        await Assert.That(back.Duplexing).IsEqualTo(Duplexing.TwoSidedLongEdge);
        await Assert.That(back.InputBin).IsEqualTo(InputBin.Cassette);
        await Assert.That(back.OutputColor).IsEqualTo(OutputColor.Color);
        await Assert.That(back.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(back.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(back.PageMediaType).IsEqualTo(PageMediaType.Transparency);
        await Assert.That(back.PageScalingFactor).IsNull();
    }

    /// <summary>Verifies the fields of a DEVMODE become the settings of a print ticket.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DevModeFieldsBecomeTicketSettings()
    {
        using var converter = CreateConverter();
        var devMode = new byte[DevModeSize];
        BinaryPrimitives.WriteUInt32LittleEndian(devMode.AsSpan(FieldsOffset), PageFields);
        WriteInt16(devMode, PaperWidthOffset, A4Width);
        WriteInt16(devMode, PaperLengthOffset, A4Length);
        WriteInt16(devMode, ScaleOffset, HalfScale);
        WriteInt16(devMode, SourceOffset, ManualSource);
        WriteInt16(devMode, QualityOffset, HorizontalResolution);
        WriteInt16(devMode, YResolutionOffset, VerticalResolution);
        WriteInt16(devMode, TrueTypeOffset, SubstituteFonts);
        BinaryPrimitives.WriteUInt32LittleEndian(devMode.AsSpan(MediaTypeOffset), GlossyMedia);
        var ticket = converter.ConvertDevModeToPrintTicket(devMode, PrintTicketScope.PageScope);
        WriteInt16(devMode, QualityOffset, HighQuality);
        var named = converter.ConvertDevModeToPrintTicket(devMode, PrintTicketScope.PageScope);

        await Assert.That(ticket.PageMediaSize!.PageMediaSizeName).IsNull();
        await Assert.That(ticket.PageMediaSize.Width!.Value).IsEqualTo(A4WidthUnits).Within(LengthTolerance);
        await Assert.That(ticket.PageScalingFactor).IsEqualTo((int)HalfScale);
        await Assert.That(ticket.InputBin).IsEqualTo(InputBin.Manual);
        await Assert.That(ticket.PageResolution!.X).IsEqualTo((int)HorizontalResolution);
        await Assert.That(ticket.PageResolution.Y).IsEqualTo((int)VerticalResolution);
        await Assert.That(ticket.TrueTypeFontMode).IsEqualTo(TrueTypeFontMode.Automatic);
        await Assert.That(ticket.DeviceFontSubstitution).IsEqualTo(DeviceFontSubstitution.On);
        await Assert.That(ticket.PageMediaType).IsEqualTo(PageMediaType.PhotographicGlossy);
        await Assert.That(named.PageResolution!.QualitativeResolution).IsEqualTo(PageQualitativeResolution.High);
    }

    /// <summary>Verifies the scope decides which settings are converted: a page takes none of the document or the job.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ScopeLimitsTheConvertedSettings()
    {
        using var converter = CreateConverter();
        var devMode = new byte[DevModeSize];
        BinaryPrimitives.WriteUInt32LittleEndian(devMode.AsSpan(FieldsOffset), JobFields);
        WriteInt16(devMode, CopiesOffset, Copies);
        WriteInt16(devMode, DuplexOffset, ShortEdge);
        WriteInt16(devMode, CollateOffset, 0);
        var page = converter.ConvertDevModeToPrintTicket(devMode, PrintTicketScope.PageScope);
        var document = converter.ConvertDevModeToPrintTicket(devMode, PrintTicketScope.DocumentScope);
        var job = converter.ConvertDevModeToPrintTicket(devMode, PrintTicketScope.JobScope);
        var pageDevMode = converter.ConvertPrintTicketToDevMode(job, BaseDevModeType.PrinterDefault, PrintTicketScope.PageScope);

        await Assert.That(page.Collation).IsNull();
        await Assert.That(page.CopyCount).IsNull();
        await Assert.That(document.Collation).IsEqualTo(Collation.Uncollated);
        await Assert.That(document.Duplexing).IsNull();
        await Assert.That(job.CopyCount).IsEqualTo(Copies);
        await Assert.That(job.Duplexing).IsEqualTo(Duplexing.TwoSidedShortEdge);
        await Assert.That(ReadInt16(pageDevMode, CopiesOffset)).IsEqualTo((short)0);
        await Assert.That(ReadInt16(pageDevMode, DuplexOffset)).IsEqualTo((short)0);
    }

    /// <summary>Verifies the arguments are checked, a short DEVMODE gives an empty ticket, and a disposed converter refuses to work.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArgumentsAreChecked()
    {
        var converter = CreateConverter();
        var ticket = new PrintTicket();

        await Assert.That(PrintTicketConverter.MaxPrintSchemaVersion).IsEqualTo(1);
        await Assert.That(static () => new PrintTicketConverter(null!, 1)).Throws<ArgumentNullException>();
        await Assert.That(static () => new PrintTicketConverter(DeviceName, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new PrintTicketConverter(DeviceName, UnsupportedVersion)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => converter.ConvertDevModeToPrintTicket(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => converter.ConvertDevModeToPrintTicket([], (PrintTicketScope)InvalidEnumValue)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => converter.ConvertPrintTicketToDevMode(null!, BaseDevModeType.UserDefault)).Throws<ArgumentNullException>();
        await Assert.That(() => converter.ConvertPrintTicketToDevMode(ticket, (BaseDevModeType)InvalidEnumValue)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => converter.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.UserDefault, (PrintTicketScope)InvalidEnumValue))
            .Throws<ArgumentOutOfRangeException>();
        await Assert.That(converter.ConvertDevModeToPrintTicket([1, 0]).CopyCount).IsNull();
        converter.Dispose();
        await Assert.That(() => converter.ConvertDevModeToPrintTicket(new byte[DevModeSize])).Throws<ObjectDisposedException>();
        await Assert.That(() => converter.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.UserDefault)).Throws<ObjectDisposedException>();
    }

    /// <summary>Creates a converter over the public part of the DEVMODE that is not bound to the print system, so no printer has to exist.</summary>
    /// <returns>The converter.</returns>
    private static PrintTicketConverter CreateConverter() => new(new ManagedPrintTicketProvider(DeviceName, null));

    /// <summary>Reads a 16-bit field of a DEVMODE.</summary>
    /// <param name="devMode">The bytes of the DEVMODE.</param>
    /// <param name="offset">The offset of the field.</param>
    /// <returns>The value.</returns>
    private static short ReadInt16(byte[] devMode, int offset) => BinaryPrimitives.ReadInt16LittleEndian(devMode.AsSpan(offset));

    /// <summary>Writes a 16-bit field of a DEVMODE.</summary>
    /// <param name="devMode">The bytes of the DEVMODE.</param>
    /// <param name="offset">The offset of the field.</param>
    /// <param name="value">The value.</param>
    private static void WriteInt16(byte[] devMode, int offset, short value) => BinaryPrimitives.WriteInt16LittleEndian(devMode.AsSpan(offset), value);
}
