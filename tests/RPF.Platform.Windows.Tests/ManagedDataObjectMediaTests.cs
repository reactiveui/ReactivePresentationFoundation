// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>
/// Drives <c>IDataObject::SetData</c> and <c>IDataObject::GetData</c> of the managed data object with storage media other than global memory,
/// as WPF 11 handles them (System.Private.Windows.Core, <c>Composition.ManagedToNativeAdapter</c> and <c>DragDropFormat</c>).
/// </summary>
public sealed class ManagedDataObjectMediaTests
{
    /// <summary>The name of a format of the drag helper of the shell.</summary>
    private const string DragContextName = "DragContext";

    /// <summary>The name of a format that a target sets.</summary>
    private const string ShellFormatName = "Performed DropEffect";

    /// <summary>The name of a format that the data object does not have.</summary>
    private const string MissingFormatName = "Missing";

    /// <summary>A reference count of two.</summary>
    private const uint TwoReferences = 2;

    /// <summary>A reference count of three.</summary>
    private const uint ThreeReferences = 3;

    /// <summary>The bytes that are set.</summary>
    private static readonly byte[] Payload = [1, 2, 3, 4];

    /// <summary>A stream set without its reference gets one of its own and is handed back, with another reference, whatever medium is asked for.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StreamsAreKeptAndHandedBackInTheDragLoop()
    {
        var outcome = SetAndGetStream();

        await Assert.That(outcome.Set).IsEqualTo(OleConstants.Ok);
        await Assert.That(outcome.AfterSet).IsEqualTo(TwoReferences);
        await Assert.That(outcome.Get).IsEqualTo(OleConstants.Ok);
        await Assert.That(outcome.Back.Medium).IsEqualTo(OleConstants.MediumStream);
        await Assert.That(outcome.SameStream).IsTrue();
        await Assert.That(outcome.AfterGet).IsEqualTo(ThreeReferences);
    }

    /// <summary>Global memory that the caller keeps is duplicated, and every read hands back a copy of the duplicate.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GlobalMemoryIsDuplicatedWhenTheCallerKeepsIt()
    {
        var outcome = SetKeptGlobalAndGet();

        await Assert.That(outcome.Set).IsEqualTo(OleConstants.Ok);
        await Assert.That(outcome.Get).IsEqualTo(OleConstants.Ok);
        await Assert.That(outcome.Medium).IsEqualTo(OleConstants.MediumGlobal);
        await Assert.That(outcome.Bytes).IsEquivalentTo(Payload);
    }

    /// <summary>Outside the drag loop a format that a caller set is not rendered and the read fails with <c>DV_E_TYMED</c>, as in WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SetFormatsAreNotRenderedOutsideTheDragLoop()
    {
        var (set, get) = SetOutsideTheLoopAndGet();

        await Assert.That(set).IsEqualTo(OleConstants.Ok);
        await Assert.That(get).IsEqualTo(OleConstants.InvalidMedium);
    }

    /// <summary>In the drag loop a format that the data object does not have is answered with an empty medium and success, as WPF answers it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MissingFormatsInTheDragLoopAreEmpty()
    {
        var (get, back) = GetMissingInTheLoop();

        await Assert.That(get).IsEqualTo(OleConstants.Ok);
        await Assert.That(back.Medium).IsEqualTo(0U);
        await Assert.That(back.Handle).IsEqualTo((nint)0);
    }

    /// <summary>Setting a format again releases the medium it held, and the last release of the data object releases the rest.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StoredMediaAreReleasedWhenReplacedAndWithTheObject()
    {
        var (afterReplace, afterRelease) = ReplaceAndRelease();

        await Assert.That(afterReplace).IsEqualTo(1);
        await Assert.That(afterRelease).IsEqualTo(0);
    }

    /// <summary>Sets a stream in the drag loop without handing over its reference, then asks for global memory.</summary>
    /// <returns>The results, the reference counts, the medium handed back and whether it holds the stream.</returns>
    private static unsafe StreamOutcome SetAndGetStream()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        data.MarkInDragLoop();
        var format = services.RegisterFormat(ShellFormatName);
        var stream = new ManagedStream(Payload).Callable;
        var request = FormatEtc.ForContent(format, OleConstants.MediumStream);
        StgMedium storage = new() { Medium = OleConstants.MediumStream, Handle = stream.Pointer };
        var set = ComClient.SetData(data.Callable.Pointer, &request, &storage, release: false);
        var afterSet = References(stream.Pointer);
        var ask = FormatEtc.ForContent(format, OleConstants.MediumGlobal);
        StgMedium back = default;
        var get = ComClient.GetData(data.Callable.Pointer, &ask, &back);
        return new(set, afterSet, get, back, References(stream.Pointer), back.Handle == stream.Pointer);
    }

    /// <summary>Sets global memory in the drag loop, keeps it, frees it, and reads the format back.</summary>
    /// <returns>The results, the medium kind and the bytes read.</returns>
    private static unsafe GlobalOutcome SetKeptGlobalAndGet()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        data.MarkInDragLoop();
        var format = services.RegisterFormat(ShellFormatName);
        var request = FormatEtc.ForContent(format, OleConstants.MediumGlobal);
        var handle = services.Store(Payload);
        StgMedium storage = new() { Medium = OleConstants.MediumGlobal, Handle = handle };
        var set = ComClient.SetData(data.Callable.Pointer, &request, &storage, release: false);
        new Span<byte>((void*)handle, Payload.Length).Clear();
        services.FreeGlobal(handle);
        StgMedium back = default;
        var get = ComClient.GetData(data.Callable.Pointer, &request, &back);
        return new(set, get, back.Medium, get == OleConstants.Ok ? services.Take(back.Handle) : []);
    }

    /// <summary>Sets a drag helper format outside the drag loop and reads it back.</summary>
    /// <returns>The results of the set and of the read.</returns>
    private static unsafe (int Set, int Get) SetOutsideTheLoopAndGet()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        var format = services.RegisterFormat(DragContextName);
        var request = FormatEtc.ForContent(format, OleConstants.MediumGlobal);
        StgMedium storage = new() { Medium = OleConstants.MediumGlobal, Handle = services.Store(Payload) };
        var set = ComClient.SetData(data.Callable.Pointer, &request, &storage, release: true);
        StgMedium back = default;
        return (set, ComClient.GetData(data.Callable.Pointer, &request, &back));
    }

    /// <summary>Asks for a format that the data object does not have in the drag loop.</summary>
    /// <returns>The result and the medium handed back.</returns>
    private static unsafe (int Get, StgMedium Back) GetMissingInTheLoop()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        data.MarkInDragLoop();
        var request = FormatEtc.ForContent(services.RegisterFormat(MissingFormatName), OleConstants.MediumGlobal);
        StgMedium back = new() { Medium = OleConstants.MediumGlobal, Handle = 1 };
        var get = ComClient.GetData(data.Callable.Pointer, &request, &back);
        return (get, back);
    }

    /// <summary>Sets a drag helper format twice and releases the data object.</summary>
    /// <returns>The live blocks after the second set and after the release.</returns>
    private static unsafe (int AfterReplace, int AfterRelease) ReplaceAndRelease()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "a"u8.ToArray())], services);
        var pointer = data.Callable.Pointer;
        var format = services.RegisterFormat(DragContextName);
        var request = FormatEtc.ForContent(format, OleConstants.MediumGlobal);
        StgMedium first = new() { Medium = OleConstants.MediumGlobal, Handle = services.Store(Payload) };
        StgMedium second = new() { Medium = OleConstants.MediumGlobal, Handle = services.Store(Payload) };
        _ = ComClient.SetData(pointer, &request, &first, release: true);
        _ = ComClient.SetData(pointer, &request, &second, release: true);
        var afterReplace = services.LiveBlocks;
        _ = ComClient.Release(pointer);
        return (afterReplace, services.LiveBlocks);
    }

    /// <summary>Reads the reference count of a callable object by adding and releasing a reference.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <returns>The count before the probe.</returns>
    private static uint References(nint pointer)
    {
        var count = ComClient.AddRef(pointer) - 1;
        _ = ComClient.Release(pointer);
        return count;
    }

    /// <summary>What setting and reading a stream came to.</summary>
    /// <param name="Set">The result of the set.</param>
    /// <param name="AfterSet">The references of the stream after the set.</param>
    /// <param name="Get">The result of the read.</param>
    /// <param name="Back">The medium handed back.</param>
    /// <param name="AfterGet">The references of the stream after the read.</param>
    /// <param name="SameStream">Whether the medium handed back holds the stream that was set.</param>
    private readonly record struct StreamOutcome(int Set, uint AfterSet, int Get, StgMedium Back, uint AfterGet, bool SameStream);

    /// <summary>What setting and reading global memory came to.</summary>
    /// <param name="Set">The result of the set.</param>
    /// <param name="Get">The result of the read.</param>
    /// <param name="Medium">The kind of the medium handed back.</param>
    /// <param name="Bytes">The bytes read.</param>
    private readonly record struct GlobalOutcome(int Set, int Get, uint Medium, byte[] Bytes);
}
