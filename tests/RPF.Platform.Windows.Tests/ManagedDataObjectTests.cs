// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the managed <c>IDataObject</c>, its enumerator and the reader of system data objects through their own function tables, as native code does.</summary>
public sealed class ManagedDataObjectTests
{
    /// <summary>A clipboard format id of a registered format that no test registers.</summary>
    private const ushort UnknownFormat = 0xC999;

    /// <summary>The size of the stream the chunked read test uses.</summary>
    private const int LongStream = 10_000;

    /// <summary>The <c>DATADIR_SET</c> direction.</summary>
    private const uint DirectionSet = 2;

    /// <summary>The aspect that is not the content aspect.</summary>
    private const uint ThumbnailAspect = 2;

    /// <summary>A reference count of two.</summary>
    private const uint TwoReferences = 2;

    /// <summary>A reference count of three.</summary>
    private const int ThreeReferences = 3;

    /// <summary>The global memory blocks that a data object holds in the drag loop with one set format: the drag loop flag and the format.</summary>
    private const int HeldBlocks = 2;

    /// <summary>The bytes of the pixel of the test bitmap.</summary>
    private const int PixelBytes = 4;

    /// <summary>The bits in a pixel of the test bitmap.</summary>
    private const ushort PixelBits = 32;

    /// <summary>The name of a format that has no standard id.</summary>
    private const string CustomFormat = "Custom";

    /// <summary>Text with a character outside ASCII.</summary>
    private const string AccentedText = "h\u00e9llo";

    /// <summary>The name of a format that the shell sets.</summary>
    private const string ShellFormatName = "Performed DropEffect";

    /// <summary>The name of a format of the drag helper of the shell.</summary>
    private const string DragContextName = "DragContext";

    /// <summary>The bytes of a drop effect of move, as the shell sets them.</summary>
    private const string MoveEffectHex = "02000000";

    /// <summary>The UTF-8 bytes of the text with a character outside ASCII.</summary>
    private static readonly byte[] AccentedUtf8 = "h\u00e9llo"u8.ToArray();

    /// <summary>Asking for another interface returns the same pointer with one more reference; unknown interfaces are refused.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task QueryInterfaceAnswersTheDataObjectInterfaces()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        var pointer = data.Callable.Pointer;
        var known = ComClient.QueryInterface(pointer, OleConstants.IDataObject, out var same);
        var unknown = ComClient.QueryInterface(pointer, OleConstants.IUnknown, out var unknownSame);
        var refused = ComClient.QueryInterface(pointer, OleConstants.IDropTarget, out var none);
        var firstRelease = ComClient.Release(pointer);
        var secondRelease = ComClient.Release(pointer);
        await Assert.That(known).IsEqualTo(OleConstants.Ok);
        await Assert.That(same).IsEqualTo(pointer);
        await Assert.That(unknown).IsEqualTo(OleConstants.Ok);
        await Assert.That(unknownSame).IsEqualTo(pointer);
        await Assert.That(refused).IsEqualTo(OleConstants.NoInterface);
        await Assert.That(none).IsEqualTo((nint)0);
        await Assert.That(firstRelease).IsEqualTo(TwoReferences);
        await Assert.That(secondRelease).IsEqualTo(1U);
        await Assert.That(data.Callable.IsDestroyed).IsFalse();
        await Assert.That(data.Callable.Release()).IsEqualTo(0);
        await Assert.That(data.Callable.IsDestroyed).IsTrue();
    }

    /// <summary>The object lives until the last reference is released, and then tells its owner.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task LastReleaseDestroysTheObject()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([], services);
        var destroyed = 0;
        data.Callable.Destroyed = () => destroyed++;
        var added = ComClient.AddRef(data.Callable.Pointer);
        var first = ComClient.Release(data.Callable.Pointer);
        await Assert.That(added).IsEqualTo(TwoReferences);
        await Assert.That(first).IsEqualTo(1U);
        await Assert.That(destroyed).IsEqualTo(0);
        var last = ComClient.Release(data.Callable.Pointer);
        await Assert.That(last).IsEqualTo(0U);
        await Assert.That(destroyed).IsEqualTo(1);
        await Assert.That(data.Callable.IsDestroyed).IsTrue();
    }

    /// <summary>Text is rendered into global memory in each of its three formats.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GetDataRendersTextInAllFormats()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, AccentedUtf8)], services);
        var unicode = Get(data, services, OleConstants.FormatUnicodeText, out var unicodeResult);
        var ansi = Get(data, services, OleConstants.FormatText, out _);
        var oem = Get(data, services, OleConstants.FormatOemText, out _);
        await Assert.That(unicodeResult).IsEqualTo(OleConstants.Ok);
        await Assert.That(unicode).IsEquivalentTo(Encoding.Unicode.GetBytes($"{AccentedText}\0"));
        await Assert.That(ansi).IsEquivalentTo(Convert.FromHexString("68E96C6C6F00"));
        await Assert.That(oem).IsEquivalentTo(Convert.FromHexString("68826C6C6F00"));
        await Assert.That(services.LiveBlocks).IsEqualTo(0);
    }

    /// <summary>Requests that the object cannot answer fail with the <c>DV_E_</c> results.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GetDataRefusesWhatItDoesNotOffer()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        _ = Get(data, services, UnknownFormat, out var format);
        _ = Get(data, services, OleConstants.FormatUnicodeText, out var aspect, ThumbnailAspect);
        _ = Get(data, services, OleConstants.FormatUnicodeText, out var medium, medium: OleConstants.MediumStream);
        var query = Query(data, OleConstants.FormatUnicodeText, OleConstants.MediumGlobal);
        var queryFormat = Query(data, UnknownFormat, OleConstants.MediumGlobal);
        var queryMedium = Query(data, OleConstants.FormatUnicodeText, OleConstants.MediumGdi);
        await Assert.That(format).IsEqualTo(OleConstants.InvalidFormat);
        await Assert.That(aspect).IsEqualTo(OleConstants.InvalidAspect);
        await Assert.That(medium).IsEqualTo(OleConstants.InvalidMedium);
        await Assert.That(query).IsEqualTo(OleConstants.Ok);
        await Assert.That(queryFormat).IsEqualTo(OleConstants.InvalidFormat);
        await Assert.That(queryMedium).IsEqualTo(OleConstants.InvalidMedium);
        await Assert.That(services.LiveBlocks).IsEqualTo(0);
    }

    /// <summary>The enumerator lists the offered formats in order, skips, resets and clones at its position.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EnumeratorWalksTheOfferedFormats()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new(
            [(DataFormats.UnicodeText, "a"u8.ToArray()), (DataFormats.FileDrop, "/a"u8.ToArray()), (CustomFormat, "x"u8.ToArray())],
            services);
        var walk = Walk(data);
        await Assert.That(walk.All).IsEquivalentTo(
        [
            OleConstants.FormatUnicodeText,
            OleConstants.FormatText,
            OleConstants.FormatOemText,
            OleConstants.FormatDrop,
            services.RegisterFormat(CustomFormat),
        ]);
        await Assert.That(walk.EndResult).IsEqualTo(OleConstants.False);
        await Assert.That(walk.AfterSkip).IsEqualTo(OleConstants.FormatOemText);
        await Assert.That(walk.AfterReset).IsEqualTo(OleConstants.FormatUnicodeText);
        await Assert.That(walk.CloneFirst).IsEqualTo(OleConstants.FormatText);
        await Assert.That(walk.OriginalAfterClone).IsEqualTo(OleConstants.FormatText);
        await Assert.That(walk.SkipTooFar).IsEqualTo(OleConstants.False);
        await Assert.That(walk.SetDirection).IsEqualTo(OleConstants.NotImplemented);
    }

    /// <summary>Data that the shell sets is stored, listed and returned, and released with the data object.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SetDataStoresPrivateFormatsOfTheShell()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        var shellFormat = services.RegisterFormat(ShellFormatName);
        var moveBytes = Convert.FromHexString(MoveEffectHex);
        data.MarkInDragLoop();
        var result = Set(data, services, shellFormat, moveBytes, release: true, OleConstants.MediumGlobal);
        var back = Get(data, services, shellFormat, out var getResult);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(getResult).IsEqualTo(OleConstants.Ok);
        await Assert.That(back).IsEquivalentTo(moveBytes);
        await Assert.That(data.PrivateData(shellFormat)).IsEquivalentTo(moveBytes);
        await Assert.That(Walk(data).All).Contains(shellFormat);
        var heldBlocks = services.LiveBlocks;
        _ = ComClient.Release(data.Callable.Pointer);
        await Assert.That(heldBlocks).IsEqualTo(HeldBlocks);
        await Assert.That(services.LiveBlocks).IsEqualTo(0);
    }

    /// <summary>As in WPF, a target that sets data outside the drag loop, such as the performed drop effect of an optimized move, gets E_NOTIMPL and nothing is stored.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SetDataOutsideTheDragLoopIsNotImplemented()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        var shellFormat = services.RegisterFormat(ShellFormatName);
        var helperFormat = services.RegisterFormat(DragContextName);
        var outside = Set(data, services, shellFormat, Convert.FromHexString(MoveEffectHex), release: true, OleConstants.MediumGlobal);
        var helper = Set(data, services, helperFormat, Convert.FromHexString(MoveEffectHex), release: true, OleConstants.MediumGlobal);
        await Assert.That(outside).IsEqualTo(OleConstants.NotImplemented);
        await Assert.That(data.PrivateData(shellFormat)).IsNull();
        await Assert.That(helper).IsEqualTo(OleConstants.Ok);
        await Assert.That(data.InDragLoop).IsFalse();
    }

    /// <summary>A missing format description is DV_E_FORMATETC and a missing medium is E_POINTER, before any other check.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SetDataChecksItsPointersFirst()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        var noFormat = SetWithoutPointer(data, services.RegisterFormat(ShellFormatName), withFormat: false);
        var noMedium = SetWithoutPointer(data, services.RegisterFormat(ShellFormatName), withFormat: true);
        await Assert.That(noFormat).IsEqualTo(OleConstants.InvalidFormat);
        await Assert.That(noMedium).IsEqualTo(OleConstants.InvalidPointer);
    }

    /// <summary>Records written into the data object and read back through the reader of system data objects are unchanged.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RecordsRoundTripThroughTheReader()
    {
        FakeOleServices services = new();
        var dib = new byte[Unsafe.SizeOf<BitmapInfoHeader>() + PixelBytes];
        BitmapInfoHeader header = new() { Size = (uint)Unsafe.SizeOf<BitmapInfoHeader>(), Width = 1, Height = 1, Planes = 1, BitCount = PixelBits };
        MemoryMarshal.Write(dib, in header);
        var file = RPF.Platform.Input.ClipboardDib.ToBitmapFile(dib)!;
        List<(string Name, byte[] Data)> records =
        [
            (DataFormats.UnicodeText, AccentedUtf8),
            (DataFormats.FileDrop, "C:\\a.txt\nC:\\b.txt"u8.ToArray()),
            (DataFormats.Html, "<i>x</i>"u8.ToArray()),
            (DataFormats.Rtf, "{\\rtf1 x}"u8.ToArray()),
            (DataFormats.Xaml, "<Grid/>"u8.ToArray()),
            (DataFormats.Bitmap, file),
            (CustomFormat, "abc"u8.ToArray()),
        ];
        ManagedDataObject data = new(records, services);
        using OleDropData reader = new(data.Callable.Pointer, services);
        await Assert.That(reader.Formats).IsEquivalentTo(
        [
            DataFormats.UnicodeText,
            DataFormats.Text,
            DataFormats.OemText,
            DataFormats.FileDrop,
            DataFormats.Html,
            DataFormats.Rtf,
            DataFormats.Xaml,
            DataFormats.Bitmap,
            CustomFormat,
        ]);
        await Assert.That(reader.Read(DataFormats.UnicodeText)).IsEquivalentTo(records[0].Data);
        await Assert.That(reader.Read(DataFormats.Text)).IsEquivalentTo(AccentedUtf8);
        await Assert.That(reader.Read(DataFormats.FileDrop)).IsEquivalentTo(records[1].Data);
        await Assert.That(reader.Read(DataFormats.Html)).IsEquivalentTo(records[2].Data);
        await Assert.That(reader.Read(DataFormats.Rtf)).IsEquivalentTo(records[3].Data);
        await Assert.That(reader.Read(DataFormats.Xaml)).IsEquivalentTo(records[4].Data);
        await Assert.That(reader.Read(DataFormats.Bitmap)).IsEquivalentTo(file);
        await Assert.That(reader.Read(CustomFormat)).IsEquivalentTo("abc"u8.ToArray());
        await Assert.That(reader.Read("Missing")).IsNull();
        await Assert.That(services.LiveBlocks).IsEqualTo(0);
    }

    /// <summary>The reader holds a reference to the system's data object until it is disposed.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ReaderHoldsAReferenceUntilDisposed()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        var reader = new OleDropData(data.Callable.Pointer, services);
        var held = data.Callable.AddRef();
        _ = data.Callable.Release();
        reader.Dispose();
        reader.Dispose();
        await Assert.That(held).IsEqualTo(ThreeReferences);
        await Assert.That(reader.Read(DataFormats.UnicodeText)).IsNull();
        await Assert.That(data.Callable.Release()).IsEqualTo(0);
    }

    /// <summary>A stream is read to its end in chunks.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StreamsAreReadToTheEnd()
    {
        var expected = new byte[LongStream];
        Array.Fill(expected, (byte)'x');
        TestStream stream = new(expected);
        var read = OleDropData.ReadStream(stream.Callable.Pointer);
        var none = OleDropData.ReadStream(0);
        var failing = OleDropData.ReadStream(new TestStream(expected, fail: true).Callable.Pointer);
        await Assert.That(read).IsEquivalentTo(expected);
        await Assert.That(none).IsNull();
        await Assert.That(failing).IsNull();
    }

    /// <summary>Requests a format through the function table.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="services">The services that own the memory.</param>
    /// <param name="format">The clipboard format.</param>
    /// <param name="result">Receives the <c>HRESULT</c>.</param>
    /// <param name="aspect">The aspect to ask for.</param>
    /// <param name="medium">The storage kinds to ask for.</param>
    /// <returns>The bytes, or null.</returns>
    private static unsafe byte[]? Get(ManagedDataObject data, FakeOleServices services, ushort format, out int result, uint aspect = 1, uint medium = OleConstants.MediumGlobal)
    {
        var request = FormatEtc.ForContent(format, medium);
        request.Aspect = aspect;
        StgMedium storage = default;
        result = ComClient.GetData(data.Callable.Pointer, &request, &storage);
        return result == OleConstants.Ok ? services.Take(storage.Handle) : null;
    }

    /// <summary>Asks whether a format is available through the function table.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The clipboard format.</param>
    /// <param name="medium">The storage kinds to ask for.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Query(ManagedDataObject data, ushort format, uint medium)
    {
        var request = FormatEtc.ForContent(format, medium);
        return ComClient.QueryGetData(data.Callable.Pointer, &request);
    }

    /// <summary>Sets data through the function table.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="services">The services that own the memory.</param>
    /// <param name="format">The clipboard format.</param>
    /// <param name="bytes">The data.</param>
    /// <param name="release">Whether the data object releases the medium.</param>
    /// <param name="medium">The storage kind of the medium.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Set(ManagedDataObject data, FakeOleServices services, ushort format, byte[] bytes, bool release, uint medium)
    {
        var request = FormatEtc.ForContent(format, medium);
        StgMedium storage = new() { Medium = medium, Handle = services.Store(bytes) };
        var result = ComClient.SetData(data.Callable.Pointer, &request, &storage, release);
        if (!release || result != OleConstants.Ok)
        {
            services.FreeGlobal(storage.Handle);
        }

        return result;
    }

    /// <summary>Walks the enumerator of a data object.</summary>
    /// <param name="data">The data object.</param>
    /// <returns>What the enumerator returned.</returns>
    private static unsafe EnumerationResult Walk(ManagedDataObject data)
    {
        _ = ComClient.EnumerateFormats(data.Callable.Pointer, OleConstants.DirectionGet, out var enumerator);
        EnumerationResult result = new();
        var managed = ComEnumerator(enumerator);
        FormatEtc format = default;
        uint fetched = 0;
        while (ComClient.Next(enumerator, 1, &format, &fetched) == OleConstants.Ok)
        {
            result.All.Add(format.Format);
        }

        result.EndResult = ComClient.Next(enumerator, 1, &format, &fetched);
        _ = managed.Reset();
        _ = ComClient.Next(enumerator, 1, &format, &fetched);
        result.AfterReset = format.Format;
        _ = managed.Skip(1);
        _ = ComClient.Next(enumerator, 1, &format, &fetched);
        result.AfterSkip = format.Format;
        _ = managed.Reset();
        _ = ComClient.Next(enumerator, 1, &format, &fetched);
        var clone = managed.Clone();
        _ = clone.Next(1, &format, &fetched);
        result.CloneFirst = format.Format;
        _ = ComClient.Next(enumerator, 1, &format, &fetched);
        result.OriginalAfterClone = format.Format;
        result.SkipTooFar = managed.Skip(uint.MaxValue);
        nint none = 0;
        result.SetDirection = ComClient.EnumFormatEtc(data.Callable.Pointer, DirectionSet, &none);
        _ = clone.Callable.Release();
        _ = ComClient.Release(enumerator);
        return result;
    }

    /// <summary>Finds the managed enumerator behind an interface pointer.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <returns>The enumerator.</returns>
    private static FormatEnumerator ComEnumerator(nint pointer) => ComCallable.Resolve<FormatEnumerator>(pointer)!;

    /// <summary>Sets data with one of the two pointers missing.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The clipboard format.</param>
    /// <param name="withFormat">Whether the format description is given; otherwise the medium is.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int SetWithoutPointer(ManagedDataObject data, ushort format, bool withFormat)
    {
        var request = FormatEtc.ForContent(format, OleConstants.MediumGlobal);
        StgMedium storage = default;
        return withFormat ? data.SetData(&request, null, release: false) : data.SetData(null, &storage, release: false);
    }

    /// <summary>What the enumerator returned.</summary>
    private sealed class EnumerationResult
    {
        /// <summary>Gets the formats returned by the first walk.</summary>
        internal List<ushort> All { get; } = [];

        /// <summary>Gets or sets the result of asking after the last format.</summary>
        internal int EndResult { get; set; }

        /// <summary>Gets or sets the first format after a reset.</summary>
        internal ushort AfterReset { get; set; }

        /// <summary>Gets or sets the format after skipping one.</summary>
        internal ushort AfterSkip { get; set; }

        /// <summary>Gets or sets the first format a clone returned.</summary>
        internal ushort CloneFirst { get; set; }

        /// <summary>Gets or sets the format the original returned after its clone was used.</summary>
        internal ushort OriginalAfterClone { get; set; }

        /// <summary>Gets or sets the result of skipping past the end.</summary>
        internal int SkipTooFar { get; set; }

        /// <summary>Gets or sets the result of enumerating the set direction.</summary>
        internal int SetDirection { get; set; }
    }

    /// <summary>A read-only stream that native code reads through its function table.</summary>
    private sealed unsafe class TestStream : IComTarget
    {
        /// <summary>The most bytes the test stream returns from one read.</summary>
        private const int ChunkSize = 777;

        /// <summary>The function table.</summary>
        private static readonly nint* Vtable = BuildVtable();

        /// <summary>The bytes of the stream.</summary>
        private readonly byte[] _data;

        /// <summary>Whether reads fail.</summary>
        private readonly bool _fail;

        /// <summary>The object native code calls through, created when it is first needed.</summary>
        private ComCallable? _callable;

        /// <summary>The read position.</summary>
        private int _position;

        /// <summary>Initializes a new instance of the <see cref="TestStream"/> class.</summary>
        /// <param name="data">The bytes of the stream.</param>
        /// <param name="fail">Whether reads fail.</param>
        internal TestStream(byte[] data, bool fail = false)
        {
            _data = data;
            _fail = fail;
        }

        /// <summary>Gets the object native code calls through.</summary>
        internal ComCallable Callable => _callable ??= new(this, Vtable);

        /// <inheritdoc/>
        public bool Implements(in Guid iid) => iid == OleConstants.IUnknown;

        /// <summary>Builds the function table of the stream.</summary>
        /// <returns>The table.</returns>
        private static nint* BuildVtable()
        {
            var table = ComCallable.NewVtable(ComClient.StreamReadSlot + 1);
            table[ComClient.StreamReadSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, byte*, uint, uint*, int>)&ReadThunk;
            return table;
        }

        /// <summary>The <c>ISequentialStream::Read</c> call, which returns a few hundred bytes at a time.</summary>
        /// <param name="self">The interface pointer.</param>
        /// <param name="buffer">Receives the bytes.</param>
        /// <param name="count">The size of the buffer.</param>
        /// <param name="read">Receives the number of bytes read.</param>
        /// <returns>The <c>HRESULT</c>.</returns>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int ReadThunk(nint self, byte* buffer, uint count, uint* read)
        {
            var stream = ComCallable.Resolve<TestStream>(self)!;
            if (stream._fail)
            {
                return OleConstants.Unexpected;
            }

            var chunk = Math.Min(Math.Min((int)count, ChunkSize), stream._data.Length - stream._position);
            stream._data.AsSpan(stream._position, chunk).CopyTo(new(buffer, chunk));
            stream._position += chunk;
            *read = (uint)chunk;
            return chunk == count ? OleConstants.Ok : OleConstants.False;
        }
    }
}
