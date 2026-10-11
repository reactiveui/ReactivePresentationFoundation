// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RPF.Platform.Input;
using RPF.Platform.Windows.Interop;
using SkiaSharp;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the mapping of data format names and the conversion of records to the memory of clipboard formats, which need no Windows APIs.</summary>
public class OleFormatTests
{
    /// <summary>The first id of a registered clipboard format.</summary>
    private const int FirstRegistered = 0xC000;

    /// <summary>A clipboard format id in the range of registered formats.</summary>
    private const ushort RegisteredFormat = 0xC001;

    /// <summary>A clipboard format id that has no name.</summary>
    private const ushort UnnamedFormat = 0x7777;

    /// <summary>The number of formats that text, a file list and a custom format are offered in.</summary>
    private const int OfferedCount = 5;

    /// <summary>The name of a format that has no standard id.</summary>
    private const string CustomFormat = "Custom";

    /// <summary>Text with a character outside ASCII.</summary>
    private const string AccentedText = "h\u00e9llo";

    /// <summary>The offset of the wide flag in a DROPFILES header.</summary>
    private const int WideFlagOffset = 16;

    /// <summary>An offset that points into the DROPFILES header.</summary>
    private const int BadNamesOffset = 4;

    /// <summary>The width in pixels of the test bitmaps.</summary>
    private const int PixelWidth = 2;

    /// <summary>The bits in a pixel of the test bitmaps.</summary>
    private const ushort PixelBits = 32;

    /// <summary>The bytes in a row of the test bitmaps.</summary>
    private const int RowBytes = 8;

    /// <summary>The offset of the second pixel in a row.</summary>
    private const int SecondPixelOffset = 4;

    /// <summary>The offset of the width in a DIB header.</summary>
    private const int WidthOffset = 4;

    /// <summary>The offset of the height in a DIB header.</summary>
    private const int HeightOffset = 8;

    /// <summary>The quality that the PNG encoder is given.</summary>
    private const int PngQuality = 100;

    /// <summary>A code page that does not exist.</summary>
    private const int InvalidCodePage = -5;

    /// <summary>The Western European code page.</summary>
    private const int WesternCodePage = 1252;

    /// <summary>A key state bit that no key uses.</summary>
    private const uint UnknownKeyBit = 0x100;

    /// <summary>Effect bits that no effect uses.</summary>
    private const uint UnknownEffectBits = 0x70;

    /// <summary>The UTF-8 bytes of the text with a character outside ASCII.</summary>
    private static readonly byte[] AccentedUtf8 = "h\u00e9llo"u8.ToArray();

    /// <summary>The names the framework uses are the names of <c>DataFormats</c>.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FrameworkNamesAreTheNamesOfDataFormats()
    {
        await Assert.That(OleFormatMap.UnicodeText).IsEqualTo(DataFormats.UnicodeText);
        await Assert.That(OleFormatMap.Text).IsEqualTo(DataFormats.Text);
        await Assert.That(OleFormatMap.OemText).IsEqualTo(DataFormats.OemText);
        await Assert.That(OleFormatMap.FileDrop).IsEqualTo(DataFormats.FileDrop);
        await Assert.That(OleFormatMap.Bitmap).IsEqualTo(DataFormats.Bitmap);
        await Assert.That(OleFormatMap.Html).IsEqualTo(DataFormats.Html);
        await Assert.That(OleFormatMap.Rtf).IsEqualTo(DataFormats.Rtf);
        await Assert.That(OleFormatMap.Xaml).IsEqualTo(DataFormats.Xaml);
    }

    /// <summary>Standard formats map to their ids; other names are registered.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NamesMapToStandardAndRegisteredFormats()
    {
        FakeOleServices services = new();
        await Assert.That(OleFormatMap.IdOf(DataFormats.UnicodeText, services)).IsEqualTo(OleConstants.FormatUnicodeText);
        await Assert.That(OleFormatMap.IdOf(DataFormats.Text, services)).IsEqualTo(OleConstants.FormatText);
        await Assert.That(OleFormatMap.IdOf(DataFormats.OemText, services)).IsEqualTo(OleConstants.FormatOemText);
        await Assert.That(OleFormatMap.IdOf(DataFormats.FileDrop, services)).IsEqualTo(OleConstants.FormatDrop);
        await Assert.That(OleFormatMap.IdOf(DataFormats.Bitmap, services)).IsEqualTo(OleConstants.FormatDib);
        var html = OleFormatMap.IdOf(DataFormats.Html, services);
        await Assert.That(html >= FirstRegistered).IsTrue();
        await Assert.That(OleFormatMap.IdOf(DataFormats.Html, services)).IsEqualTo(html);
        await Assert.That(OleFormatMap.NameOf(html, services)).IsEqualTo(DataFormats.Html);
    }

    /// <summary>Clipboard formats map back to the names of the framework; the three bitmap formats are one format.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FormatsMapBackToNames()
    {
        FakeOleServices services = new();
        await Assert.That(OleFormatMap.NameOf(OleConstants.FormatUnicodeText, services)).IsEqualTo(DataFormats.UnicodeText);
        await Assert.That(OleFormatMap.NameOf(OleConstants.FormatText, services)).IsEqualTo(DataFormats.Text);
        await Assert.That(OleFormatMap.NameOf(OleConstants.FormatOemText, services)).IsEqualTo(DataFormats.OemText);
        await Assert.That(OleFormatMap.NameOf(OleConstants.FormatDrop, services)).IsEqualTo(DataFormats.FileDrop);
        await Assert.That(OleFormatMap.NameOf(OleConstants.FormatDib, services)).IsEqualTo(DataFormats.Bitmap);
        await Assert.That(OleFormatMap.NameOf(OleConstants.FormatDibV5, services)).IsEqualTo(DataFormats.Bitmap);
        await Assert.That(OleFormatMap.NameOf(OleConstants.FormatBitmap, services)).IsEqualTo(DataFormats.Bitmap);
        await Assert.That(OleFormatMap.NameOf(UnnamedFormat, services)).IsNull();
    }

    /// <summary>Text is offered in the three text formats once, rendered from the Unicode record when there is one.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextIsOfferedInAllTextFormats()
    {
        FakeOleServices services = new();
        List<(string Name, byte[] Data)> records =
        [
            (DataFormats.Text, "plain"u8.ToArray()),
            (DataFormats.UnicodeText, "unicode"u8.ToArray()),
            (DataFormats.FileDrop, "/a"u8.ToArray()),
            (CustomFormat, "x"u8.ToArray()),
        ];
        var offered = OleFormatMap.Offer(records, services);
        await Assert.That(offered.Count).IsEqualTo(OfferedCount);
        await Assert.That(offered[0]).IsEqualTo(new(OleConstants.FormatUnicodeText, DataFormats.UnicodeText));
        await Assert.That(offered[1]).IsEqualTo(new(OleConstants.FormatText, DataFormats.UnicodeText));
        await Assert.That(offered[2]).IsEqualTo(new(OleConstants.FormatOemText, DataFormats.UnicodeText));
        await Assert.That(offered[3]).IsEqualTo(new(OleConstants.FormatDrop, DataFormats.FileDrop));
        await Assert.That(offered[4].Record).IsEqualTo(CustomFormat);
    }

    /// <summary>Unicode text is UTF-16 with a terminator, and ANSI text uses the code page of the system.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextPayloadsUseTheirEncodings()
    {
        FakeOleServices services = new();
        var record = AccentedUtf8;
        var unicode = OleDataConverter.ToPayload(OleConstants.FormatUnicodeText, DataFormats.UnicodeText, record, services)!;
        await Assert.That(unicode).IsEquivalentTo(Encoding.Unicode.GetBytes($"{AccentedText}\0"));
        var ansi = OleDataConverter.ToPayload(OleConstants.FormatText, DataFormats.Text, record, services)!;
        await Assert.That(ansi).IsEquivalentTo(Convert.FromHexString("68E96C6C6F00"));
        await Assert.That(OleDataConverter.ToRecord(DataFormats.UnicodeText, Encoding.Unicode.GetBytes($"{AccentedText}\0A"), services)).IsEquivalentTo(record);
        await Assert.That(OleDataConverter.ToRecord(DataFormats.Text, ansi, services)).IsEquivalentTo(record);
    }

    /// <summary>A drop list round-trips through DROPFILES, and a structure with bad offsets yields no record.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FileDropListRoundTripsThroughDropFiles()
    {
        FakeOleServices services = new();
        var record = "C:\\a b\\c.txt\nD:\\\u00e9.txt"u8.ToArray();
        var payload = OleDataConverter.ToPayload(OleConstants.FormatDrop, DataFormats.FileDrop, record, services)!;
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(payload)).IsEqualTo((uint)ClipboardFileList.DropFilesHeaderSize);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(WideFlagOffset))).IsEqualTo(1U);
        await Assert.That(ClipboardFileList.FromDropFiles(payload)).IsEquivalentTo(["C:\\a b\\c.txt", "D:\\\u00e9.txt"]);
        await Assert.That(OleDataConverter.ToRecord(DataFormats.FileDrop, payload, services)).IsEquivalentTo(record);
        await Assert.That(OleDataConverter.ToRecord(DataFormats.FileDrop, new byte[ClipboardFileList.DropFilesHeaderSize], services)).IsNull();
        var broken = (byte[])payload.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(broken, BadNamesOffset);
        await Assert.That(OleDataConverter.ToRecord(DataFormats.FileDrop, broken, services)).IsNull();
    }

    /// <summary>ANSI DROPFILES structures are read as well.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AnsiDropFilesAreRead()
    {
        List<byte> bytes = [.. new byte[ClipboardFileList.DropFilesHeaderSize], .. "C:\\x.txt"u8.ToArray(), 0, 0];
        var payload = bytes.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(payload, ClipboardFileList.DropFilesHeaderSize);
        await Assert.That(ClipboardFileList.FromDropFiles(payload)).IsEquivalentTo(["C:\\x.txt"]);
    }

    /// <summary>HTML gets the CF_HTML header and the fragment is read back; RTF and XAML get a terminator that is removed again.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MarkupFormatsUseTheirEnvelopes()
    {
        FakeOleServices services = new();
        var html = OleDataConverter.ToPayload(RegisteredFormat, DataFormats.Html, "<b>x</b>"u8.ToArray(), services)!;
        await Assert.That(html[^1]).IsEqualTo((byte)0);
        await Assert.That(Encoding.UTF8.GetString(html).StartsWith("Version:", StringComparison.Ordinal)).IsTrue();
        await Assert.That(OleDataConverter.ToRecord(DataFormats.Html, html, services)).IsEquivalentTo("<b>x</b>"u8.ToArray());
        var rtf = OleDataConverter.ToPayload(RegisteredFormat, DataFormats.Rtf, "{\\rtf1}"u8.ToArray(), services)!;
        await Assert.That(rtf[^1]).IsEqualTo((byte)0);
        await Assert.That(OleDataConverter.ToRecord(DataFormats.Rtf, rtf, services)).IsEquivalentTo("{\\rtf1}"u8.ToArray());
        var xaml = OleDataConverter.ToPayload(RegisteredFormat, DataFormats.Xaml, "<Grid/>"u8.ToArray(), services)!;
        await Assert.That(OleDataConverter.ToRecord(DataFormats.Xaml, xaml, services)).IsEquivalentTo("<Grid/>"u8.ToArray());
        await Assert.That(OleDataConverter.ToPayload(RegisteredFormat, CustomFormat, "AB"u8.ToArray(), services)).IsEquivalentTo("AB"u8.ToArray());
    }

    /// <summary>A BMP file loses its file header on the way out and gets it back on the way in.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BitmapFilesBecomeDibsAndBack()
    {
        FakeOleServices services = new();
        var dib = TwoPixelDib();
        var file = ClipboardDib.ToBitmapFile(dib)!;
        await Assert.That(file.Length).IsEqualTo(dib.Length + ClipboardDib.FileHeaderSize);
        var payload = OleDataConverter.ToPayload(OleConstants.FormatDib, DataFormats.Bitmap, file, services)!;
        await Assert.That(payload).IsEquivalentTo(dib);
        await Assert.That(OleDataConverter.ToRecord(DataFormats.Bitmap, payload, services)).IsEquivalentTo(file);
    }

    /// <summary>An encoded PNG becomes a bottom-up 32-bit DIB.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PngImagesBecomeBottomUpDibs()
    {
        using SKBitmap bitmap = new(PixelWidth, PixelWidth, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        bitmap.SetPixel(0, 0, SKColor.Parse("#010203"));
        bitmap.SetPixel(0, 1, SKColor.Parse("#070809"));
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        var dib = OleDataConverter.BitmapToDib(png.ToArray())!;
        var header = Unsafe.SizeOf<BitmapInfoHeader>();
        await Assert.That(dib.Length).IsEqualTo(header + (PixelWidth * RowBytes));
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(WidthOffset))).IsEqualTo(PixelWidth);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(HeightOffset))).IsEqualTo(PixelWidth);
        await Assert.That(dib.AsSpan(header, SecondPixelOffset).ToArray()).IsEquivalentTo(Convert.FromHexString("090807FF"));
        await Assert.That(dib.AsSpan(header + RowBytes, SecondPixelOffset).ToArray()).IsEquivalentTo(Convert.FromHexString("030201FF"));
        await Assert.That(OleDataConverter.BitmapToDib("abc"u8.ToArray())).IsNull();
    }

    /// <summary>GDI bitmaps without alpha become opaque; bitmaps that have alpha are kept.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BitmapsWithoutAlphaBecomeOpaque()
    {
        var none = Convert.FromHexString("0102030004050600");
        OleDataConverter.MakeOpaqueWhenNoAlpha(none);
        await Assert.That(none).IsEquivalentTo(Convert.FromHexString("010203FF040506FF"));
        var some = Convert.FromHexString("0102030004050609");
        OleDataConverter.MakeOpaqueWhenNoAlpha(some);
        await Assert.That(some).IsEquivalentTo(Convert.FromHexString("0102030004050609"));
    }

    /// <summary>Paths are split at line feeds and NULs, and empty entries are dropped.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PathsAreSplitAtLineFeedsAndNuls()
    {
        await Assert.That(OleDataConverter.SplitPaths("a\nb\0c\n\n"u8)).IsEquivalentTo(["a", "b", "c"]);
        await Assert.That(OleDataConverter.SplitPaths(default).Count).IsEqualTo(0);
    }

    /// <summary>An unknown code page falls back to Latin-1.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task UnknownCodePageFallsBackToLatin1()
    {
        await Assert.That(OleDataConverter.CodePageEncoding(InvalidCodePage).CodePage).IsEqualTo(Encoding.Latin1.CodePage);
        await Assert.That(OleDataConverter.CodePageEncoding(WesternCodePage).CodePage).IsEqualTo(WesternCodePage);
    }

    /// <summary>The <c>MK_</c> key states map to the framework's, and unknown bits are dropped.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task KeyStatesMapOneToOne()
    {
        await Assert.That(OleDragMapping.ToKeyStates(OleConstants.KeyLeftButton)).IsEqualTo(DragDropKeyStates.LeftMouseButton);
        await Assert.That(OleDragMapping.ToKeyStates(OleConstants.KeyRightButton)).IsEqualTo(DragDropKeyStates.RightMouseButton);
        await Assert.That(OleDragMapping.ToKeyStates(OleConstants.KeyShift)).IsEqualTo(DragDropKeyStates.ShiftKey);
        await Assert.That(OleDragMapping.ToKeyStates(OleConstants.KeyControl)).IsEqualTo(DragDropKeyStates.ControlKey);
        await Assert.That(OleDragMapping.ToKeyStates(OleConstants.KeyMiddleButton)).IsEqualTo(DragDropKeyStates.MiddleMouseButton);
        await Assert.That(OleDragMapping.ToKeyStates(OleConstants.KeyAlt)).IsEqualTo(DragDropKeyStates.AltKey);
        await Assert.That(OleDragMapping.ToKeyStates(OleConstants.KeyControl | OleConstants.KeyShift | OleConstants.KeyLeftButton | UnknownKeyBit))
            .IsEqualTo(DragDropKeyStates.ControlKey | DragDropKeyStates.ShiftKey | DragDropKeyStates.LeftMouseButton);
    }

    /// <summary>The drop effects map to the framework's and back, keeping scroll and dropping unknown bits.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EffectsMapOneToOne()
    {
        await Assert.That(OleDragMapping.FromNative(OleConstants.EffectNone)).IsEqualTo(DragDropEffects.None);
        await Assert.That(OleDragMapping.FromNative(OleConstants.EffectCopy)).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(OleDragMapping.FromNative(OleConstants.EffectMove)).IsEqualTo(DragDropEffects.Move);
        await Assert.That(OleDragMapping.FromNative(OleConstants.EffectLink)).IsEqualTo(DragDropEffects.Link);
        await Assert.That(OleDragMapping.FromNative(OleConstants.EffectScroll)).IsEqualTo(DragDropEffects.Scroll);
        await Assert.That(OleDragMapping.FromNative(UnknownEffectBits)).IsEqualTo(DragDropEffects.None);
        await Assert.That(OleDragMapping.ToNative(DragDropEffects.All)).IsEqualTo(OleConstants.EffectCopy | OleConstants.EffectMove | OleConstants.EffectScroll);
        await Assert.That(OleDragMapping.ToNative(DragDropEffects.Link | DragDropEffects.Copy)).IsEqualTo(OleConstants.EffectLink | OleConstants.EffectCopy);
    }

    /// <summary>The drag actions map to the results of <c>QueryContinueDrag</c>.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DragActionsMapToResults()
    {
        await Assert.That(OleDragMapping.ToResult(DragAction.Continue)).IsEqualTo(OleConstants.Ok);
        await Assert.That(OleDragMapping.ToResult(DragAction.Drop)).IsEqualTo(OleConstants.DragDropDrop);
        await Assert.That(OleDragMapping.ToResult(DragAction.Cancel)).IsEqualTo(OleConstants.DragDropCancel);
    }

    /// <summary>The <c>HRESULT</c> constants have the values of the Windows SDK headers.</summary>
    /// <param name="actual">The constant.</param>
    /// <param name="expected">The value in the SDK.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(OleConstants.DragDropDrop, 0x40100)]
    [Arguments(OleConstants.DragDropCancel, 0x40101)]
    [Arguments(OleConstants.DragDropUseDefaultCursors, 0x40102)]
    [Arguments(OleConstants.DataSameFormat, 0x40130)]
    [Arguments(OleConstants.InvalidFormat, unchecked((int)0x80040064))]
    [Arguments(OleConstants.InvalidAspect, unchecked((int)0x80040065))]
    [Arguments(OleConstants.InvalidMedium, unchecked((int)0x80040069))]
    [Arguments(OleConstants.NotImplemented, unchecked((int)0x80004001))]
    public async Task ResultConstantsHaveTheValuesOfTheSdk(int actual, int expected)
    {
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>A completed drag reports the effect, a cancelled one reports the cancel, and a failure lets the drag run inside the process.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DoDragDropResultsAreReported()
    {
        RecordingSink sink = new();
        await Assert.That(OleDragMapping.Report(OleConstants.DragDropDrop, OleConstants.EffectMove, sink)).IsTrue();
        await Assert.That(sink.Completed).IsEqualTo(DragDropEffects.Move);
        await Assert.That(OleDragMapping.Report(OleConstants.DragDropCancel, 0, sink)).IsTrue();
        await Assert.That(sink.WasCancelled).IsTrue();
        RecordingSink failed = new();
        await Assert.That(OleDragMapping.Report(OleConstants.Unexpected, 0, failed)).IsFalse();
        await Assert.That(failed.Completed).IsNull();
        await Assert.That(failed.WasCancelled).IsFalse();
    }

    /// <summary>Builds a 2 by 1 pixel 32-bit DIB.</summary>
    /// <returns>The header and pixels.</returns>
    private static byte[] TwoPixelDib()
    {
        var header = Unsafe.SizeOf<BitmapInfoHeader>();
        var dib = new byte[header + RowBytes];
        BitmapInfoHeader info = new() { Size = (uint)header, Width = PixelWidth, Height = 1, Planes = 1, BitCount = PixelBits };
        MemoryMarshal.Write(dib, in info);
        dib[header] = 1;
        dib[header + SecondPixelOffset] = PixelWidth;
        return dib;
    }

    /// <summary>Records what a drag source sink was told.</summary>
    private sealed class RecordingSink : INativeDragSourceSink
    {
        /// <summary>Gets the effect of the completed drag, or null.</summary>
        internal DragDropEffects? Completed { get; private set; }

        /// <summary>Gets whether the drag was cancelled.</summary>
        internal bool WasCancelled { get; private set; }

        /// <inheritdoc/>
        void INativeDragSourceSink.EffectChanged(DragDropEffects effect)
        {
            // The effect is not needed by these tests.
        }

        /// <inheritdoc/>
        void INativeDragSourceSink.Completed(DragDropEffects effect) => Completed = effect;

        /// <inheritdoc/>
        void INativeDragSourceSink.Cancelled() => WasCancelled = true;
    }
}
