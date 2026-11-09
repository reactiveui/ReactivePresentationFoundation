// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks embedded JPEG frame thumbnails against WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class JpegThumbnailContractTests
{
    /// <summary>The encoded primary JPEG fixture.</summary>
    private const string PrimaryJpeg = "exif-primary.jpg";

    /// <summary>The encoded thumbnail JPEG fixture.</summary>
    private const string ThumbnailJpeg = "exif-thumb.jpg";

    /// <summary>Checks the frozen thumbnail, its format and caching, or null for invalid metadata.</summary>
    /// <param name="scenario">The EXIF metadata scenario.</param>
    /// <param name="bigEndian">Whether TIFF integers are big endian.</param>
    /// <param name="onDemand">Whether the stream is cached on demand.</param>
    /// <param name="preserve">Whether to request native pixel preservation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false, false, true)]
    [Arguments(0, false, true, true)]
    [Arguments(0, true, false, true)]
    [Arguments(0, true, true, true)]
    [Arguments(0, false, false, false)]
    [Arguments(0, true, true, false)]
    [Arguments(1, false, false, true)]
    [Arguments(2, false, false, true)]
    [Arguments(3, false, false, true)]
    [Arguments(4, false, false, true)]
    [Arguments(5, false, false, true)]
    [Arguments(6, false, false, true)]
    [Arguments(7, false, false, true)]
    [Arguments(8, false, false, true)]
    [Arguments(9, true, false, true)]
    [Arguments(10, false, false, true)]
    [Arguments(8, true, false, true)]
    [Arguments(10, true, false, true)]
    [Arguments(11, false, false, true)]
    [Arguments(11, true, false, true)]
    [Arguments(12, false, false, true)]
    [Arguments(12, true, false, true)]
    public async Task ExifThumbnailMatchesWpf(int scenario, bool bigEndian, bool onDemand, bool preserve)
    {
        const int Dpi = 96;
        const int ColorBytes = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] bytes = BuildJpeg(scenario, bigEndian);
        await using var stream = new MemoryStream(bytes);
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        const int ExtremeMetadata = 8;
        if (scenario >= ExtremeMetadata)
        {
            await AssertExtremeMetadata(stream, options, scenario, onDemand);
            return;
        }

        var decoder = BitmapDecoder.Create(stream, options, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var thumbnail = frame.Thumbnail;
        await Assert.That(decoder.Thumbnail).IsNull();
        if (scenario != 0)
        {
            await Assert.That(thumbnail).IsNull();
            return;
        }

        await Assert.That(thumbnail).IsNotNull();
        await Assert.That(ReferenceEquals(thumbnail, frame.Thumbnail)).IsTrue();
        await Assert.That(ReferenceEquals(thumbnail, ((BitmapFrame)frame.Clone()).Thumbnail)).IsTrue();
        await Assert.That(thumbnail!.IsFrozen).IsTrue();
        await Assert.That(thumbnail.Format).IsEqualTo(PixelFormats.Bgr24);
        await Assert.That(thumbnail.PixelWidth).IsEqualTo(1);
        await Assert.That(thumbnail.PixelHeight).IsEqualTo(1);
        await Assert.That(thumbnail.DpiX).IsEqualTo(Dpi);
        await Assert.That(thumbnail.DpiY).IsEqualTo(Dpi);
        byte[] pixel = new byte[ColorBytes];
        thumbnail.CopyPixels(pixel, pixel.Length, 0);
        await Assert.That(Convert.ToHexString(pixel)).IsEqualTo("01FF00");
    }

    /// <summary>OnDemand does not reject the tested malformed thumbnail directories.</summary>
    /// <param name="scenario">The malformed metadata case.</param>
    /// <param name="bigEndian">Whether the TIFF data is big endian.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(8, false)]
    [Arguments(10, false)]
    [Arguments(12, true)]
    public async Task OnDemandIgnoresMalformedThumbnailMetadata(int scenario, bool bigEndian)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(BuildJpeg(scenario, bigEndian));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNull();
    }

    /// <summary>DelayCreation does not defer OnLoad metadata validation.</summary>
    /// <param name="scenario">The malformed metadata case.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(8)]
    [Arguments(10)]
    public async Task OnLoadValidatesEvenWhenCreationIsDelayed(int scenario)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(BuildJpeg(scenario, false));
        await AssertExtremeMetadata(stream, BitmapCreateOptions.DelayCreation, scenario, false);
    }

    /// <summary>Range validation depends on the presence of the thumbnail fields.</summary>
    /// <param name="scenario">The metadata case.</param>
    /// <param name="throws">Whether the declared range overflows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(13, false)]
    [Arguments(14, true)]
    [Arguments(15, false)]
    public async Task OnLoadRequiresThumbnailFieldsForRangeValidation(int scenario, bool throws)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(BuildJpeg(scenario, false));
        if (throws)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<OverflowException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNull();
    }

    /// <summary>OnLoad validates every EXIF segment, even after a valid one.</summary>
    /// <param name="malformedFirst">Whether the malformed segment comes first.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OnLoadValidatesMultipleExifSegments(bool malformedFirst)
    {
        const int MalformedOffset = 8;
        const int SegmentLengthOffset = 4;
        const int SegmentMarkerOffset = 2;
        const int MarkerSize = 2;
        byte[] valid = BuildJpeg(0, false);
        byte[] malformed = BuildJpeg(MalformedOffset, false);
        byte[] first = malformedFirst ? malformed : valid;
        byte[] second = malformedFirst ? valid : malformed;
        int segmentLength = BinaryPrimitives.ReadUInt16BigEndian(second.AsSpan(SegmentLengthOffset)) + MarkerSize;
        byte[] combined = new byte[first.Length + segmentLength];
        first.AsSpan(0, MarkerSize).CopyTo(combined);
        second.AsSpan(SegmentMarkerOffset, segmentLength).CopyTo(combined.AsSpan(MarkerSize));
        first.AsSpan(MarkerSize).CopyTo(combined.AsSpan(MarkerSize + segmentLength));
        await using var stream = new MemoryStream(combined);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad)).ThrowsExactly<OverflowException>();
    }

    /// <summary>Uses the first decodable thumbnail among multiple EXIF segments.</summary>
    /// <param name="firstScenario">The first thumbnail metadata case.</param>
    /// <param name="secondScenario">The second thumbnail metadata case.</param>
    /// <param name="expectedWidth">The expected thumbnail width, or zero for no thumbnail.</param>
    /// <param name="onDemand">Whether to use on-demand caching.</param>
    /// <param name="bigEndian">Whether TIFF fields are big endian.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 16, 1, false, false)]
    [Arguments(16, 0, 3, false, true)]
    [Arguments(1, 0, 1, false, true)]
    [Arguments(5, 16, 3, false, false)]
    [Arguments(1, 5, 0, false, false)]
    [Arguments(8, 0, 1, true, false)]
    [Arguments(0, 8, 1, true, true)]
    [Arguments(16, 0, 3, true, false)]
    public async Task FirstUsableExifThumbnailWins(int firstScenario, int secondScenario, int expectedWidth, bool onDemand, bool bigEndian)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] first = BuildSelectionJpeg(firstScenario, bigEndian);
        byte[] second = BuildSelectionJpeg(secondScenario, bigEndian);
        await using var stream = new MemoryStream(CombineExifSegments(first, second));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        var thumbnail = decoder.Frames[0].Thumbnail;
        if (expectedWidth == 0)
        {
            await Assert.That(thumbnail).IsNull();
            return;
        }

        await Assert.That(thumbnail).IsNotNull();
        await Assert.That(thumbnail!.PixelWidth).IsEqualTo(expectedWidth);
        await Assert.That(thumbnail.IsFrozen).IsTrue();
    }

    /// <summary>WPF uses the embedded JPEG for the tested compression values except uncompressed data.</summary>
    /// <param name="value">The TIFF compression value.</param>
    /// <param name="missing">Whether the compression tag is absent.</param>
    /// <param name="onDemand">Whether to use on-demand caching.</param>
    /// <param name="bigEndian">Whether TIFF fields are big endian.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, false, false, false)]
    [Arguments(1, false, false, true)]
    [Arguments(2, false, true, true)]
    [Arguments(6, false, false, false)]
    [Arguments(7, false, false, true)]
    [Arguments(255, false, true, false)]
    [Arguments(65_535, false, false, false)]
    [Arguments(0, true, false, true)]
    public async Task CompressionValuesMatchWpf(int value, bool missing, bool onDemand, bool bigEndian)
    {
        const int CompressionEntryOffset = 28;
        const ushort CompressionTag = 0x0103;
        const ushort ShortType = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0, bigEndian);
        WriteEntry(jpeg.AsSpan(CompressionEntryOffset), missing ? (ushort)0 : CompressionTag, ShortType, (uint)value, bigEndian);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        var thumbnail = decoder.Frames[0].Thumbnail;
        if (value == 1 && !missing)
        {
            await Assert.That(thumbnail).IsNull();
            return;
        }

        await Assert.That(thumbnail).IsNotNull();
        await Assert.That(thumbnail!.PixelWidth).IsEqualTo(1);
    }

    /// <summary>OnLoad validates thumbnail TIFF field types and scalar counts.</summary>
    /// <param name="field">The thumbnail field index: compression, offset, or length.</param>
    /// <param name="type">The TIFF type.</param>
    /// <param name="count">The TIFF element count.</param>
    /// <param name="bigEndian">Whether TIFF fields are big endian.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, 1, 1, false)]
    [Arguments(0, 4, 1, true)]
    [Arguments(1, 1, 1, true)]
    [Arguments(2, 5, 1, false)]
    [Arguments(0, 3, 2, true)]
    [Arguments(1, 4, 2, false)]
    [Arguments(2, 4, 2, true)]
    public async Task OnLoadRejectsInvalidThumbnailFieldTypesAndCounts(int field, ushort type, uint count, bool bigEndian)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(BuildTypedThumbnailJpeg(field, type, count, bigEndian));
        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>OnDemand tolerates the tested invalid thumbnail field types and counts.</summary>
    /// <param name="field">The thumbnail field index: compression, offset, or length.</param>
    /// <param name="type">The TIFF type.</param>
    /// <param name="count">The TIFF element count.</param>
    /// <param name="hasThumbnail">Whether WPF exposes a thumbnail.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, 1, 1, true)]
    [Arguments(1, 1, 1, false)]
    [Arguments(2, 5, 1, false)]
    [Arguments(0, 3, 2, true)]
    [Arguments(1, 4, 2, false)]
    [Arguments(2, 4, 2, false)]
    public async Task OnDemandToleratesInvalidThumbnailFields(int field, ushort type, uint count, bool hasThumbnail)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(BuildTypedThumbnailJpeg(field, type, count, false));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        await Assert.That(decoder.Frames[0].Thumbnail is not null).IsEqualTo(hasThumbnail);
    }

    /// <summary>OnLoad includes tested zero-count compression and short lengths in range validation.</summary>
    /// <param name="field">The altered field index.</param>
    /// <param name="bigEndian">Whether TIFF fields are big endian.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(2, false)]
    public async Task OnLoadChecksRangeWithAlternateFieldShapes(int field, bool bigEndian)
    {
        const int OffsetValue = 48;
        const int CompressionValue = 36;
        const ushort ShortType = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildTypedThumbnailJpeg(field, ShortType, field == 0 ? 0U : 1U, bigEndian);
        Write32(jpeg.AsSpan(OffsetValue), uint.MaxValue, bigEndian);
        if (field == 0)
        {
            Write32(jpeg.AsSpan(CompressionValue), 0, bigEndian);
        }

        await using var stream = new MemoryStream(jpeg);
        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<OverflowException>();
    }

    /// <summary>OnLoad validates fields in thumbnail lookup order when other fields are absent.</summary>
    /// <param name="field">The invalid field index.</param>
    /// <param name="missingField">The field index to remove.</param>
    /// <param name="throws">Whether WPF rejects the invalid field.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, 1, true)]
    [Arguments(1, 0, false)]
    [Arguments(1, 2, true)]
    [Arguments(2, 0, false)]
    [Arguments(2, 1, false)]
    public async Task OnLoadValidationDependsOnEarlierFields(int field, int missingField, bool throws)
    {
        const int FirstEntry = 28;
        const int EntrySize = 12;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildTypedThumbnailJpeg(field, 1, 1, false);
        Write16(jpeg.AsSpan(FirstEntry + (missingField * EntrySize)), 0, false);
        await using var stream = new MemoryStream(jpeg);
        if (throws)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<FileFormatException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNull();
    }

    /// <summary>Duplicate offset entries follow WPF's tested selection and validation order.</summary>
    /// <param name="firstType">The type of the first offset entry.</param>
    /// <param name="throws">Whether the first entry causes a validation error.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, true)]
    [Arguments(3, false)]
    public async Task OnLoadHandlesDuplicateOffsetEntries(ushort firstType, bool throws)
    {
        const int MarkerLengthOffset = 4;
        const int CountOffset = 26;
        const int OffsetEntry = 40;
        const int NewEntry = 64;
        const int EntrySize = 12;
        const int NewThumbnailOffset = 68;
        const ushort EntryCount = 4;
        const ushort OffsetTag = 0x0201;
        const ushort LongType = 4;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] original = BuildJpeg(0, false);
        byte[] jpeg = new byte[original.Length + EntrySize];
        original.AsSpan(0, NewEntry).CopyTo(jpeg);
        original.AsSpan(NewEntry).CopyTo(jpeg.AsSpan(NewEntry + EntrySize));
        ushort length = BinaryPrimitives.ReadUInt16BigEndian(original.AsSpan(MarkerLengthOffset));
        BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(MarkerLengthOffset), (ushort)(length + EntrySize));
        Write16(jpeg.AsSpan(CountOffset), EntryCount, false);
        WriteEntry(jpeg.AsSpan(OffsetEntry), OffsetTag, firstType, NewThumbnailOffset, false);
        WriteEntry(jpeg.AsSpan(NewEntry), OffsetTag, LongType, NewThumbnailOffset, false);
        await using var stream = new MemoryStream(jpeg);
        if (throws)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<FileFormatException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNotNull();
    }

    /// <summary>The first usable duplicate offset determines the embedded JPEG.</summary>
    /// <param name="firstRed">Whether the first offset points to the red image.</param>
    /// <param name="onDemand">Whether to use on-demand caching.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task FirstDuplicateOffsetDeterminesThumbnail(bool firstRed, bool onDemand)
    {
        const int RedWidth = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(BuildDuplicateThumbnailJpeg(firstRed));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail!.PixelWidth).IsEqualTo(firstRed ? RedWidth : 1);
    }

    /// <summary>The first usable compression tag controls thumbnail availability.</summary>
    /// <param name="first">The first compression value.</param>
    /// <param name="second">The second compression value.</param>
    /// <param name="onDemand">Whether to use on-demand caching.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(6, 1, false)]
    [Arguments(1, 6, false)]
    [Arguments(6, 1, true)]
    [Arguments(1, 6, true)]
    [Arguments(0, 1, false)]
    [Arguments(1, 0, false)]
    [Arguments(0, 1, true)]
    [Arguments(1, 0, true)]
    public async Task FirstDuplicateCompressionDeterminesThumbnail(uint first, uint second, bool onDemand)
    {
        const int CompressionEntry = 28;
        const int DuplicateEntry = 64;
        const ushort CompressionTag = 0x0103;
        const ushort ShortType = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildDuplicateThumbnailJpeg(false);
        WriteEntry(jpeg.AsSpan(CompressionEntry), CompressionTag, ShortType, first, false);
        WriteEntry(jpeg.AsSpan(DuplicateEntry), CompressionTag, ShortType, second, false);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail is not null).IsEqualTo(first != 1);
    }

    /// <summary>A zero offset is skipped when another duplicate offset is usable.</summary>
    /// <param name="firstZero">Whether the first offset is zero.</param>
    /// <param name="onDemand">Whether to use on-demand caching.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task DuplicateZeroOffsetIsSkipped(bool firstZero, bool onDemand)
    {
        const int FirstValue = 48;
        const int SecondValue = 72;
        const int RedWidth = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildDuplicateThumbnailJpeg(false);
        Write32(jpeg.AsSpan(firstZero ? FirstValue : SecondValue), 0, false);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail!.PixelWidth).IsEqualTo(firstZero ? RedWidth : 1);
    }

    /// <summary>A zero thumbnail length is skipped when another duplicate length is usable.</summary>
    /// <param name="firstZero">Whether the first length is zero.</param>
    /// <param name="onDemand">Whether to use on-demand caching.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task DuplicateZeroLengthIsSkipped(bool firstZero, bool onDemand)
    {
        const int FirstEntry = 52;
        const int SecondEntry = 64;
        const ushort LengthTag = 0x0202;
        const ushort LongType = 4;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildDuplicateThumbnailJpeg(false);
        uint length = (uint)(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, ThumbnailJpeg))).Length;
        WriteEntry(jpeg.AsSpan(FirstEntry), LengthTag, LongType, firstZero ? 0 : length, false);
        WriteEntry(jpeg.AsSpan(SecondEntry), LengthTag, LongType, firstZero ? length : 0, false);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail!.PixelWidth).IsEqualTo(1);
    }

    /// <summary>A nonzero out-of-range duplicate is not skipped in favor of a later value.</summary>
    /// <param name="lengthField">Whether to duplicate the length rather than the offset.</param>
    /// <param name="firstInvalid">Whether the first value is out of range.</param>
    /// <param name="onDemand">Whether to use on-demand caching.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, true, false)]
    [Arguments(false, false, true)]
    [Arguments(true, true, true)]
    [Arguments(true, false, false)]
    public async Task DuplicateOutOfRangeValueIsNotSkipped(bool lengthField, bool firstInvalid, bool onDemand)
    {
        const int OffsetEntry = 40;
        const int LengthEntry = 52;
        const int DuplicateEntry = 64;
        const ushort OffsetTag = 0x0201;
        const ushort LengthTag = 0x0202;
        const ushort LongType = 4;
        const uint Invalid = 60_000;
        const uint FirstOffset = 68;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildDuplicateThumbnailJpeg(false);
        uint valid = lengthField ? (uint)(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, ThumbnailJpeg))).Length : FirstOffset;
        ushort tag = lengthField ? LengthTag : OffsetTag;
        WriteEntry(jpeg.AsSpan(lengthField ? LengthEntry : OffsetEntry), tag, LongType, firstInvalid ? Invalid : valid, false);
        WriteEntry(jpeg.AsSpan(DuplicateEntry), tag, LongType, firstInvalid ? valid : Invalid, false);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail is not null).IsEqualTo(!firstInvalid);
    }

    /// <summary>WPF ignores thumbnail fields whose indirect arrays exceed the EXIF payload.</summary>
    /// <param name="field">The thumbnail field index.</param>
    /// <param name="hasThumbnail">Whether the remaining fields yield a thumbnail.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(2, false)]
    public async Task OnLoadSkipsOutOfBoundsFieldArrays(int field, bool hasThumbnail)
    {
        const ushort ShortType = 3;
        const ushort LongType = 4;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildTypedThumbnailJpeg(field, field == 0 ? ShortType : LongType, ushort.MaxValue, false);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail is not null).IsEqualTo(hasThumbnail);
    }

    /// <summary>A short offset counts as present for length validation; an unknown type does not.</summary>
    /// <param name="offsetType">The offset field's TIFF type.</param>
    /// <param name="throws">Whether the malformed length is validated.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(3, true)]
    public async Task OnLoadDistinguishesUnknownAndShortOffsets(ushort offsetType, bool throws)
    {
        const int OffsetTypePosition = 42;
        const int LengthField = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildTypedThumbnailJpeg(LengthField, 1, 1, false);
        Write16(jpeg.AsSpan(OffsetTypePosition), offsetType, false);
        await using var stream = new MemoryStream(jpeg);
        if (throws)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<FileFormatException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNull();
    }

    /// <summary>Builds two distinct JPEG thumbnails addressed by duplicate offset tags.</summary>
    /// <param name="firstRed">Whether to store the red thumbnail first.</param>
    /// <returns>The JPEG fixture.</returns>
    private static byte[] BuildDuplicateThumbnailJpeg(bool firstRed)
    {
        const int MarkerLengthOffset = 4;
        const int CountOffset = 26;
        const int OffsetEntry = 40;
        const int NewEntry = 64;
        const int EntrySize = 12;
        const int EmbeddedJpegOffset = 68;
        const int FirstTiffOffset = 68;
        const ushort EntryCount = 4;
        const ushort OffsetTag = 0x0201;
        const ushort LongType = 4;
        byte[] original = BuildJpeg(0, false);
        byte[] red = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, PrimaryJpeg));
        byte[] green = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, ThumbnailJpeg));
        ushort length = BinaryPrimitives.ReadUInt16BigEndian(original.AsSpan(MarkerLengthOffset));
        int endOfSegment = MarkerLengthOffset + length;
        byte[] jpeg = new byte[original.Length + EntrySize + red.Length];
        original.AsSpan(0, NewEntry).CopyTo(jpeg);
        original.AsSpan(NewEntry, endOfSegment - NewEntry).CopyTo(jpeg.AsSpan(NewEntry + EntrySize));
        original.AsSpan(endOfSegment).CopyTo(jpeg.AsSpan(endOfSegment + EntrySize + red.Length));
        (firstRed ? red : green).CopyTo(jpeg, EmbeddedJpegOffset + EntrySize);
        (firstRed ? green : red).CopyTo(jpeg, endOfSegment + EntrySize);
        BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(MarkerLengthOffset), (ushort)(length + EntrySize + red.Length));
        Write16(jpeg.AsSpan(CountOffset), EntryCount, false);
        WriteEntry(jpeg.AsSpan(OffsetEntry), OffsetTag, LongType, FirstTiffOffset, false);
        WriteEntry(jpeg.AsSpan(NewEntry), OffsetTag, LongType, (uint)(FirstTiffOffset + red.Length), false);
        return jpeg;
    }

    /// <summary>Changes one thumbnail TIFF entry's type and count.</summary>
    /// <param name="field">The index of the thumbnail field.</param>
    /// <param name="type">The TIFF type.</param>
    /// <param name="count">The TIFF count.</param>
    /// <param name="bigEndian">Whether TIFF fields are big endian.</param>
    /// <returns>The JPEG fixture.</returns>
    private static byte[] BuildTypedThumbnailJpeg(int field, ushort type, uint count, bool bigEndian)
    {
        const int FirstEntry = 28;
        const int EntrySize = 12;
        const int TypeOffset = 2;
        const int CountOffset = 4;
        byte[] jpeg = BuildJpeg(0, bigEndian);
        int entry = FirstEntry + (field * EntrySize);
        Write16(jpeg.AsSpan(entry + TypeOffset), type, bigEndian);
        Write32(jpeg.AsSpan(entry + CountOffset), count, bigEndian);
        return jpeg;
    }

    /// <summary>Builds a fixture with either the green or the distinct red JPEG thumbnail.</summary>
    /// <param name="scenario">The metadata case, with 16 selecting the red thumbnail.</param>
    /// <param name="bigEndian">Whether TIFF fields are big endian.</param>
    /// <returns>The JPEG fixture.</returns>
    private static byte[] BuildSelectionJpeg(int scenario, bool bigEndian)
    {
        const int AlternateThumbnail = 16;
        const int EmbeddedJpegOffset = 68;
        byte[] jpeg = BuildJpeg(scenario == AlternateThumbnail ? 0 : scenario, bigEndian);
        if (scenario == AlternateThumbnail)
        {
            byte[] red = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, PrimaryJpeg));
            red.CopyTo(jpeg, EmbeddedJpegOffset);
        }

        return jpeg;
    }

    /// <summary>Prepends the first image's EXIF segment to the second image.</summary>
    /// <param name="first">The image containing the earlier segment.</param>
    /// <param name="second">The image containing the later segment.</param>
    /// <returns>The combined image.</returns>
    private static byte[] CombineExifSegments(byte[] first, byte[] second)
    {
        const int MarkerSize = 2;
        const int SegmentLengthOffset = 4;
        int segmentLength = BinaryPrimitives.ReadUInt16BigEndian(first.AsSpan(SegmentLengthOffset)) + MarkerSize;
        byte[] combined = new byte[second.Length + segmentLength];
        second.AsSpan(0, MarkerSize).CopyTo(combined);
        first.AsSpan(MarkerSize, segmentLength).CopyTo(combined.AsSpan(MarkerSize));
        second.AsSpan(MarkerSize).CopyTo(combined.AsSpan(MarkerSize + segmentLength));
        return combined;
    }

    /// <summary>Checks creation-time validation of extreme TIFF metadata values.</summary>
    /// <param name="stream">The encoded JPEG stream.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <param name="scenario">The corruption scenario.</param>
    /// <param name="onDemand">Whether metadata should be read on demand.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertExtremeMetadata(Stream stream, BitmapCreateOptions options, int scenario, bool onDemand)
    {
        const int ExtremeMetadata = 8;
        const int HugeIfdOffset = 9;
        const int MaximumRange = 11;
        await Assert.That(scenario).IsGreaterThanOrEqualTo(ExtremeMetadata);
        if (scenario == MaximumRange || (onDemand && scenario != HugeIfdOffset))
        {
            var decoder = BitmapDecoder.Create(stream, options, onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad);
            await Assert.That(decoder.Frames[0].Thumbnail).IsNull();
            return;
        }

        if (scenario == HugeIfdOffset)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad)).ThrowsExactly<OverflowException>();
            return;
        }

        const int HugeEntryCount = 10;
        if (scenario == HugeEntryCount)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
        }
        else
        {
            await Assert.That(() => BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad)).ThrowsExactly<OverflowException>();
        }
    }

    /// <summary>Builds an EXIF APP1 segment around a small JPEG fixture.</summary>
    /// <param name="scenario">The metadata scenario.</param>
    /// <param name="bigEndian">Whether TIFF integers are big endian.</param>
    /// <returns>The encoded JPEG.</returns>
    private static byte[] BuildJpeg(int scenario, bool bigEndian)
    {
        const int NoExif = 6;
        const int JfifRgb = 7;
        const int InvalidData = 5;
        const int EmptyLength = 1;
        const int LongLength = 2;
        const int InvalidOffset = 3;
        const int InvalidCompression = 4;
        const int HeaderSize = 56;
        const int MaximumUShort = ushort.MaxValue;
        const int TiffMagicOffset = 2;
        const ushort TiffMagic = 42;
        const int Ifd0PointerOffset = 4;
        const int Ifd0Offset = 8;
        const int Ifd1PointerOffset = 10;
        const int Ifd1Offset = 14;
        const int FirstEntryOffset = 16;
        const int SecondEntryOffset = 28;
        const int ThirdEntryOffset = 40;
        const ushort EntryCount = 3;
        const ushort ShortType = 3;
        const ushort LongType = 4;
        const uint JpegCompression = 6;
        byte[] jpeg = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, PrimaryJpeg));
        if (scenario == NoExif)
        {
            return jpeg;
        }

        if (scenario == JfifRgb)
        {
            return InsertJfif(jpeg);
        }

        byte[] thumb = scenario == InvalidData ? Convert.FromHexString("01020304") : File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, ThumbnailJpeg));
        byte[] tiff = new byte[HeaderSize + thumb.Length];
        tiff[0] = (byte)(bigEndian ? 'M' : 'I');
        tiff[1] = tiff[0];
        Write16(tiff.AsSpan(TiffMagicOffset), TiffMagic, bigEndian);
        Write32(tiff.AsSpan(Ifd0PointerOffset), Ifd0Offset, bigEndian);
        Write32(tiff.AsSpan(Ifd1PointerOffset), Ifd1Offset, bigEndian);
        Write16(tiff.AsSpan(Ifd1Offset), EntryCount, bigEndian);
        WriteEntry(tiff.AsSpan(FirstEntryOffset), 0x0103, ShortType, scenario == InvalidCompression ? 1 : JpegCompression, bigEndian);
        WriteEntry(tiff.AsSpan(SecondEntryOffset), 0x0201, LongType, (uint)(scenario == InvalidOffset ? MaximumUShort : HeaderSize), bigEndian);
        uint length = (uint)thumb.Length;
        if (scenario == EmptyLength)
        {
            length = 0;
        }
        else if (scenario == LongLength)
        {
            length = MaximumUShort;
        }

        WriteEntry(tiff.AsSpan(ThirdEntryOffset), 0x0202, LongType, length, bigEndian);
        ApplyCorruption(tiff, scenario, bigEndian);
        thumb.CopyTo(tiff, HeaderSize);

        return InsertExif(jpeg, tiff);
    }

    /// <summary>Applies out-of-range TIFF offsets or entry counts for malformed metadata tests.</summary>
    /// <param name="tiff">The TIFF payload.</param>
    /// <param name="scenario">The requested corruption.</param>
    /// <param name="bigEndian">Whether TIFF integers are big endian.</param>
    private static void ApplyCorruption(byte[] tiff, int scenario, bool bigEndian)
    {
        const int HugeThumbnailOffset = 8;
        const int HugeIfdOffset = 9;
        const int HugeEntryCount = 10;
        const int MaximumRange = 11;
        const int OverflowRange = 12;
        const int Ifd0PointerOffset = 4;
        const int Ifd1CountOffset = 14;
        const int ThumbnailOffsetEntry = 28;
        const ushort LongType = 4;
        if (scenario == HugeThumbnailOffset)
        {
            WriteEntry(tiff.AsSpan(ThumbnailOffsetEntry), 0x0201, LongType, uint.MaxValue, bigEndian);
        }
        else if (scenario == HugeIfdOffset)
        {
            Write32(tiff.AsSpan(Ifd0PointerOffset), uint.MaxValue, bigEndian);
        }
        else if (scenario == HugeEntryCount)
        {
            Write16(tiff.AsSpan(Ifd1CountOffset), ushort.MaxValue, bigEndian);
        }
        else if (scenario is MaximumRange or OverflowRange)
        {
            const int HeaderSize = 56;
            uint length = (uint)(tiff.Length - HeaderSize);
            uint offset = uint.MaxValue - length + (scenario == OverflowRange ? 1U : 0U);
            WriteEntry(tiff.AsSpan(ThumbnailOffsetEntry), 0x0201, LongType, offset, bigEndian);
        }
        else
        {
            ApplyFieldCorruption(tiff, scenario, bigEndian);
        }
    }

    /// <summary>Changes thumbnail field presence or compression for range-validation tests.</summary>
    /// <param name="tiff">The TIFF payload.</param>
    /// <param name="scenario">The metadata case.</param>
    /// <param name="bigEndian">Whether TIFF integers are big endian.</param>
    private static void ApplyFieldCorruption(byte[] tiff, int scenario, bool bigEndian)
    {
        const int MissingCompression = 13;
        const int OtherCompression = 14;
        const int MissingLength = 15;
        const int CompressionEntry = 16;
        const int ThumbnailOffsetEntry = 28;
        const int LengthEntry = 40;
        const ushort ShortType = 3;
        const ushort LongType = 4;
        if (scenario is not (MissingCompression or OtherCompression or MissingLength))
        {
            return;
        }

        WriteEntry(tiff.AsSpan(ThumbnailOffsetEntry), 0x0201, LongType, uint.MaxValue, bigEndian);
        if (scenario == MissingCompression)
        {
            WriteEntry(tiff.AsSpan(CompressionEntry), 0, ShortType, 0, bigEndian);
        }
        else if (scenario == OtherCompression)
        {
            WriteEntry(tiff.AsSpan(CompressionEntry), 0x0103, ShortType, 1, bigEndian);
        }
        else
        {
            WriteEntry(tiff.AsSpan(LengthEntry), 0, LongType, 0, bigEndian);
        }
    }

    /// <summary>Inserts a JFIF segment containing an RGB thumbnail.</summary>
    /// <param name="jpeg">The primary encoded JPEG.</param>
    /// <returns>The encoded JPEG with the extra segment.</returns>
    private static byte[] InsertJfif(byte[] jpeg)
    {
        byte[] segment = Convert.FromHexString("FFE000134A4649460001010000010001010100FF00");
        byte[] result = new byte[jpeg.Length + segment.Length];
        jpeg.AsSpan(0, sizeof(ushort)).CopyTo(result);
        segment.CopyTo(result, sizeof(ushort));
        jpeg.AsSpan(sizeof(ushort)).CopyTo(result.AsSpan(sizeof(ushort) + segment.Length));
        return result;
    }

    /// <summary>Inserts TIFF metadata as the first JPEG EXIF segment.</summary>
    /// <param name="jpeg">The primary encoded JPEG.</param>
    /// <param name="tiff">The TIFF metadata payload.</param>
    /// <returns>A JPEG with the EXIF segment.</returns>
    private static byte[] InsertExif(byte[] jpeg, byte[] tiff)
    {
        const int AppHeaderSize = 10;
        const int JpegMarkerSize = 2;
        const int AppLengthOffset = 4;
        const int AppLengthOverhead = 8;
        const int ExifOffset = 6;
        const int TiffOffset = 12;
        byte[] result = new byte[jpeg.Length + AppHeaderSize + tiff.Length];
        jpeg.AsSpan(0, JpegMarkerSize).CopyTo(result);
        result[JpegMarkerSize] = 0xff;
        result[JpegMarkerSize + 1] = 0xe1;
        BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(AppLengthOffset), checked((ushort)(tiff.Length + AppLengthOverhead)));
        "Exif\0\0"u8.CopyTo(result.AsSpan(ExifOffset));
        tiff.CopyTo(result, TiffOffset);
        jpeg.AsSpan(JpegMarkerSize).CopyTo(result.AsSpan(TiffOffset + tiff.Length));
        return result;
    }

    /// <summary>Writes one TIFF entry with an inline scalar.</summary>
    /// <param name="entry">The destination entry.</param>
    /// <param name="tag">The tag number.</param>
    /// <param name="type">The TIFF scalar type.</param>
    /// <param name="value">The scalar value.</param>
    /// <param name="bigEndian">Whether TIFF integers are big endian.</param>
    private static void WriteEntry(Span<byte> entry, ushort tag, ushort type, uint value, bool bigEndian)
    {
        const int ValueOffset = 8;
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int ShortType = 3;
        Write16(entry, tag, bigEndian);
        Write16(entry[TypeOffset..], type, bigEndian);
        Write32(entry[CountOffset..], 1, bigEndian);
        if (type == ShortType)
        {
            Write16(entry[ValueOffset..], (ushort)value, bigEndian);
        }
        else
        {
            Write32(entry[ValueOffset..], value, bigEndian);
        }
    }

    /// <summary>Writes an unsigned short in TIFF byte order.</summary>
    /// <param name="destination">The destination bytes.</param>
    /// <param name="value">The value.</param>
    /// <param name="bigEndian">Whether to use big endian.</param>
    private static void Write16(Span<byte> destination, ushort value, bool bigEndian)
    {
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt16BigEndian(destination, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt16LittleEndian(destination, value);
        }
    }

    /// <summary>Writes an unsigned integer in TIFF byte order.</summary>
    /// <param name="destination">The destination bytes.</param>
    /// <param name="value">The value.</param>
    /// <param name="bigEndian">Whether to use big endian.</param>
    private static void Write32(Span<byte> destination, uint value, bool bigEndian)
    {
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(destination, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(destination, value);
        }
    }
}
