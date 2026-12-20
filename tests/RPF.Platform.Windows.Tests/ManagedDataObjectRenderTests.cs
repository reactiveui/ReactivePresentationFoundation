// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks that a drag renders the streams and the serialized objects of its data when a target asks for them, as WPF does.</summary>
public sealed class ManagedDataObjectRenderTests
{
    /// <summary>The name of the format that holds a stream.</summary>
    private const string StreamFormat = "Custom.Stream";

    /// <summary>The name of the format that holds an object that is not serializable.</summary>
    private const string ObjectFormat = "Custom.Object";

    /// <summary>The failure code of WPF for an object that is not serializable: <c>DV_E_TYMED</c>.</summary>
    private const int NotSerializableResult = unchecked((int)0x80040069);

    /// <summary>The name of the format that holds a number.</summary>
    private const string NumberFormat = "Custom.Number";

    /// <summary>The name of the format that holds text.</summary>
    private const string TextFormat = "Custom.Text";

    /// <summary>A number that is written without <c>BinaryFormatter</c>.</summary>
    private const int NumberValue = 7;

    /// <summary>The position that the stream has when the drag starts.</summary>
    private const int StartPosition = 3;

    /// <summary>The number of copies that two requests make.</summary>
    private const int TwoCopies = 2;

    /// <summary>The contents of the first stream.</summary>
    private static readonly byte[] First = "first bytes"u8.ToArray();

    /// <summary>The contents of the second stream.</summary>
    private static readonly byte[] Second = "second"u8.ToArray();

    /// <summary>The stream is read when a target asks for the format, from its start, each time, and its position is restored.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StreamsAreReadWhenATargetAsks()
    {
        FakeOleServices services = new();
        CountingStream stream = new(First) { Position = StartPosition };
        List<(string Name, byte[] Data)> records = [];
        Dictionary<string, Func<byte[]>> renderers = [];
        StreamRecords.AddRendered(records, renderers, StreamFormat, stream);
        ManagedDataObject data = new(records, services, renderers);
        var beforeAsk = stream.Copies;
        var id = OleFormatMap.IdOf(StreamFormat, services);
        var once = Get(data, services, id, -1, out var onceResult);
        var twice = Get(data, services, id, -1, out _);
        await Assert.That(beforeAsk).IsEqualTo(0);
        await Assert.That(onceResult).IsEqualTo(OleConstants.Ok);
        await Assert.That(once).IsEquivalentTo(First);
        await Assert.That(twice).IsEquivalentTo(First);
        await Assert.That(stream.Copies).IsEqualTo(TwoCopies);
        await Assert.That(stream.Position).IsEqualTo(StartPosition);
        await Assert.That(records[0].Data.Length).IsEqualTo(0);
    }

    /// <summary>The contents of virtual files are read when a target asks for a file by its index.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FileContentsAreReadWhenATargetAsksForTheirIndex()
    {
        FakeOleServices services = new();
        CountingStream first = new(First);
        CountingStream second = new(Second);
        List<(string Name, byte[] Data)> records = [];
        Dictionary<string, Func<byte[]>> renderers = [];
        var added = StreamRecords.TryAddFileContents(records, renderers, new Stream[] { first, second });
        ManagedDataObject data = new(records, services, renderers);
        var id = OleFormatMap.IdOf(OleFormatMap.FileContents, services);
        var untouched = first.Copies + second.Copies;
        var bytes = Get(data, services, id, 1, out var result);
        await Assert.That(added).IsTrue();
        await Assert.That(untouched).IsEqualTo(0);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(bytes).IsEquivalentTo(Second);
        await Assert.That(first.Copies).IsEqualTo(0);
        await Assert.That(second.Copies).IsEqualTo(1);
    }

    /// <summary>The default of a backend that cannot render later reads every stream when the drag starts.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BackendsThatCannotRenderLaterReadTheStreamsFirst()
    {
        CountingStream stream = new(First);
        List<(string Name, byte[] Data)> records = [];
        Dictionary<string, Func<byte[]>> renderers = [];
        StreamRecords.AddRendered(records, renderers, StreamFormat, stream);
        DragRecordRenderers.Materialize(records, renderers);
        await Assert.That(stream.Copies).IsEqualTo(1);
        await Assert.That(records[0].Data).IsEquivalentTo(First);
    }

    /// <summary>A record whose object is not serializable is dropped when the backend renders at once, and fails as in WPF when a target asks otherwise.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ObjectsThatAreNotSerializableFailWhenRendered()
    {
        DataObject source = new();
        source.SetData(ObjectFormat, new Unsupported(), false);
        var unsupported = DataObjectSerialization.IsUnsupported(source, ObjectFormat);
        FakeOleServices services = new();
        List<(string Name, byte[] Data)> records = [(ObjectFormat, [])];
        Dictionary<string, Func<byte[]>> renderers = new() { [ObjectFormat] = () => DataObjectSerialization.Encode(source, ObjectFormat) };
        ManagedDataObject data = new(records, services, renderers);
        var asked = Get(data, services, OleFormatMap.IdOf(ObjectFormat, services), -1, out var result);
        DragRecordRenderers.Materialize(records, renderers);
        await Assert.That(unsupported).IsTrue();
        await Assert.That(asked).IsNull();
        await Assert.That(result).IsEqualTo(NotSerializableResult);
        await Assert.That(() => DataObjectSerialization.Encode(source, ObjectFormat)).Throws<NotSupportedException>();
        await Assert.That(records.Count).IsEqualTo(0);
    }

    /// <summary>Plain data and objects that are written without <c>BinaryFormatter</c> are not unsupported.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SupportedValuesAreNotUnsupported()
    {
        DataObject source = new();
        source.SetData(TextFormat, "text", false);
        source.SetData(NumberFormat, NumberValue, false);
        await Assert.That(DataObjectSerialization.IsUnsupported(source, TextFormat)).IsFalse();
        await Assert.That(DataObjectSerialization.IsUnsupported(source, NumberFormat)).IsFalse();
        await Assert.That(DataObjectSerialization.Encode(source, NumberFormat).Length).IsGreaterThan(0);
        await Assert.That(() => DataObjectSerialization.Encode(source, TextFormat)).Throws<InvalidOperationException>();
    }

    /// <summary>Requests a format through the function table.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="services">The services that own the memory.</param>
    /// <param name="format">The clipboard format.</param>
    /// <param name="index">The part of the aspect to ask for.</param>
    /// <param name="result">Receives the <c>HRESULT</c>.</param>
    /// <returns>The bytes, or null.</returns>
    private static unsafe byte[]? Get(ManagedDataObject data, FakeOleServices services, ushort format, int index, out int result)
    {
        var request = FormatEtc.ForContent(format, OleConstants.MediumGlobal);
        request.Index = index;
        StgMedium storage = default;
        result = ComClient.GetData(data.Callable.Pointer, &request, &storage);
        return result == OleConstants.Ok ? services.Take(storage.Handle) : null;
    }

    /// <summary>An object that is not serializable, which WPF does not render for another process.</summary>
    private sealed class Unsupported
    {
        /// <summary>Gets or sets a value.</summary>
        public int Value { get; set; }
    }

    /// <summary>A memory stream that counts how often it is copied.</summary>
    /// <param name="bytes">The contents.</param>
    private sealed class CountingStream(byte[] bytes) : MemoryStream(bytes)
    {
        /// <summary>Gets the number of copies.</summary>
        internal int Copies { get; private set; }

        /// <inheritdoc/>
        public override void CopyTo(Stream destination, int bufferSize)
        {
            Copies++;
            base.CopyTo(destination, bufferSize);
        }
    }
}
