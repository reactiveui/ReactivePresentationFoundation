// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the Text Services Framework text store through its own function tables, as the text services do, with a fake sink.</summary>
public sealed class WindowsImeTsfTextStoreTests
{
    /// <summary>The window handle of the checks.</summary>
    private const nint Window = 0x4321;

    /// <summary>The text of the document.</summary>
    private const string Surrounding = "abc";

    /// <summary>The caret behind the text.</summary>
    private const int End = 3;

    /// <summary>The size of the text buffer.</summary>
    private const int BufferSize = 8;

    /// <summary>The <c>TS_LF_SYNCHRONOUS</c> and read-write lock request.</summary>
    private const uint SyncReadWrite = TsfConstants.LockSync | TsfConstants.LockReadWrite;

    /// <summary>The right edge of the client area.</summary>
    private const int ClientRight = 100;

    /// <summary>The left edge of the caret.</summary>
    private const int CaretLeft = 10;

    /// <summary>The bottom edge of the caret.</summary>
    private const int CaretBottom = 40;

    /// <summary>The top edge of the caret.</summary>
    private const int CaretTop = 20;

    /// <summary>The right edge of the caret.</summary>
    private const int CaretRight = 12;

    /// <summary>The bottom edge of the client area.</summary>
    private const int ClientBottom = 200;

    /// <summary>The reference count that the store and the sink keep together after the sink is released once.</summary>
    private const int SharedReferences = 2;

    /// <summary>The sink reads the document and replaces text while it holds the lock, and the text ends up committed to the control.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SinkReadsAndWritesDuringTheLock()
    {
        var events = new List<NativeTextInputEvent>();
        var model = new TsfTextStoreModel(events.Add);
        _ = model.Synchronize(Surrounding, End, End);
        var (advised, requested, session, read, written) = LockSession(model);

        await Assert.That(advised).IsEqualTo(0);
        await Assert.That(requested).IsEqualTo(0);
        await Assert.That(session).IsEqualTo(TsfConstants.LockReadWrite);
        await Assert.That(read).IsEqualTo(Surrounding);
        await Assert.That(written).IsEqualTo(0);
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(events[0].Text).IsEqualTo("k");
        await Assert.That(model.Lock).IsEqualTo(0);
    }

    /// <summary>A lock without a sink is refused, and a second sink is refused with the advise limit.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task LockNeedsASinkAndOnlyOneSinkIsKept()
    {
        var (withoutSink, one, two, hasSink) = AdviseTwice();

        await Assert.That(withoutSink).IsNotEqualTo(0);
        await Assert.That(one).IsEqualTo(0);
        await Assert.That(two).IsEqualTo(TsfConstants.AdviseLimit);
        await Assert.That(hasSink).IsTrue();
    }

    /// <summary>The composition sink starts and ends the composition of the document, with the range of the view read by the replaceable reader.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CompositionSinkDrivesTheComposition()
    {
        var events = new List<NativeTextInputEvent>();
        var model = new TsfTextStoreModel(events.Add);
        _ = model.Synchronize(Surrounding, End, End);
        var (started, accepted, composing, ended) = DriveComposition(model);

        await Assert.That(started).IsEqualTo(0);
        await Assert.That(accepted).IsEqualTo(1);
        await Assert.That(composing).IsTrue();
        await Assert.That(ended).IsEqualTo(0);
        await Assert.That(model.IsComposing).IsFalse();
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
    }

    /// <summary>One object offers the text store and the composition sink, each with its own function table and one shared reference count.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StoreAndCompositionSinkShareOneReferenceCount()
    {
        var result = QueryInterfaces();

        await Assert.That(result.Found).IsEqualTo(0);
        await Assert.That(result.SinkIsComposition).IsTrue();
        await Assert.That(result.SinkDiffersFromStore).IsTrue();
        await Assert.That(result.Unknown).IsEqualTo(0);
        await Assert.That(result.UnknownIsStore).IsTrue();
        await Assert.That(result.Unsupported).IsNotEqualTo(0);
        await Assert.That(result.Remaining).IsEqualTo(SharedReferences);
    }

    /// <summary>The caret rectangle answers <c>GetTextExt</c> and the client area answers <c>GetScreenExt</c>.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task LayoutAnswersComeFromTheCaretAndTheClientArea()
    {
        var (text, caret, screen, client) = ReadLayout();

        await Assert.That(text).IsEqualTo(0);
        await Assert.That(caret.Left).IsEqualTo(CaretLeft);
        await Assert.That(caret.Bottom).IsEqualTo(CaretBottom);
        await Assert.That(screen).IsEqualTo(0);
        await Assert.That(client.Right).IsEqualTo(ClientRight);
    }

    /// <summary>Plays one lock session: the sink reads the whole text and writes one character.</summary>
    /// <param name="model">The document.</param>
    /// <returns>The results of the calls and the text that the sink read.</returns>
    private static unsafe (int Advised, int Requested, int Session, string Read, int Written) LockSession(TsfTextStoreModel model)
    {
        using TsfTextStore store = new(model, Window);
        using FakeSink sink = new();
        var read = string.Empty;
        var written = -1;
        sink.OnLock = flags =>
        {
            char* buffer = stackalloc char[BufferSize];
            uint copied = 0;
            uint runs = 0;
            var next = 0;
            TsfRunInfo info = default;
            var getText = (delegate* unmanaged[Stdcall]<nint, int, int, char*, uint, uint*, TsfRunInfo*, uint, uint*, int*, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreGetTextSlot);
            _ = getText(store.Pointer, 0, -1, buffer, BufferSize, &copied, &info, 1, &runs, &next);
            read = new(buffer, 0, (int)copied);
            char* text = stackalloc char[1];
            text[0] = 'k';
            TsfTextChange change = default;
            var setText = (delegate* unmanaged[Stdcall]<nint, uint, int, int, char*, uint, TsfTextChange*, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreSetTextSlot);
            written = setText(store.Pointer, 0, End, End, text, 1, &change);
            return flags;
        };
        var guid = TsfConstants.TextStoreAcpSink;
        var advised = ((delegate* unmanaged[Stdcall]<nint, Guid*, nint, uint, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreAdviseSlot))(store.Pointer, &guid, sink.Pointer, 0);
        var session = -1;
        var requested = ((delegate* unmanaged[Stdcall]<nint, uint, int*, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreRequestLockSlot))(store.Pointer, SyncReadWrite, &session);
        return (advised, requested, session, read, written);
    }

    /// <summary>Asks for a lock without a sink, then advises two sinks.</summary>
    /// <returns>The result of the lock, of the first and of the second advise, and whether a sink is kept.</returns>
    private static unsafe (int WithoutSink, int One, int Two, bool HasSink) AdviseTwice()
    {
        var model = new TsfTextStoreModel(static _ => { });
        using TsfTextStore store = new(model, Window);
        using FakeSink first = new();
        using FakeSink second = new();
        var session = 0;
        var withoutSink = ((delegate* unmanaged[Stdcall]<nint, uint, int*, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreRequestLockSlot))(store.Pointer, SyncReadWrite, &session);
        var guid = TsfConstants.TextStoreAcpSink;
        var advise = (delegate* unmanaged[Stdcall]<nint, Guid*, nint, uint, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreAdviseSlot);
        var one = advise(store.Pointer, &guid, first.Pointer, 0);
        var two = advise(store.Pointer, &guid, second.Pointer, 0);
        return (withoutSink, one, two, store.HasSink);
    }

    /// <summary>Starts and ends a composition through the function table of the composition sink.</summary>
    /// <param name="model">The document.</param>
    /// <returns>The results of the start call, of the acceptance, whether the document was composing, and of the end call.</returns>
    private static unsafe (int Started, int Accepted, bool Composing, int Ended) DriveComposition(TsfTextStoreModel model)
    {
        using TsfTextStore store = new(model, Window);
        store.ReadViewExtent = static (_, _) => (End, End);
        var composition = store.CompositionCallable.Pointer;
        var accepted = 0;
        var started = ((delegate* unmanaged[Stdcall]<nint, nint, int*, int>)TsfClient.Slot(composition, TsfConstants.CompositionStartSlot))(composition, 1, &accepted);
        var composing = model.IsComposing;
        var ended = ((delegate* unmanaged[Stdcall]<nint, nint, int>)TsfClient.Slot(composition, TsfConstants.CompositionEndSlot))(composition, 1);
        return (started, accepted, composing, ended);
    }

    /// <summary>Asks the store for its interfaces.</summary>
    /// <returns>What the queries answered.</returns>
    private static InterfaceResult QueryInterfaces()
    {
        var model = new TsfTextStoreModel(static _ => { });
        using TsfTextStore store = new(model, Window);
        var found = ComClient.QueryInterface(store.Pointer, TsfConstants.ContextOwnerCompositionSink, out var sink);
        var unknown = ComClient.QueryInterface(store.Pointer, OleConstants.IUnknown, out var same);
        var unsupported = ComClient.QueryInterface(store.Pointer, TsfConstants.Source, out _);
        var remaining = (int)ComClient.Release(sink);
        _ = ComClient.Release(same);
        return new(found, sink == store.CompositionCallable.Pointer, sink != store.Pointer, unknown, same == store.Pointer, unsupported, remaining);
    }

    /// <summary>Reads the caret rectangle and the client area through the function table.</summary>
    /// <returns>The results of the calls and the rectangles.</returns>
    private static unsafe (int Text, NativeRect Caret, int Screen, NativeRect Client) ReadLayout()
    {
        var model = new TsfTextStoreModel(static _ => { });
        using TsfTextStore store = new(model, Window);
        store.CaretScreenRectangle = new() { Left = CaretLeft, Top = CaretTop, Right = CaretRight, Bottom = CaretBottom };
        store.ClientScreenRectangle = new() { Left = 0, Top = 0, Right = ClientRight, Bottom = ClientBottom };
        model.Acquire(TsfConstants.LockRead);
        NativeRect caret = default;
        NativeRect client = default;
        var clipped = 0;
        var getTextExt = (delegate* unmanaged[Stdcall]<nint, uint, int, int, NativeRect*, int*, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreGetTextExtSlot);
        var text = getTextExt(store.Pointer, 0, 0, 0, &caret, &clipped);
        var screen = ((delegate* unmanaged[Stdcall]<nint, uint, NativeRect*, int>)TsfClient.Slot(store.Pointer, TsfConstants.StoreGetScreenExtSlot))(store.Pointer, 0, &client);
        return (text, caret, screen, client);
    }

    /// <summary>The answers of the interface queries.</summary>
    /// <param name="Found">The result of the query for the composition sink.</param>
    /// <param name="SinkIsComposition">Whether the sink is the pointer of the composition callable.</param>
    /// <param name="SinkDiffersFromStore">Whether the sink has its own function table.</param>
    /// <param name="Unknown">The result of the query for <c>IUnknown</c>.</param>
    /// <param name="UnknownIsStore">Whether <c>IUnknown</c> is the pointer of the store.</param>
    /// <param name="Unsupported">The result of a query for an interface that the store does not have.</param>
    /// <param name="Remaining">The reference count after releasing the sink.</param>
    private readonly record struct InterfaceResult(int Found, bool SinkIsComposition, bool SinkDiffersFromStore, int Unknown, bool UnknownIsStore, int Unsupported, int Remaining);

    /// <summary>A sink that the text services advised, as a native object with a function table.</summary>
    private sealed unsafe class FakeSink : IComTarget, IDisposable
    {
        /// <summary>The number of slots of the fake sink.</summary>
        private const int SinkSlots = TsfConstants.SinkLockGrantedSlot + 1;

        /// <summary>The function table that all fake sinks share.</summary>
        private static readonly nint* Vtable = Build();

        /// <summary>The object that native code calls through, created when the pointer is first asked for.</summary>
        private ComCallable? _callable;

        /// <summary>Gets or sets the callback that runs when the sink is granted a lock.</summary>
        internal Func<int, int>? OnLock { get; set; }

        /// <summary>Gets the interface pointer.</summary>
        internal nint Pointer => (_callable ??= new(this, Vtable)).Pointer;

        /// <inheritdoc />
        public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == TsfConstants.TextStoreAcpSink;

        /// <inheritdoc />
        public void Dispose() => _ = _callable?.Release();

        /// <summary>Builds the function table of the sink.</summary>
        /// <returns>The table.</returns>
        private static nint* Build()
        {
            var table = ComCallable.NewVtable(SinkSlots);
            for (var slot = ComCallable.UnknownSlots; slot < SinkSlots; slot++)
            {
                table[slot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&Ignored;
            }

            table[TsfConstants.SinkLockGrantedSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&LockGranted;
            return table;
        }

        /// <summary>A notification that the checks do not look at.</summary>
        /// <param name="self">The interface pointer.</param>
        /// <returns>Success.</returns>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Ignored(nint self) => 0;

        /// <summary>The <c>OnLockGranted</c> call.</summary>
        /// <param name="self">The interface pointer.</param>
        /// <param name="flags">The lock flags.</param>
        /// <returns>The result of the callback.</returns>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int LockGranted(nint self, uint flags) => ComCallable.Resolve<FakeSink>(self)?.OnLock?.Invoke((int)flags) ?? 0;
    }
}
