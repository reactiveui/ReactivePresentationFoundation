// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the shell formats of virtual files, item id lists, metafiles and drag images, and their delivery through the managed data object.</summary>
public sealed class OleShellFormatTests
{
    /// <summary>The size of the width and height of the test drag image.</summary>
    private const int ImageSide = 2;

    /// <summary>The offset of the test drag image.</summary>
    private const int ImageOffset = 5;

    /// <summary>A mapping mode.</summary>
    private const int MappingMode = 8;

    /// <summary>A width of a metafile picture.</summary>
    private const int PictureWidth = 100;

    /// <summary>A height of a metafile picture.</summary>
    private const int PictureHeight = 200;

    /// <summary>The length of the contents of the second file.</summary>
    private const int ContentLength = 3;

    /// <summary>The number of files in the descriptor of the tests.</summary>
    private const int FileCount = 2;

    /// <summary>The file attributes of the archive flag.</summary>
    private const uint ArchiveAttribute = 0x20;

    /// <summary>The bits of a metafile and the contents of a file.</summary>
    private static readonly byte[] Bits = "xyz"u8.ToArray();

    /// <summary>The contents of the first file.</summary>
    private static readonly byte[] One = "a"u8.ToArray();

    /// <summary>A folder id list.</summary>
    private static readonly byte[] Folder = "fold"u8.ToArray();

    /// <summary>The first item id list.</summary>
    private static readonly byte[] ItemOne = "item1"u8.ToArray();

    /// <summary>The second item id list.</summary>
    private static readonly byte[] ItemTwo = "item22"u8.ToArray();

    /// <summary>The names of the contents of files, by file index.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FileContentsRecordNamesRoundTrip()
    {
        await Assert.That(OleFormatMap.FileContentsRecord(0)).IsEqualTo("FileContents");
        await Assert.That(OleFormatMap.FileContentsRecord(FileCount)).IsEqualTo("FileContents#2");
        await Assert.That(OleFormatMap.FileContentsIndex("FileContents")).IsEqualTo(0);
        await Assert.That(OleFormatMap.FileContentsIndex("FileContents#2")).IsEqualTo(FileCount);
        await Assert.That(OleFormatMap.FileContentsIndex("FileContents#x")).IsEqualTo(-1);
        await Assert.That(OleFormatMap.FileContentsIndex("Other")).IsEqualTo(-1);
    }

    /// <summary>A file group descriptor keeps the names and the properties that were stated.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FileGroupDescriptorRoundTrips()
    {
        var stamp = DateTime.UnixEpoch.AddDays(1);
        var bytes = FileGroupDescriptor.Build([new("a.txt", 1, stamp, ArchiveAttribute), new("b.bin")]);
        await Assert.That(bytes.Length).IsEqualTo(FileGroupDescriptor.HeaderSize + (FileCount * FileGroupDescriptor.DescriptorSize));
        await Assert.That(FileGroupDescriptor.Count(bytes)).IsEqualTo(FileCount);
        var files = FileGroupDescriptor.Read(bytes);
        await Assert.That(files[0].Name).IsEqualTo("a.txt");
        await Assert.That(files[0].Length).IsEqualTo(1L);
        await Assert.That(files[0].LastWriteUtc).IsEqualTo(stamp);
        await Assert.That(files[0].Attributes).IsEqualTo(ArchiveAttribute);
        await Assert.That(files[1].Name).IsEqualTo("b.bin");
        await Assert.That(files[1].Length).IsNull();
    }

    /// <summary>Bytes that are not a descriptor hold no files.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FileGroupDescriptorRejectsShortData()
    {
        await Assert.That(FileGroupDescriptor.Count([1, 0, 0, 0])).IsEqualTo(0);
        await Assert.That(FileGroupDescriptor.Read([]).Count).IsEqualTo(0);
    }

    /// <summary>An item id list keeps the folder and the items.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ShellIdListRoundTrips()
    {
        var bytes = ShellIdList.Build(Folder, [ItemOne, ItemTwo]);
        var read = ShellIdList.TryRead(bytes, out var folder, out var items);
        await Assert.That(read).IsTrue();
        await Assert.That(folder).IsEquivalentTo(Folder);
        await Assert.That(items.Count).IsEqualTo(FileCount);
        await Assert.That(items[1]).IsEquivalentTo(ItemTwo);
        await Assert.That(ShellIdList.TryRead("ab"u8, out _, out _)).IsFalse();
    }

    /// <summary>A metafile picture keeps its mapping, extent and bits through the packed form.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MetafilePictureRoundTrips()
    {
        MetafilePicture picture = new(MappingMode, PictureWidth, PictureHeight, Bits);
        var back = MetafilePicture.Unpack(picture.Pack());
        await Assert.That(back).IsNotNull();
        await Assert.That(back!.Value.Mapping).IsEqualTo(MappingMode);
        await Assert.That(back.Value.Width).IsEqualTo(PictureWidth);
        await Assert.That(back.Value.Height).IsEqualTo(PictureHeight);
        await Assert.That(back.Value.Bits).IsEquivalentTo(Bits);
        await Assert.That(MetafilePicture.Unpack("ab"u8)).IsNull();
    }

    /// <summary>A drag image keeps its size, offset and pixels, and a wrong pixel count is refused.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DragImageRecordRoundTrips()
    {
        var pixels = new byte[ImageSide * ImageSide * DragImageRecord.BytesPerPixel];
        pixels[0] = 1;
        DragImageRecord image = new(ImageSide, ImageSide, ImageOffset, ImageOffset, pixels);
        var back = DragImageRecord.Decode(image.Encode());
        await Assert.That(back).IsNotNull();
        await Assert.That(back!.Value.OffsetX).IsEqualTo(ImageOffset);
        await Assert.That(back.Value.Pixels[0]).IsEqualTo((byte)1);
        await Assert.That(DragImageRecord.Decode(image.Encode().AsSpan(0, DragImageRecord.HeaderSize + 1))).IsNull();
        List<(string Name, byte[] Data)> records = [("Text", [1]), (DragImageRecord.FormatName, image.Encode())];
        await Assert.That(DragImageRecord.Extract(records)).IsNotNull();
        await Assert.That(records.Count).IsEqualTo(1);
    }

    /// <summary>The second file of a drag is delivered as a stream when it is asked for by index.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FileContentsAreDeliveredAsStreamByIndex()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(OleFormatMap.FileContentsRecord(0), One), (OleFormatMap.FileContentsRecord(1), Bits)], services);
        var bytes = ReadStream(data, services, OleFormatMap.IdOf(OleFormatMap.FileContents, services), 1);
        await Assert.That(bytes).IsEquivalentTo(Bits);
        await Assert.That(ReadStream(data, services, OleFormatMap.IdOf(OleFormatMap.FileContents, services), 0)).IsEquivalentTo(One);
        await Assert.That(bytes!.Length).IsEqualTo(ContentLength);
    }

    /// <summary>An enhanced metafile record is delivered through the metafile medium.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EnhancedMetafileIsDeliveredAsMetafile()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(OleFormatMap.EnhancedMetafile, Bits)], services);
        var bytes = Get(data, services, OleConstants.FormatEnhancedMetafile, OleConstants.MediumEnhancedMetafile);
        await Assert.That(bytes).IsEquivalentTo(Bits);
    }

    /// <summary>Reads an indexed part of a format through a stream medium.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="services">The services that own the memory.</param>
    /// <param name="format">The clipboard format.</param>
    /// <param name="index">The part of the aspect.</param>
    /// <returns>The bytes, or null.</returns>
    private static unsafe byte[]? ReadStream(ManagedDataObject data, FakeOleServices services, ushort format, int index)
    {
        var request = FormatEtc.ForContent(format, OleConstants.MediumStream);
        request.Index = index;
        StgMedium storage = default;
        if (ComClient.GetData(data.Callable.Pointer, &request, &storage) != OleConstants.Ok)
        {
            return null;
        }

        try
        {
            return OleDropData.ReadStream(storage.Handle);
        }
        finally
        {
            services.ReleaseMedium(&storage);
        }
    }

    /// <summary>Gets a format through a medium that is memory.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="services">The services that own the memory.</param>
    /// <param name="format">The clipboard format.</param>
    /// <param name="medium">The storage kind.</param>
    /// <returns>The bytes, or null.</returns>
    private static unsafe byte[]? Get(ManagedDataObject data, FakeOleServices services, ushort format, uint medium)
    {
        var request = FormatEtc.ForContent(format, medium);
        StgMedium storage = default;
        return ComClient.GetData(data.Callable.Pointer, &request, &storage) == OleConstants.Ok ? services.Take(storage.Handle) : null;
    }
}
