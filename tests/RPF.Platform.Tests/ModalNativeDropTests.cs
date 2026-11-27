// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Platform.Tests;

/// <summary>Exercises native callback boundaries during dialog-owner modality.</summary>
[NotInParallel]
public sealed class ModalNativeDropTests
{
    /// <summary>The native surface extent.</summary>
    private const uint Extent = 100;

    /// <summary>A point inside the second editor.</summary>
    private const int OtherTargetPoint = 51;

    /// <summary>A distinct point within the first editor.</summary>
    private const int SameTargetPoint = 30;

    /// <summary>The initial and fresh enters that should be routed.</summary>
    private const int ExpectedEnters = 2;

    /// <summary>The previously installed test text service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic measurement for the native host's layout.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FixedMeasurer();
    }

    /// <summary>Restores the text service for other test classes.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The key states an operating system reports with a drag event reach the drag events, and drags that report none use the left button and the modifier keys.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReportedKeyStatesReachTheDragEvents()
    {
        using var fixture = new DropFixture();
        List<DragDropKeyStates> seen = [];
        fixture.Editor.AddHandler(DragDrop.DragEnterEvent, new DragEventHandler((_, e) => seen.Add(e.KeyStates)), true);
        fixture.Editor.AddHandler(DragDrop.DragOverEvent, new DragEventHandler((_, e) => seen.Add(e.KeyStates)), true);
        _ = fixture.Enter();
        ((INativeDropKeyStates)fixture.Sink).SetNativeKeyStates(DragDropKeyStates.ControlKey | DragDropKeyStates.RightMouseButton);
        _ = fixture.Over();
        await Assert.That(seen[0]).IsEqualTo(DragDropKeyStates.LeftMouseButton);
        await Assert.That(seen[1]).IsEqualTo(DragDropKeyStates.ControlKey | DragDropKeyStates.RightMouseButton);
    }

    /// <summary>New callbacks are suppressed through nested leases and do not resume an old hover.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ModalCallbacksRetireHoverWithoutRoutedLeave()
    {
        using var fixture = new DropFixture();
        using var unrelated = new DropFixture();
        var entered = 0;
        var left = 0;
        fixture.Editor.AddHandler(DragDrop.DragEnterEvent, new DragEventHandler((_, _) => entered++), true);
        fixture.Editor.AddHandler(DragDrop.DragLeaveEvent, new DragEventHandler((_, _) => left++), true);
        _ = fixture.Enter();
        var caretBefore = fixture.Caret;
        DragDropEffects enter;
        DragDropEffects over;
        DragDropEffects drop;
        DragDropEffects other;
        using (var outer = fixture.Modal())
        {
            using (var inner = fixture.Modal())
            {
                enter = fixture.Enter();
                over = fixture.Over();
                drop = fixture.Drop();
                fixture.Sink.DragLeave();
                other = unrelated.Enter();
            }

            _ = fixture.Enter();
        }

        var staleDrop = fixture.Drop();
        var caretAfter = fixture.Caret;
        var fresh = fixture.Enter();
        await Assert.That(caretBefore >= 0).IsTrue();
        await Assert.That(caretAfter).IsEqualTo(-1);
        await Assert.That(enter).IsEqualTo(DragDropEffects.None);
        await Assert.That(over).IsEqualTo(DragDropEffects.None);
        await Assert.That(drop).IsEqualTo(DragDropEffects.None);
        await Assert.That(staleDrop).IsEqualTo(DragDropEffects.None);
        await Assert.That(other).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(fresh).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(entered).IsEqualTo(ExpectedEnters);
        await Assert.That(left).IsEqualTo(0);
    }

    /// <summary>An in-flight preview completes its bubble before retiring editor feedback.</summary>
    /// <param name="over">Whether to interrupt an over rather than an enter.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InFlightHoverCompletesRouteAndClearsCaret(bool over)
    {
        using var fixture = new DropFixture();
        if (over)
        {
            _ = fixture.Enter();
        }

        var bubbles = 0;
        DragEventHandler preview = (_, _) => { using var lease = fixture.Modal(); };
        if (over)
        {
            fixture.Editor.PreviewDragOver += preview;
            fixture.Editor.AddHandler(DragDrop.DragOverEvent, new DragEventHandler((_, _) => bubbles++), true);
        }
        else
        {
            fixture.Editor.PreviewDragEnter += preview;
            fixture.Editor.AddHandler(DragDrop.DragEnterEvent, new DragEventHandler((_, _) => bubbles++), true);
        }

        var effect = over ? fixture.Over() : fixture.Enter();
        await Assert.That(bubbles).IsEqualTo(1);
        await Assert.That(effect).IsEqualTo(DragDropEffects.None);
        await Assert.That(fixture.Caret).IsEqualTo(-1);
        await Assert.That(fixture.Drop()).IsEqualTo(DragDropEffects.None);
    }

    /// <summary>Opening a dialog in preview or editor notification preserves committed text and effect.</summary>
    /// <param name="preview">Whether the dialog opens before the editor drop handler.</param>
    /// <param name="requestedEffect">The source effect to preserve.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, DragDropEffects.Copy)]
    [Arguments(true, DragDropEffects.Copy)]
    [Arguments(false, DragDropEffects.Move)]
    [Arguments(true, DragDropEffects.Move)]
    public async Task InFlightDropPreservesCommitAndEffect(bool preview, DragDropEffects requestedEffect)
    {
        using var fixture = new DropFixture();
        var opened = 0;
        var modalLeases = new List<IDisposable>();
        if (preview)
        {
            fixture.Editor.PreviewDrop += (_, _) =>
            {
                modalLeases.Add(fixture.Modal()!);
                opened++;
            };
        }
        else
        {
            fixture.Editor.TextChanged += (_, _) =>
            {
                modalLeases.Add(fixture.Modal()!);
                opened++;
            };
        }

        _ = fixture.Enter(allowedEffects: requestedEffect);
        DragDropEffects effect;
        try
        {
            effect = fixture.Drop(requestedEffect);
        }
        finally
        {
            foreach (var lease in modalLeases)
            {
                lease.Dispose();
            }
        }

        await Assert.That(opened).IsEqualTo(1);
        await Assert.That(fixture.Editor.Text).IsEqualTo("drag");
        await Assert.That(effect).IsEqualTo(requestedEffect);
        await Assert.That(fixture.Caret).IsEqualTo(-1);
        await Assert.That(fixture.Drop()).IsEqualTo(DragDropEffects.None);
    }

    /// <summary>A terminal callback detaches first so its handler can enter the next session.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DropHandlerCanStartIndependentSession()
    {
        using var fixture = new DropFixture();
        var nested = DragDropEffects.None;
        var nestedCaret = -1;
        fixture.Editor.PreviewDrop += (_, _) =>
        {
            nested = fixture.Enter();
            nestedCaret = fixture.Caret;
        };
        _ = fixture.Enter();
        var first = fixture.Drop();
        var afterDrop = fixture.Caret;
        var next = fixture.Over();
        await Assert.That(first).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(nested).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(next).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(afterDrop).IsEqualTo(nestedCaret);
        await Assert.That(nestedCaret >= 0).IsTrue();
    }

    /// <summary>Resumed old routes neither overwrite newer feedback nor leave the old editor's caret.</summary>
    /// <param name="differentEditor">Whether the nested session targets a different editor.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantSessionOwnsItsFeedback(bool differentEditor)
    {
        using var fixture = new DropFixture();
        fixture.Editor.Text = "abcdef";
        var reentered = false;
        var nestedCaret = -1;
        fixture.Editor.PreviewDragOver += (_, _) =>
        {
            if (reentered)
            {
                return;
            }

            reentered = true;
            fixture.Modal()?.Dispose();

            _ = fixture.Enter(differentEditor ? OtherTargetPoint : SameTargetPoint);
            nestedCaret = differentEditor ? fixture.SecondCaret : fixture.Caret;
        };
        _ = fixture.Enter();
        var retired = fixture.Over();
        await Assert.That(retired).IsEqualTo(DragDropEffects.None);
        await Assert.That(differentEditor ? fixture.SecondCaret : fixture.Caret).IsEqualTo(nestedCaret);
        if (differentEditor)
        {
            await Assert.That(fixture.Caret).IsEqualTo(-1);
        }

        await Assert.That(fixture.Over()).IsEqualTo(DragDropEffects.Copy);
    }

    /// <summary>Rich text hover feedback is retired without synthesizing routed leave input.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RichTextHoverCaretIsRetired()
    {
        using var fixture = new DropFixture();
        var leaves = 0;
        fixture.RichEditor.AddHandler(DragDrop.DragLeaveEvent, new DragEventHandler((_, _) => leaves++), true);
        var effect = fixture.Enter(1, OtherTargetPoint);
        var before = fixture.RichCaret;
        fixture.Modal()?.Dispose();

        await Assert.That(effect).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(before >= 0).IsTrue();
        await Assert.That(fixture.RichCaret).IsEqualTo(-1);
        await Assert.That(leaves).IsEqualTo(0);
    }

    /// <summary>Modality entered while switching targets retires feedback on both route targets.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ModalLeaveDuringTargetSwitchClearsBothCarets()
    {
        using var fixture = new DropFixture();
        fixture.Editor.PreviewDragLeave += (_, _) => { using var lease = fixture.Modal(); };
        _ = fixture.Enter();
        var effect = fixture.Sink.DragOver(new(OtherTargetPoint, 1), DragDropEffects.Copy);
        await Assert.That(effect).IsEqualTo(DragDropEffects.None);
        await Assert.That(fixture.Caret).IsEqualTo(-1);
        await Assert.That(fixture.SecondCaret).IsEqualTo(-1);
        await Assert.That(fixture.Drop()).IsEqualTo(DragDropEffects.None);
    }

    /// <summary>A native leave detaches before its preview can enter the next session.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LeaveHandlerCanStartIndependentSession()
    {
        using var fixture = new DropFixture();
        var nestedCaret = -1;
        fixture.Editor.PreviewDragLeave += (_, _) =>
        {
            _ = fixture.Enter(SameTargetPoint);
            nestedCaret = fixture.Caret;
        };
        _ = fixture.Enter();
        fixture.Sink.DragLeave();
        var afterLeave = fixture.Caret;
        var over = fixture.Over();
        await Assert.That(afterLeave).IsEqualTo(nestedCaret);
        await Assert.That(nestedCaret >= 0).IsTrue();
        await Assert.That(over).IsEqualTo(DragDropEffects.Copy);
    }

    /// <summary>A throwing deferred leave clears its old feedback and preserves any newer session.</summary>
    /// <param name="reenter">Whether the throwing handler starts a new native session.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingDeferredLeaveRetiresOldFeedback(bool reenter)
    {
        using var fixture = new DropFixture();
        var failure = new InvalidOperationException("deferred native leave");
        Exception? observed = null;
        fixture.Editor.PreviewDragOver += (_, _) => fixture.Sink.DragLeave();
        fixture.Editor.PreviewDragLeave += (_, _) =>
        {
            if (reenter)
            {
                _ = fixture.Enter(OtherTargetPoint);
            }

            throw failure;
        };
        _ = fixture.Enter();
        try
        {
            _ = fixture.Over();
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var oldCaret = fixture.Caret;
        var newCaret = fixture.SecondCaret;
        var dropped = fixture.Sink.Drop(new(OtherTargetPoint, 1), DragDropEffects.Copy);
        await Assert.That(observed).IsSameReferenceAs(failure);
        await Assert.That(oldCaret).IsEqualTo(-1);
        await Assert.That(newCaret >= 0).IsEqualTo(reenter);
        await Assert.That(dropped).IsEqualTo(reenter ? DragDropEffects.Copy : DragDropEffects.None);
    }

    /// <summary>Cleanup does not dispatch another routed handler while the original callback is failing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FailedHoverPreservesOriginalErrorAndRetiresFeedback()
    {
        using var fixture = new DropFixture();
        var failure = new InvalidOperationException("original native over");
        Exception? observed = null;
        var leaves = 0;
        fixture.Editor.PreviewDragOver += (_, _) =>
        {
            fixture.Sink.DragLeave();
            throw failure;
        };
        fixture.Editor.PreviewDragLeave += (_, _) => leaves++;
        _ = fixture.Enter();
        try
        {
            _ = fixture.Over();
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var caret = fixture.Caret;
        var dropped = fixture.Drop();
        await Assert.That(observed).IsSameReferenceAs(failure);
        await Assert.That(caret).IsEqualTo(-1);
        await Assert.That(leaves).IsEqualTo(0);
        await Assert.That(dropped).IsEqualTo(DragDropEffects.None);
    }

    /// <summary>A suppressed owner does not ask its native backend to start another drag.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ModalOwnerRejectsNewNativeSourceDrag()
    {
        using var fixture = new DropFixture();
        using (var lease = fixture.Modal())
        {
            _ = fixture.Begin();
        }

        var suppressedCalls = fixture.BeginCalls;
        _ = fixture.Begin();
        await Assert.That(suppressedCalls).IsEqualTo(0);
        await Assert.That(fixture.BeginCalls).IsEqualTo(1);
    }

    /// <summary>Owns a native host with deterministic geometry and drag data.</summary>
    private sealed class DropFixture : IDisposable
    {
        /// <summary>The built-in feedback field inspected by the tests.</summary>
        private const string CaretField = "_dropCaret";

        /// <summary>The size of each editor.</summary>
        private const double EditorExtent = 50;

        /// <summary>The native host.</summary>
        private readonly PlatformWpfWindow _host;

        /// <summary>The backend receiving native drag starts.</summary>
        private readonly DropBackend _backend = new();

        /// <summary>Initializes a new instance of the <see cref="DropFixture"/> class.</summary>
        internal DropFixture()
        {
            var canvas = new Canvas();
            _ = canvas.Children.Add(Editor);
            _ = canvas.Children.Add(SecondEditor);
            _ = canvas.Children.Add(RichEditor);
            Canvas.SetLeft(SecondEditor, EditorExtent);
            Canvas.SetTop(RichEditor, EditorExtent);
            var window = new Window { Content = canvas, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
            _host = new(window, _backend);
            _host.Show();
            window.Measure(new(Extent, Extent));
            window.Arrange(new(0, 0, Extent, Extent));
        }

        /// <summary>Gets the drop editor.</summary>
        internal TextBox Editor { get; } = new() { AllowDrop = true, Width = EditorExtent, Height = EditorExtent };

        /// <summary>Gets an independent target in the same owner.</summary>
        internal TextBox SecondEditor { get; } = new() { AllowDrop = true, Width = EditorExtent, Height = EditorExtent };

        /// <summary>Gets the rich text target.</summary>
        internal RichTextBox RichEditor { get; } = new() { AllowDrop = true, Width = EditorExtent, Height = EditorExtent };

        /// <summary>Gets the native sink.</summary>
        internal INativeDropSink Sink => _host;

        /// <summary>Gets the built-in caret state.</summary>
        internal int Caret => (int)typeof(TextBox).GetField(CaretField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Editor)!;

        /// <summary>Gets the second target's feedback state.</summary>
        internal int SecondCaret => (int)typeof(TextBox).GetField(CaretField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(SecondEditor)!;

        /// <summary>Gets the rich text feedback state.</summary>
        internal int RichCaret => (int)typeof(RichTextBox).GetField(CaretField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(RichEditor)!;

        /// <summary>Gets the number of native drag starts.</summary>
        internal int BeginCalls => _backend.BeginCalls;

        /// <inheritdoc />
        public void Dispose() => _host.Dispose();

        /// <summary>Requests a new native source drag.</summary>
        /// <returns>Whether the backend accepted the request.</returns>
        internal bool Begin() => ((INativeDragSource)_host).TryBegin(new DataObject("source"), DragDropEffects.Copy, new DragProgress());

        /// <summary>Starts a drag.</summary>
        /// <returns>The selected effect.</returns>
        /// <param name="x">The horizontal drag position.</param>
        /// <param name="y">The vertical drag position.</param>
        /// <param name="allowedEffects">The source's allowed effects.</param>
        internal DragDropEffects Enter(int x = 1, int y = 1, DragDropEffects allowedEffects = DragDropEffects.Copy) => Sink.DragEnter(new DropData(), new(x, y), allowedEffects);

        /// <summary>Moves the drag.</summary>
        /// <returns>The selected effect.</returns>
        internal DragDropEffects Over() => Sink.DragOver(new(1, 1), DragDropEffects.Copy);

        /// <summary>Drops the drag.</summary>
        /// <param name="effect">The negotiated drag effect.</param>
        /// <returns>The applied effect.</returns>
        internal DragDropEffects Drop(DragDropEffects effect = DragDropEffects.Copy) => Sink.Drop(new(1, 1), effect);

        /// <summary>Starts owner modality.</summary>
        /// <returns>The suppression lease.</returns>
        internal IDisposable? Modal() => ((IDialogInputModalHost)_host).EnterDialogInputModal();
    }

    /// <summary>Supplies text in the platform format.</summary>
    private sealed class DropData : INativeDropData
    {
        /// <inheritdoc />
        public IReadOnlyList<string> Formats => [DataFormats.UnicodeText];

        /// <inheritdoc />
        public byte[]? Read(string format) => "drag"u8.ToArray();
    }

    /// <summary>Measures portable text without requiring platform font services.</summary>
    private sealed class FixedMeasurer : ITextMeasurer
    {
        /// <summary>The fixed advance of each character.</summary>
        private const double CharacterWidth = 6;

        /// <inheritdoc />
        public Size Measure(string text, double fontSize) => new(text.Length * CharacterWidth, fontSize);
    }

    /// <summary>Receives progress from the inert source backend.</summary>
    private sealed class DragProgress : INativeDragProgress
    {
        /// <inheritdoc />
        public void EffectChanged(DragDropEffects effect) { }

        /// <inheritdoc />
        public void Completed(DragDropEffects effect) { }

        /// <inheritdoc />
        public void Cancelled() { }
    }

    /// <summary>Provides a native window with drag and modal input capabilities.</summary>
    private sealed class DropBackend : InertWindowBackend, INativeWindowBackend, IInputSuppressionBackend, INativeDragDropBackend
    {
        /// <summary>Gets the number of source drag requests.</summary>
        internal int BeginCalls { get; private set; }

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public void SetInputSuppressed(ulong handle, bool suppressed) { }

        /// <inheritdoc />
        public bool SetDropTarget(ulong handle, INativeDropSink? sink) => true;

        /// <inheritdoc />
        public bool BeginDrag(ulong handle, List<(string Name, byte[] Data)> records, DragDropEffects allowedEffects, INativeDragSourceSink sink)
        {
            BeginCalls++;
            return false;
        }

        /// <inheritdoc />
        public void CancelDrag() { }
    }
}
