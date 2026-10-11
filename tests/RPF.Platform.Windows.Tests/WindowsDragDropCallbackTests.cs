// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the drop target and the drop source through their own function tables, as the operating system's drag loop does.</summary>
public sealed class WindowsDragDropCallbackTests
{
    /// <summary>The window handle the tests use.</summary>
    private const nint Window = 0x1234;

    /// <summary>The horizontal offset of the client area from the screen origin.</summary>
    private const int OffsetX = 10;

    /// <summary>The vertical offset of the client area from the screen origin.</summary>
    private const int OffsetY = 20;

    /// <summary>The horizontal position of the first drag event in the window.</summary>
    private const int FirstX = 100;

    /// <summary>The vertical position of the first drag event in the window.</summary>
    private const int FirstY = 200;

    /// <summary>The horizontal position of the second drag event in the window.</summary>
    private const int SecondX = 5;

    /// <summary>The vertical position of the second drag event in the window.</summary>
    private const int SecondY = 10;

    /// <summary>The horizontal position of the third drag event in the window.</summary>
    private const int ThirdX = 6;

    /// <summary>The vertical position of the third drag event in the window.</summary>
    private const int ThirdY = 11;

    /// <summary>The effects of copy and move together.</summary>
    private const uint CopyOrMove = OleConstants.EffectCopy | OleConstants.EffectMove;

    /// <summary>The reference count of the data object while the creator, the reader and the test hold it.</summary>
    private const int HeldByThree = 3;

    /// <summary>The reference count of the data object while the creator and the test hold it.</summary>
    private const int HeldByTwo = 2;

    /// <summary>The name of the enter call.</summary>
    private const string EnterCall = "enter";

    /// <summary>The name of the over call.</summary>
    private const string OverCall = "over";

    /// <summary>The name of the leave call.</summary>
    private const string LeaveCall = "leave";

    /// <summary>The name of the drop call.</summary>
    private const string DropCall = "drop";

    /// <summary>A drag enters, moves and drops: the sink gets the data, the point in the window, the allowed effects and the key states, and the effect it answers goes back.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TargetFeedsEnterOverAndDropToTheSink()
    {
        FakeOleServices services = new() { ClientOffsetX = OffsetX, ClientOffsetY = OffsetY };
        ManagedDataObject data = new([(DataFormats.UnicodeText, "hi"u8.ToArray())], services);
        FakeSink sink = new() { Enter = DragDropEffects.Copy, Over = DragDropEffects.Move, Dropped = DragDropEffects.Link };
        WindowsDropTarget target = new(Window, sink, services);
        var enter = Enter(target, data.Callable.Pointer, OleConstants.KeyControl | OleConstants.KeyLeftButton, FirstX + OffsetX, FirstY + OffsetY, CopyOrMove, out var enterEffect);
        var over = Over(target, OleConstants.KeyShift, SecondX + OffsetX, SecondY + OffsetY, CopyOrMove, out var overEffect);
        var drop = Drop(target, data.Callable.Pointer, OleConstants.KeyAlt, ThirdX + OffsetX, ThirdY + OffsetY, OleConstants.EffectMove, out var dropEffect);
        await Assert.That(enter).IsEqualTo(OleConstants.Ok);
        await Assert.That(enterEffect).IsEqualTo(OleConstants.EffectCopy);
        await Assert.That(over).IsEqualTo(OleConstants.Ok);
        await Assert.That(overEffect).IsEqualTo(OleConstants.EffectMove);
        await Assert.That(drop).IsEqualTo(OleConstants.Ok);
        await Assert.That(dropEffect).IsEqualTo(OleConstants.EffectLink);
        await Assert.That(sink.Calls).IsEquivalentTo([EnterCall, OverCall, DropCall]);
        await Assert.That(sink.Points).IsEquivalentTo([new Point(FirstX, FirstY), new Point(SecondX, SecondY), new Point(ThirdX, ThirdY)]);
        await Assert.That(sink.Allowed).IsEquivalentTo([DragDropEffects.Copy | DragDropEffects.Move, DragDropEffects.Copy | DragDropEffects.Move, DragDropEffects.Move]);
        await Assert.That(sink.Keys).IsEquivalentTo(
        [
            DragDropKeyStates.ControlKey | DragDropKeyStates.LeftMouseButton,
            DragDropKeyStates.ShiftKey,
            DragDropKeyStates.AltKey,
        ]);
        await Assert.That(sink.Formats).IsEquivalentTo([DataFormats.UnicodeText, DataFormats.Text, DataFormats.OemText]);
        await Assert.That(sink.EnterText).IsEqualTo("hi");
    }

    /// <summary>Leaving ends the drag over the window and releases the data object.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TargetReleasesTheDataWhenTheDragLeavesOrDrops()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "hi"u8.ToArray())], services);
        FakeSink sink = new();
        WindowsDropTarget target = new(Window, sink, services);
        _ = Enter(target, data.Callable.Pointer, 0, 0, 0, OleConstants.EffectCopy, out _);
        var held = data.Callable.AddRef();
        _ = data.Callable.Release();
        var leave = Leave(target);
        var afterLeave = data.Callable.AddRef();
        _ = data.Callable.Release();
        _ = Enter(target, data.Callable.Pointer, 0, 0, 0, OleConstants.EffectCopy, out _);
        _ = Drop(target, data.Callable.Pointer, 0, 0, 0, OleConstants.EffectCopy, out _);
        var afterDrop = data.Callable.AddRef();
        _ = data.Callable.Release();
        await Assert.That(held).IsEqualTo(HeldByThree);
        await Assert.That(leave).IsEqualTo(OleConstants.Ok);
        await Assert.That(afterLeave).IsEqualTo(HeldByTwo);
        await Assert.That(afterDrop).IsEqualTo(HeldByTwo);
        await Assert.That(sink.Calls).IsEquivalentTo([EnterCall, LeaveCall, EnterCall, DropCall]);
    }

    /// <summary>The shell's drag helper is told of every enter, move, leave and drop with the screen point and the effect the sink answered, and is disposed with the target.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TargetFeedsTheShellDragHelper()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([(DataFormats.UnicodeText, "hi"u8.ToArray())], services);
        FakeSink sink = new() { Enter = DragDropEffects.Copy, Over = DragDropEffects.Move, Dropped = DragDropEffects.Link };
        FakeShellHelper helper = new();
        WindowsDropTarget target = new(Window, sink, services, helper);
        _ = Enter(target, data.Callable.Pointer, 0, FirstX, FirstY, CopyOrMove, out _);
        _ = Over(target, 0, SecondX, SecondY, CopyOrMove, out _);
        _ = Leave(target);
        _ = Enter(target, data.Callable.Pointer, 0, FirstX, FirstY, CopyOrMove, out _);
        _ = Drop(target, data.Callable.Pointer, 0, ThirdX, ThirdY, OleConstants.EffectMove, out _);
        target.Dispose();
        await Assert.That(helper.Calls).IsEquivalentTo(
        [
            $"enter {Window} {data.Callable.Pointer} {FirstX},{FirstY} {OleConstants.EffectCopy}",
            $"over {SecondX},{SecondY} {OleConstants.EffectMove}",
            "leave",
            $"enter {Window} {data.Callable.Pointer} {FirstX},{FirstY} {OleConstants.EffectCopy}",
            $"drop {data.Callable.Pointer} {ThirdX},{ThirdY} {OleConstants.EffectLink}",
            "dispose",
        ]);
    }

    /// <summary>A sink that fails does not let the exception cross the native boundary.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TargetAnswersAFailingSinkWithAnErrorResult()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([], services);
        FakeSink sink = new() { ThrowOnOver = true };
        WindowsDropTarget target = new(Window, sink, services);
        _ = Enter(target, data.Callable.Pointer, 0, 0, 0, OleConstants.EffectCopy, out _);
        var over = Over(target, 0, 0, 0, OleConstants.EffectCopy, out var effect);
        await Assert.That(over).IsEqualTo(OleConstants.Unexpected);
        await Assert.That(effect).IsEqualTo(OleConstants.EffectCopy);
        await Assert.That(ComCallable.LastFailure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>The drop target answers its own interfaces and refuses others; a sink that takes no key states is fed without them.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TargetAnswersItsInterfacesAndWorksWithoutKeyStates()
    {
        FakeOleServices services = new();
        ManagedDataObject data = new([], services);
        PlainSink sink = new();
        WindowsDropTarget target = new(Window, sink, services);
        var known = ComClient.QueryInterface(target.Callable.Pointer, OleConstants.IDropTarget, out _);
        var refused = ComClient.QueryInterface(target.Callable.Pointer, OleConstants.IDataObject, out _);
        var enter = Enter(target, data.Callable.Pointer, OleConstants.KeyControl, 0, 0, OleConstants.EffectCopy, out var effect);
        await Assert.That(known).IsEqualTo(OleConstants.Ok);
        await Assert.That(refused).IsEqualTo(OleConstants.NoInterface);
        await Assert.That(enter).IsEqualTo(OleConstants.Ok);
        await Assert.That(effect).IsEqualTo(OleConstants.EffectNone);
        await Assert.That(sink.Entered).IsTrue();
    }

    /// <summary>The drop source asks the framework's source, and maps the answer and the key states.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceAsksTheFrameworkWhetherToContinue()
    {
        FakeSourceSink sink = new();
        WindowsDropSource source = new(sink);
        sink.Action = DragAction.Continue;
        var proceed = Query(source, escape: false, OleConstants.KeyLeftButton | OleConstants.KeyControl);
        sink.Action = DragAction.Drop;
        var drop = Query(source, escape: false, 0);
        sink.Action = DragAction.Cancel;
        var cancel = Query(source, escape: true, 0);
        await Assert.That(proceed).IsEqualTo(OleConstants.Ok);
        await Assert.That(drop).IsEqualTo(OleConstants.DragDropDrop);
        await Assert.That(cancel).IsEqualTo(OleConstants.DragDropCancel);
        await Assert.That(sink.Queries).IsEquivalentTo(
        [
            (false, DragDropKeyStates.LeftMouseButton | DragDropKeyStates.ControlKey),
            (false, DragDropKeyStates.None),
            (true, DragDropKeyStates.None),
        ]);
    }

    /// <summary>A cancel that the framework asked for ends the drag without asking again.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceCancelsWhenTheFrameworkAsks()
    {
        FakeSourceSink sink = new();
        WindowsDropSource source = new(sink);
        source.RequestCancel();
        var result = Query(source, escape: false, OleConstants.KeyLeftButton);
        await Assert.That(result).IsEqualTo(OleConstants.DragDropCancel);
        await Assert.That(source.CancelRequested).IsTrue();
        await Assert.That(sink.Queries.Count).IsEqualTo(0);
    }

    /// <summary>Feedback uses the standard cursors unless the framework's source handled it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceReturnsTheCursorChoiceOfTheFramework()
    {
        FakeSourceSink sink = new();
        WindowsDropSource source = new(sink);
        sink.UseDefaultCursors = true;
        var standard = Feedback(source, OleConstants.EffectCopy | OleConstants.EffectScroll);
        sink.UseDefaultCursors = false;
        var custom = Feedback(source, OleConstants.EffectMove);
        await Assert.That(standard).IsEqualTo(OleConstants.DragDropUseDefaultCursors);
        await Assert.That(custom).IsEqualTo(OleConstants.Ok);
        await Assert.That(sink.Feedback).IsEquivalentTo([DragDropEffects.Copy | DragDropEffects.Scroll, DragDropEffects.Move]);
    }

    /// <summary>Without the framework's callbacks the source cancels on Escape, drops when the left button is up and reports the effect.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceFallsBackToTheDefaultAnswers()
    {
        PlainSourceSink sink = new();
        WindowsDropSource source = new(sink);
        var escape = Query(source, escape: true, OleConstants.KeyLeftButton);
        var released = Query(source, escape: false, 0);
        var held = Query(source, escape: false, OleConstants.KeyLeftButton);
        var feedback = Feedback(source, OleConstants.EffectLink);
        await Assert.That(escape).IsEqualTo(OleConstants.DragDropCancel);
        await Assert.That(released).IsEqualTo(OleConstants.DragDropDrop);
        await Assert.That(held).IsEqualTo(OleConstants.Ok);
        await Assert.That(feedback).IsEqualTo(OleConstants.DragDropUseDefaultCursors);
        await Assert.That(sink.Effect).IsEqualTo(DragDropEffects.Link);
    }

    /// <summary>A failing framework source cancels the drag and uses the standard cursors rather than letting the exception through.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceAnswersFailuresWithSafeResults()
    {
        FakeSourceSink sink = new() { Throw = true };
        WindowsDropSource source = new(sink);
        var query = Query(source, escape: false, OleConstants.KeyLeftButton);
        var feedback = Feedback(source, OleConstants.EffectCopy);
        await Assert.That(query).IsEqualTo(OleConstants.DragDropCancel);
        await Assert.That(feedback).IsEqualTo(OleConstants.DragDropUseDefaultCursors);
    }

    /// <summary>The drop source answers its own interfaces only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceAnswersItsInterfaces()
    {
        WindowsDropSource source = new(new PlainSourceSink());
        var known = ComClient.QueryInterface(source.Callable.Pointer, OleConstants.IDropSource, out _);
        var refused = ComClient.QueryInterface(source.Callable.Pointer, OleConstants.IDropTarget, out _);
        await Assert.That(known).IsEqualTo(OleConstants.Ok);
        await Assert.That(refused).IsEqualTo(OleConstants.NoInterface);
    }

    /// <summary>Calls <c>IDropTarget::DragEnter</c> through the function table.</summary>
    /// <param name="target">The drop target.</param>
    /// <param name="data">The data object.</param>
    /// <param name="keys">The key state.</param>
    /// <param name="x">The screen x.</param>
    /// <param name="y">The screen y.</param>
    /// <param name="effects">The allowed effects.</param>
    /// <param name="result">Receives the effect.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Enter(WindowsDropTarget target, nint data, uint keys, int x, int y, uint effects, out uint result)
    {
        var effect = effects;
        var pointer = target.Callable.Pointer;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint, uint, PointL, uint*, int>)Slot(pointer, ComClient.TargetEnterSlot))(pointer, data, keys, new() { X = x, Y = y }, &effect);
        result = effect;
        return hr;
    }

    /// <summary>Calls <c>IDropTarget::DragOver</c> through the function table.</summary>
    /// <param name="target">The drop target.</param>
    /// <param name="keys">The key state.</param>
    /// <param name="x">The screen x.</param>
    /// <param name="y">The screen y.</param>
    /// <param name="effects">The allowed effects.</param>
    /// <param name="result">Receives the effect.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Over(WindowsDropTarget target, uint keys, int x, int y, uint effects, out uint result)
    {
        var effect = effects;
        var pointer = target.Callable.Pointer;
        var hr = ((delegate* unmanaged[Stdcall]<nint, uint, PointL, uint*, int>)Slot(pointer, ComClient.TargetOverSlot))(pointer, keys, new() { X = x, Y = y }, &effect);
        result = effect;
        return hr;
    }

    /// <summary>Calls <c>IDropTarget::DragLeave</c> through the function table.</summary>
    /// <param name="target">The drop target.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Leave(WindowsDropTarget target)
    {
        var pointer = target.Callable.Pointer;
        return ((delegate* unmanaged[Stdcall]<nint, int>)Slot(pointer, ComClient.TargetLeaveSlot))(pointer);
    }

    /// <summary>Calls <c>IDropTarget::Drop</c> through the function table.</summary>
    /// <param name="target">The drop target.</param>
    /// <param name="data">The data object.</param>
    /// <param name="keys">The key state.</param>
    /// <param name="x">The screen x.</param>
    /// <param name="y">The screen y.</param>
    /// <param name="effects">The allowed effects.</param>
    /// <param name="result">Receives the effect.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Drop(WindowsDropTarget target, nint data, uint keys, int x, int y, uint effects, out uint result)
    {
        var effect = effects;
        var pointer = target.Callable.Pointer;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint, uint, PointL, uint*, int>)Slot(pointer, ComClient.TargetDropSlot))(pointer, data, keys, new() { X = x, Y = y }, &effect);
        result = effect;
        return hr;
    }

    /// <summary>Calls <c>IDropSource::QueryContinueDrag</c> through the function table.</summary>
    /// <param name="source">The drop source.</param>
    /// <param name="escape">Whether Escape is held.</param>
    /// <param name="keys">The key state.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Query(WindowsDropSource source, bool escape, uint keys)
    {
        var pointer = source.Callable.Pointer;
        return ((delegate* unmanaged[Stdcall]<nint, int, uint, int>)Slot(pointer, ComClient.SourceQuerySlot))(pointer, escape ? 1 : 0, keys);
    }

    /// <summary>Calls <c>IDropSource::GiveFeedback</c> through the function table.</summary>
    /// <param name="source">The drop source.</param>
    /// <param name="effect">The effect.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static unsafe int Feedback(WindowsDropSource source, uint effect)
    {
        var pointer = source.Callable.Pointer;
        return ((delegate* unmanaged[Stdcall]<nint, uint, int>)Slot(pointer, ComClient.SourceFeedbackSlot))(pointer, effect);
    }

    /// <summary>Reads the function pointer of a slot.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The function pointer.</returns>
    private static unsafe nint Slot(nint pointer, int slot) => (*(nint**)pointer)[slot];

    /// <summary>A drop sink that records the calls and takes key states.</summary>
    private sealed class FakeSink : INativeDropSink, INativeDropKeyStates
    {
        /// <summary>The key states set for the next call.</summary>
        private DragDropKeyStates? _keys;

        /// <summary>Gets the names of the calls.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets the points of the calls that have one.</summary>
        internal List<Point> Points { get; } = [];

        /// <summary>Gets the allowed effects of the calls that have them.</summary>
        internal List<DragDropEffects> Allowed { get; } = [];

        /// <summary>Gets the key states of the calls that have them.</summary>
        internal List<DragDropKeyStates> Keys { get; } = [];

        /// <summary>Gets the formats of the data when the drag entered.</summary>
        internal List<string> Formats { get; } = [];

        /// <summary>Gets the text of the data when the drag entered.</summary>
        internal string? EnterText { get; private set; }

        /// <summary>Gets or sets the effect <see cref="DragEnter"/> answers.</summary>
        internal DragDropEffects Enter { get; set; }

        /// <summary>Gets or sets the effect <see cref="DragOver"/> answers.</summary>
        internal DragDropEffects Over { get; set; }

        /// <summary>Gets or sets the effect <see cref="Drop"/> answers.</summary>
        internal DragDropEffects Dropped { get; set; }

        /// <summary>Gets or sets whether <see cref="DragOver"/> throws.</summary>
        internal bool ThrowOnOver { get; set; }

        /// <inheritdoc/>
        public DragDropEffects DragEnter(INativeDropData data, Point point, DragDropEffects allowedEffects)
        {
            Record(EnterCall, point, allowedEffects);
            Formats.AddRange(data.Formats);
            EnterText = Encoding.UTF8.GetString(data.Read(DataFormats.UnicodeText)!);
            return Enter;
        }

        /// <inheritdoc/>
        public DragDropEffects DragOver(Point point, DragDropEffects allowedEffects)
        {
            if (ThrowOnOver)
            {
                throw new InvalidOperationException(OverCall);
            }

            Record(OverCall, point, allowedEffects);
            return Over;
        }

        /// <inheritdoc/>
        public void DragLeave() => Calls.Add(LeaveCall);

        /// <inheritdoc/>
        public DragDropEffects Drop(Point point, DragDropEffects effects)
        {
            Record(DropCall, point, effects);
            return Dropped;
        }

        /// <inheritdoc/>
        public void SetNativeKeyStates(DragDropKeyStates? states) => _keys = states;

        /// <summary>Records a call.</summary>
        /// <param name="name">The name of the call.</param>
        /// <param name="point">The point.</param>
        /// <param name="effects">The allowed effects.</param>
        private void Record(string name, Point point, DragDropEffects effects)
        {
            Calls.Add(name);
            Points.Add(point);
            Allowed.Add(effects);
            Keys.Add(_keys.GetValueOrDefault());
        }
    }

    /// <summary>A shell drag helper that records its calls.</summary>
    private sealed class FakeShellHelper : IShellDragHelper
    {
        /// <summary>Gets the calls, as text.</summary>
        internal List<string> Calls { get; } = [];

        /// <inheritdoc/>
        public bool InitializeSource(in DragImageRecord image, nint dataObject)
        {
            Calls.Add($"source {image.Width}x{image.Height} {dataObject}");
            return true;
        }

        /// <inheritdoc/>
        public void TargetEnter(nint window, nint dataObject, PointL point, uint effect) => Calls.Add($"enter {window} {dataObject} {point.X},{point.Y} {effect}");

        /// <inheritdoc/>
        public void TargetOver(PointL point, uint effect) => Calls.Add($"over {point.X},{point.Y} {effect}");

        /// <inheritdoc/>
        public void TargetLeave() => Calls.Add("leave");

        /// <inheritdoc/>
        public void TargetDrop(nint dataObject, PointL point, uint effect) => Calls.Add($"drop {dataObject} {point.X},{point.Y} {effect}");

        /// <inheritdoc/>
        public void Dispose() => Calls.Add("dispose");
    }

    /// <summary>A drop sink that takes no key states.</summary>
    private sealed class PlainSink : INativeDropSink
    {
        /// <summary>Gets whether a drag entered.</summary>
        internal bool Entered { get; private set; }

        /// <inheritdoc/>
        public DragDropEffects DragEnter(INativeDropData data, Point point, DragDropEffects allowedEffects)
        {
            Entered = true;
            return DragDropEffects.None;
        }

        /// <inheritdoc/>
        public DragDropEffects DragOver(Point point, DragDropEffects allowedEffects) => DragDropEffects.None;

        /// <inheritdoc/>
        public void DragLeave()
        {
            // Nothing to end.
        }

        /// <inheritdoc/>
        public DragDropEffects Drop(Point point, DragDropEffects effects) => DragDropEffects.None;
    }

    /// <summary>A drag source sink with the framework's callbacks.</summary>
    private sealed class FakeSourceSink : INativeDragSourceSink, INativeDragSourceCallbacks
    {
        /// <summary>Gets the queries the source made.</summary>
        internal List<(bool Escape, DragDropKeyStates Keys)> Queries { get; } = [];

        /// <summary>Gets the effects the source gave feedback for.</summary>
        internal List<DragDropEffects> Feedback { get; } = [];

        /// <summary>Gets or sets the action <see cref="QueryContinueDrag"/> answers.</summary>
        internal DragAction Action { get; set; }

        /// <summary>Gets or sets whether <see cref="GiveFeedback"/> asks for the standard cursors.</summary>
        internal bool UseDefaultCursors { get; set; }

        /// <summary>Gets or sets whether the callbacks throw.</summary>
        internal bool Throw { get; set; }

        /// <inheritdoc/>
        public DragAction QueryContinueDrag(bool escapePressed, DragDropKeyStates keyStates)
        {
            if (Throw)
            {
                throw new InvalidOperationException(nameof(QueryContinueDrag));
            }

            Queries.Add((escapePressed, keyStates));
            return Action;
        }

        /// <inheritdoc/>
        public bool GiveFeedback(DragDropEffects effect)
        {
            if (Throw)
            {
                throw new InvalidOperationException(nameof(GiveFeedback));
            }

            Feedback.Add(effect);
            return UseDefaultCursors;
        }

        /// <inheritdoc/>
        void INativeDragSourceSink.EffectChanged(DragDropEffects effect)
        {
            // The effect reaches the source through GiveFeedback.
        }

        /// <inheritdoc/>
        void INativeDragSourceSink.Completed(DragDropEffects effect)
        {
            // Not needed by these tests.
        }

        /// <inheritdoc/>
        void INativeDragSourceSink.Cancelled()
        {
            // Not needed by these tests.
        }
    }

    /// <summary>A drag source sink without the framework's callbacks.</summary>
    private sealed class PlainSourceSink : INativeDragSourceSink
    {
        /// <summary>Gets the last effect reported.</summary>
        internal DragDropEffects Effect { get; private set; }

        /// <inheritdoc/>
        public void EffectChanged(DragDropEffects effect) => Effect = effect;

        /// <inheritdoc/>
        public void Completed(DragDropEffects effect)
        {
            // Not needed by these tests.
        }

        /// <inheritdoc/>
        public void Cancelled()
        {
            // Not needed by these tests.
        }
    }
}
