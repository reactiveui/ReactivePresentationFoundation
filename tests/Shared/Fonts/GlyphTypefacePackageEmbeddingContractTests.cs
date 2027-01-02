// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO;
using System.IO.Packaging;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks when package-backed faces read and retain their embedding rights.</summary>
[NotInParallel]
public sealed class GlyphTypefacePackageEmbeddingContractTests
{
    /// <summary>An unread face observes writes to the cached font until its first successful rights read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddingRightsAreReadOncePerInitializedFace()
    {
        using var package = new RegisteredFontPackage();
        var first = new GlyphTypeface(package.Source);
        var unread = new GlyphTypeface(package.Source);
        await using var writer = first.GetFontStream();
        await Assert.That(writer.CanWrite).IsTrue();
        await Assert.That(first.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Installable);

        package.WriteFlags(writer, 0x0108);

        await Assert.That(first.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Installable);
        await Assert.That(unread.EmbeddingRights).IsEqualTo(FontEmbeddingRight.EditableButNoSubsetting);
        await Assert.That(new GlyphTypeface(package.Source).EmbeddingRights).IsEqualTo(FontEmbeddingRight.EditableButNoSubsetting);

        package.WriteFlags(writer, 0x0004);

        await Assert.That(unread.EmbeddingRights).IsEqualTo(FontEmbeddingRight.EditableButNoSubsetting);
        await Assert.That(new GlyphTypeface(package.Source).EmbeddingRights).IsEqualTo(FontEmbeddingRight.PreviewAndPrint);
    }

    /// <summary>Collection faces sharing an OS/2 table retain the rights each one first observed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionFacesCacheEmbeddingRightsIndependently()
    {
        using var package = new RegisteredFontPackage();
        var first = new GlyphTypeface(package.Source);
        var second = new GlyphTypeface(new Uri($"{package.Source.AbsoluteUri}#1"));
        await using var writer = first.GetFontStream();

        await Assert.That(first.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Installable);
        package.WriteFlags(writer, 0x0008);
        await Assert.That(second.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);

        package.WriteFlags(writer, 0x0002);

        await Assert.That(first.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Installable);
        await Assert.That(second.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
    }

    /// <summary>Only the selected face's OS/2 table range matters for embedding rights.</summary>
    /// <param name="tag">The unrelated table tag whose range is corrupted.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x686D7478U)] // hmtx
    [Arguments(0x6E616D65U)] // name
    [Arguments(0x706F7374U)] // post
    public async Task EmbeddingRightsIgnoreUnrelatedTableRanges(uint tag)
    {
        using var package = new RegisteredFontPackage();
        var face = new GlyphTypeface(package.Source);
        await using var writer = face.GetFontStream();
        package.WriteTableOffset(writer, tag, int.MaxValue);
        package.WriteFlags(writer, 0x0008);

        await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
    }

    /// <summary>The second collection face reads its own directory after the first face's OS/2 location is corrupted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddingRightsUseSelectedCollectionFaceDirectory()
    {
        using var package = new RegisteredFontPackage();
        var second = new GlyphTypeface(new Uri($"{package.Source.AbsoluteUri}#1"));
        await using var writer = second.GetFontStream();
        package.WriteOs2Offset(writer, int.MaxValue);
        package.WriteFlags(writer, 0x0008);

        await Assert.That(second.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
    }

    /// <summary>The first rights read follows the selected face's current collection offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddingRightsFollowRedirectedCollectionFace()
    {
        using var package = new RegisteredFontPackage(separateSecondFaceRights: true);
        var secondFaceSource = new Uri($"{package.Source.AbsoluteUri}#1");
        var second = new GlyphTypeface(secondFaceSource);
        await Assert.That(new GlyphTypeface(secondFaceSource).EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);

        await using var writer = second.GetFontStream();
        package.RedirectSecondFaceToFirst(writer);

        await Assert.That(second.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Installable);
    }

    /// <summary>Only the first OS/2 record determines the rights or format error.</summary>
    /// <param name="corruptFirst">Whether to corrupt the first record instead of the duplicate.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmbeddingRightsUseFirstOs2Record(bool corruptFirst)
    {
        using var package = new RegisteredFontPackage();
        var face = new GlyphTypeface(package.Source);
        await using var writer = face.GetFontStream();
        package.DuplicateOs2Record(writer, corruptFirst);
        package.WriteFlags(writer, 0x0008);

        if (corruptFirst)
        {
            await Assert.That(() => face.EmbeddingRights).ThrowsExactly<FileFormatException>();
        }
        else
        {
            await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
        }
    }

    /// <summary>Eviction causes unread rights to use the package part while previously read rights persist.</summary>
    /// <param name="unregister">Whether to unregister the package after eviction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmbeddingRightsAfterEvictionUseThePackageOnFirstRead(bool unregister)
    {
        using var package = new RegisteredFontPackage();
        var read = new GlyphTypeface(package.Source);
        var unread = new GlyphTypeface(package.Source);
        await using var writer = read.GetFontStream();
        package.WriteFlags(writer, 0x0008);
        await Assert.That(read.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);

        const int cacheCapacity = 10;
        for (var index = 0; index < cacheCapacity; index++)
        {
            _ = new GlyphTypeface(package.AddPart($"/Fonts/filler-{index}.ttc"));
        }

        await using (var reopened = unread.GetFontStream())
        {
            await Assert.That(reopened.CanWrite).IsFalse();
        }

        package.WriteFlags(writer, 0x0004);
        if (unregister)
        {
            package.Dispose();
            await Assert.That(() => unread.EmbeddingRights).ThrowsExactly<FileNotFoundException>();
        }
        else
        {
            await Assert.That(unread.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Installable);
            await using var rewarmed = unread.GetFontStream();
            await Assert.That(rewarmed.CanWrite).IsTrue();
        }

        await Assert.That(read.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
    }

    /// <summary>A malformed table location fails a first read and can be repaired in the cached stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedEmbeddingRightsReadCanBeRetriedAfterRepair()
    {
        using var package = new RegisteredFontPackage();
        var face = new GlyphTypeface(package.Source);
        await using var writer = face.GetFontStream();
        package.WriteOs2Offset(writer, int.MaxValue);

        await Assert.That(() => face.EmbeddingRights).ThrowsExactly<FileFormatException>();

        package.WriteOs2Offset(writer, package.Os2Offset);
        package.WriteFlags(writer, 0x0008);
        await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
    }

    /// <summary>Owns an isolated registered package with controlled TrueType collections.</summary>
    private sealed class RegisteredFontPackage : IDisposable
    {
        /// <summary>The OS/2 table tag.</summary>
        private const uint Os2Tag = 0x4F532F32;

        /// <summary>The location of the first face's directory offset in the collection header.</summary>
        private const int FirstFaceOffsetField = 12;

        /// <summary>The location of the second face's directory offset in the collection header.</summary>
        private const int SecondFaceOffsetField = 16;

        /// <summary>The size of a table directory record.</summary>
        private const int TableRecordSize = 16;

        /// <summary>The location of the table offset within a directory record.</summary>
        private const int TableOffsetField = 8;

        /// <summary>The location of the embedding flags within an OS/2 table.</summary>
        private const int FlagsOffset = 8;

        /// <summary>The original collection bytes written into each part.</summary>
        private readonly byte[] _bytes;

        /// <summary>The unique package URI.</summary>
        private readonly Uri _packageUri;

        /// <summary>The registered package.</summary>
        private readonly Package _package;

        /// <summary>The backing ZIP storage.</summary>
        private readonly MemoryStream _storage = new();

        /// <summary>Whether the package and backing storage have been closed.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="RegisteredFontPackage"/> class.</summary>
        /// <param name="separateSecondFaceRights">Whether the second face has its own editable OS/2 table.</param>
        public RegisteredFontPackage(bool separateSecondFaceRights = false)
        {
            var identity = Guid.NewGuid().ToString("N");
            _bytes = ControlledTrueTypeFont.CreateCollection(version2: true, identity);
            Os2Offset = BinaryPrimitives.ReadInt32BigEndian(_bytes.AsSpan(FindTableRecord(_bytes, Os2Tag) + TableOffsetField));
            if (separateSecondFaceRights)
            {
                _bytes = CopyEditableOs2ToSecondFace(_bytes);
            }

            _packageUri = new(Path.Combine(Path.GetTempPath(), $"rpf-glyph-rights-{identity}.xps"));
            _package = Package.Open(_storage, FileMode.Create, FileAccess.ReadWrite);
            Source = AddPart("/Fonts/font.ttc");
            PackageStore.AddPackage(_packageUri, _package);
        }

        /// <summary>Gets the main font part URI.</summary>
        public Uri Source { get; }

        /// <summary>Gets the original offset of the shared OS/2 table.</summary>
        public int Os2Offset { get; }

        /// <summary>Creates another part containing the same original collection bytes.</summary>
        /// <param name="partName">The unique name of the new part.</param>
        /// <returns>The pack URI of the part.</returns>
        public Uri AddPart(string partName)
        {
            var partUri = new Uri(partName, UriKind.Relative);
            var part = _package.CreatePart(partUri, "application/vnd.ms-opentype");
            using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
            stream.Write(_bytes);
            return PackUriHelper.Create(_packageUri, partUri);
        }

        /// <summary>Writes the OS/2 fsType word to a previously opened font stream.</summary>
        /// <param name="stream">The cached package font stream.</param>
        /// <param name="flags">The embedding flags.</param>
        public void WriteFlags(Stream stream, ushort flags)
        {
            Span<byte> bytes = stackalloc byte[sizeof(ushort)];
            BinaryPrimitives.WriteUInt16BigEndian(bytes, flags);
            stream.Position = Os2Offset + FlagsOffset;
            stream.Write(bytes);
        }

        /// <summary>Points the second face at the first face's table directory.</summary>
        /// <param name="stream">The cached package font stream.</param>
        public void RedirectSecondFaceToFirst(Stream stream)
        {
            stream.Position = SecondFaceOffsetField;
            stream.Write(_bytes.AsSpan(FirstFaceOffsetField, sizeof(int)));
        }

        /// <summary>Replaces the record following OS/2 with a duplicate and corrupts one table offset.</summary>
        /// <param name="stream">The cached package font stream.</param>
        /// <param name="corruptFirst">Whether to corrupt the first OS/2 record instead of the duplicate.</param>
        public void DuplicateOs2Record(Stream stream, bool corruptFirst)
        {
            const uint cmapTag = 0x636D6170;
            var first = FindTableRecord(_bytes, Os2Tag);
            stream.Position = FindTableRecord(_bytes, cmapTag);
            stream.Write(_bytes.AsSpan(first, TableRecordSize));
            WriteTableOffset(stream, corruptFirst ? Os2Tag : cmapTag, int.MaxValue);
        }

        /// <summary>Rewrites the first face's OS/2 table location in the font stream.</summary>
        /// <param name="stream">The cached package font stream.</param>
        /// <param name="offset">The new table location.</param>
        public void WriteOs2Offset(Stream stream, int offset) => WriteTableOffset(stream, Os2Tag, offset);

        /// <summary>Rewrites a table location in the first face's directory.</summary>
        /// <param name="stream">The cached package font stream.</param>
        /// <param name="tag">The table whose offset is replaced.</param>
        /// <param name="offset">The new table location.</param>
        public void WriteTableOffset(Stream stream, uint tag, int offset)
        {
            Span<byte> bytes = stackalloc byte[sizeof(int)];
            BinaryPrimitives.WriteInt32BigEndian(bytes, offset);
            stream.Position = FindTableRecord(_bytes, tag) + TableOffsetField;
            stream.Write(bytes);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            PackageStore.RemovePackage(_packageUri);
            _package.Close();
            _storage.Dispose();
        }

        /// <summary>Appends an editable OS/2 copy and points the second face at it.</summary>
        /// <param name="bytes">The original TrueType collection.</param>
        /// <returns>The collection with distinct OS/2 tables.</returns>
        private static byte[] CopyEditableOs2ToSecondFace(byte[] bytes)
        {
            const int tableChecksumField = 4;
            const int tableLengthField = 12;
            const int tableAlignmentMask = 3;
            const ushort editableFlags = 0x0008;
            var record = FindTableRecord(bytes, Os2Tag, SecondFaceOffsetField);
            var offset = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(record + TableOffsetField));
            var length = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(record + tableLengthField));
            var expanded = new byte[bytes.Length + ((length + tableAlignmentMask) & ~tableAlignmentMask)];
            bytes.CopyTo(expanded, 0);
            bytes.AsSpan(offset, length).CopyTo(expanded.AsSpan(bytes.Length));
            BinaryPrimitives.WriteUInt16BigEndian(expanded.AsSpan(bytes.Length + FlagsOffset), editableFlags);
            BinaryPrimitives.WriteInt32BigEndian(expanded.AsSpan(record + TableOffsetField), bytes.Length);
            var checksum = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(record + tableChecksumField));
            BinaryPrimitives.WriteUInt32BigEndian(expanded.AsSpan(record + tableChecksumField), unchecked(checksum + ((uint)editableFlags << 16)));
            return expanded;
        }

        /// <summary>Locates a table record in the selected face's directory.</summary>
        /// <param name="bytes">The original TrueType collection.</param>
        /// <param name="tag">The requested table tag.</param>
        /// <param name="faceOffsetField">The location of the face offset in the collection header.</param>
        /// <returns>The byte location of the table record.</returns>
        private static int FindTableRecord(ReadOnlySpan<byte> bytes, uint tag, int faceOffsetField = FirstFaceOffsetField)
        {
            const int tableCountField = 4;
            const int directoryHeaderSize = 12;
            var faceOffset = BinaryPrimitives.ReadInt32BigEndian(bytes[faceOffsetField..]);
            var count = BinaryPrimitives.ReadUInt16BigEndian(bytes[(faceOffset + tableCountField)..]);
            for (var index = 0; index < count; index++)
            {
                var record = faceOffset + directoryHeaderSize + (index * TableRecordSize);
                if (BinaryPrimitives.ReadUInt32BigEndian(bytes[record..]) == tag)
                {
                    return record;
                }
            }

            throw new InvalidDataException("The controlled font collection has no table with the requested tag.");
        }
    }
}
