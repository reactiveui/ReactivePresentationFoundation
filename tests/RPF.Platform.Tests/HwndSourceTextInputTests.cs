// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>
/// Checks that the native window of an <see cref="HwndSource"/> connects its input method to the text controls of its content, as the window of a shown
/// <see cref="Window"/> does: a focused text box tells the window about its text, and the preedit and commit notifications of the window compose in the text box.
/// </summary>
[NotInParallel]
public sealed class HwndSourceTextInputTests
{
    /// <summary>The size of the window of the source in device pixels.</summary>
    private const int Extent = 120;

    /// <summary>The identity that the fake backend gives the window of the source.</summary>
    private const ulong Identity = 11;

    /// <summary>The preedit text of the checks.</summary>
    private const string Preedit = "ni";

    /// <summary>The committed text of the checks.</summary>
    private const string Committed = "你";

    /// <summary>The name of the window of the source.</summary>
    private const string SourceName = "source";

    /// <summary>The left of the caret rectangle of the reset check.</summary>
    private const int CaretX = 1;

    /// <summary>The top of the caret rectangle of the reset check.</summary>
    private const int CaretY = 2;

    /// <summary>The width of the caret rectangle of the reset check.</summary>
    private const int CaretWidth = 3;

    /// <summary>The height of the caret rectangle of the reset check.</summary>
    private const int CaretHeight = 4;

    /// <summary>An unsupported backend or a stale window handle declines both requests.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownSelectionCannotBeReconverted()
    {
        using var windows = new WindowsNativeWindowBackend();
        await CheckBackend(new FakeTextInputBackend());
        await CheckBackend(windows);

        static async Task CheckBackend(INativeTextInputBackend backend)
        {
            await Assert.That(backend.ReconvertSelection(Identity, false)).IsFalse();
            await Assert.That(backend.ReconvertSelection(Identity, true)).IsFalse();
        }
    }

    /// <summary>Only a live top-level window can ask its own backend to reconvert a selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReconversionFollowsTheWindowLifetime()
    {
        var result = await OnDispatcherThread(static (backend, _) =>
        {
            backend.CanReconvert = true;
            using var host = new PlatformWpfWindow(new Window { Width = Extent, Height = Extent }, backend);
            ITextInputWindowHost input = host;
            var before = input.ReconvertSelection(false);
            host.Show();
            var query = input.ReconvertSelection(false);
            var execute = input.ReconvertSelection(true);
            return (before, query, execute, backend.Reconversions, backend.ReconversionHandle);
        });

        await Assert.That(result.before).IsFalse();
        await Assert.That(result.query).IsTrue();
        await Assert.That(result.execute).IsTrue();
        await Assert.That(result.Reconversions).IsEqualTo(1);
        await Assert.That(result.ReconversionHandle).IsEqualTo(Identity);
    }

    /// <summary>Exercises native clause conversion through a hosted editor and its drawing surface.</summary>
    /// <param name="rich">Whether the editor uses a flow document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeClauseUpdatesReplaceThePreviousMark(bool rich)
    {
        var result = await OnDispatcherThread((_, _) =>
        {
            TextBoxBase editor = rich ? new RichTextBox() : new TextBox();
            editor.Width = Extent;
            editor.Height = Extent;
            using var source = new HwndSource(new HwndSourceParameters(SourceName, Extent, Extent)) { RootVisual = editor };
            editor.UpdateLayout();
            FocusOn(editor);
            var router = new ImeCompositionRouter();
            const int ColorReference = 2;
            const int Red = 0xFF;
            var attr = new TsfDisplayAttribute { LineStyle = TsfConstants.LineDash, LineColorType = ColorReference, LineColor = Red };
            var dash = DrawMark([attr.ToRun(0, Preedit.Length)]);
            attr.LineStyle = TsfConstants.LineSquiggle;
            attr.BoldLine = 1;
            var wave = DrawMark([attr.ToRun(0, Preedit.Length)]);
            attr.LineStyle = TsfConstants.LineNone;
            var none = DrawMark([attr.ToRun(0, Preedit.Length)]);
            attr.LineStyle = TsfConstants.LineDot;
            var dot = DrawMark([attr.ToRun(0, Preedit.Length)]);
            var fallback = DrawMark(null);
            return (dash, wave, none, dot, fallback);

            (bool Red, bool Wave, double Thickness) DrawMark(IReadOnlyList<ImePreeditRun>? runs)
            {
                router.SetPreedit(editor, Preedit, -1, runs);
                editor.UpdateLayout();
                var view = editor.Template?.FindName("PART_ContentHost", editor) is ScrollViewer { Content: UIElement content } ? content : editor;
                using var drawing = new DrawingRecorder();
                view.RenderDrawing(drawing);
                foreach (var command in drawing.Commands)
                {
                    if (command is GeometryDrawCommand { Geometry: LineGeometry or StreamGeometry, Pen: { Brush: SolidColorBrush brush } pen } mark)
                    {
                        return (brush.Color == Colors.Red, mark.Geometry is StreamGeometry, pen.Thickness);
                    }
                }

                return default;
            }
        });

        await Assert.That(result.dash.Red).IsTrue();
        await Assert.That(result.dash.Wave).IsFalse();
        await Assert.That(result.wave.Red).IsTrue();
        await Assert.That(result.wave.Wave).IsTrue();
        await Assert.That(result.wave.Thickness).IsGreaterThan(result.dash.Thickness);
        await Assert.That(result.none.Red).IsFalse();
        await Assert.That(result.dot.Red).IsTrue();
        await Assert.That(result.fallback.Red).IsFalse();
        await Assert.That(result.fallback.Thickness).IsGreaterThan(0);
    }

    /// <summary>Querying CorrectionList checks the current selection without starting reconversion.</summary>
    /// <param name="rich">Whether to use a rich text editor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CorrectionListQueriesAndReconvertsTheFocusedSelection(bool rich)
    {
        var result = await OnDispatcherThread((backend, _) =>
        {
            TextBoxBase editor = rich ? new RichTextBox() : new TextBox();
            using var source = new HwndSource(new HwndSourceParameters(SourceName, Extent, Extent)) { RootVisual = editor };
            editor.UpdateLayout();
            var command = ApplicationCommands.CorrectionList;
            var detached = command.CanExecute(null, editor);
            FocusOn(editor);
            var unavailable = command.CanExecute(null, editor);
            backend.CanReconvert = true;
            var available = command.CanExecute(null, editor);
            var before = backend.Reconversions;
            command.Execute(null, editor);
            editor.IsReadOnly = true;
            var readOnly = command.CanExecute(null, editor);
            editor.IsReadOnly = false;
            InputMethod.SetIsInputMethodSuspended(editor, true);
            var suspended = command.CanExecute(null, editor);
            return (detached, unavailable, available, before, backend.Reconversions, backend.ReconversionHandle, readOnly, suspended);
        });

        await Assert.That(result.detached).IsFalse();
        await Assert.That(result.unavailable).IsFalse();
        await Assert.That(result.available).IsTrue();
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.Reconversions).IsEqualTo(1);
        await Assert.That(result.ReconversionHandle).IsEqualTo(Identity);
        await Assert.That(result.readOnly).IsFalse();
        await Assert.That(result.suspended).IsFalse();
    }

    /// <summary>A focused text box in a source tells the window of the source about its text, and the notifications of the window compose in it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATextBoxInASourceComposesWithTheInputMethodOfTheWindow()
    {
        var result = await OnDispatcherThread(static (backend, windows) =>
        {
            var box = new TextBox { Width = Extent, Height = Extent };
            using var source = new HwndSource(new HwndSourceParameters(SourceName, Extent, Extent)) { RootVisual = box };
            box.UpdateLayout();
            var isHost = windows.Last is ITextInputWindowHost;
            FocusOn(box);
            var reported = string.Join(" ", backend.Calls);
            var log = new List<string>();
            TextCompositionEventHandler handler = (_, e) => log.Add($"{e.RoutedEvent.Name}:{e.TextComposition.CompositionText}|{e.Text}");
            TextCompositionManager.AddPreviewTextInputStartHandler(box, handler);
            TextCompositionManager.AddPreviewTextInputHandler(box, handler);
            backend.Events.Enqueue(NativeTextInputEvent.Preedit(Preedit));
            HwndSourceRuntime.PumpWindows();
            var composing = box.Text;
            backend.Events.Enqueue(NativeTextInputEvent.Commit(Committed));
            HwndSourceRuntime.PumpWindows();
            return (isHost, reported, composing, box.Text, Log: string.Join(",", log));
        });

        using (Assert.Multiple())
        {
            await Assert.That(result.isHost).IsTrue();
            await Assert.That(result.reported).Contains($"enabled:{Identity}:True:Normal");
            await Assert.That(result.reported).Contains($"surrounding:{Identity}::0:0");
            await Assert.That(result.composing).IsEqualTo(Preedit);
            await Assert.That(result.Text).IsEqualTo(Committed);
            await Assert.That(result.Log).IsEqualTo($"PreviewTextInputStart:{Preedit}|,PreviewTextInput:|{Committed}");
        }
    }

    /// <summary>A focused rich text box in a source tells the window of the source about its text, and a commit of the window is text input of the rich text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARichTextBoxInASourceTakesTheCommitsOfTheWindow()
    {
        var result = await OnDispatcherThread(static (backend, _) =>
        {
            var box = new RichTextBox { Width = Extent, Height = Extent };
            using var source = new HwndSource(new HwndSourceParameters(SourceName, Extent, Extent)) { RootVisual = box };
            box.UpdateLayout();
            FocusOn(box);
            var reported = string.Join(" ", backend.Calls);
            var log = new List<string>();
            TextCompositionEventHandler handler = (_, e) => log.Add($"{e.RoutedEvent.Name}:{e.Text}");
            TextCompositionManager.AddPreviewTextInputHandler(box, handler);
            backend.Events.Enqueue(NativeTextInputEvent.Commit(Committed));
            HwndSourceRuntime.PumpWindows();
            return (reported, Log: string.Join(",", log));
        });

        using (Assert.Multiple())
        {
            await Assert.That(result.reported).Contains($"enabled:{Identity}:True:Normal");
            await Assert.That(result.Log).IsEqualTo($"PreviewTextInput:{Committed}");
        }
    }

    /// <summary>Resetting the input method of a source window completes a composition in progress, and without one tells the backend to forget its state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResettingTheSourceWindowCompletesTheCompositionOrResetsTheBackend()
    {
        var result = await OnDispatcherThread(static (backend, windows) =>
        {
            var box = new TextBox { Width = Extent, Height = Extent };
            using var source = new HwndSource(new HwndSourceParameters(SourceName, Extent, Extent)) { RootVisual = box };
            FocusOn(box);
            if (windows.Last is not ITextInputWindowHost host)
            {
                return (Found: false, Text: string.Empty, Resets: 0, RectangleReported: false);
            }

            backend.Events.Enqueue(NativeTextInputEvent.Preedit(Preedit));
            HwndSourceRuntime.PumpWindows();
            backend.Calls.Clear();
            host.ResetTextInput();
            var completed = box.Text;
            host.ResetTextInput();
            host.SetTextInputCursorRectangle(new(CaretX, CaretY, CaretWidth, CaretHeight));
            return (Found: true, Text: completed, Resets: backend.Calls.FindAll(static call => call.StartsWith("reset", StringComparison.Ordinal)).Count,
                RectangleReported: backend.Calls.Contains($"rect:{Identity}:{CaretX},{CaretY},{CaretWidth},{CaretHeight}"));
        });

        using (Assert.Multiple())
        {
            await Assert.That(result.Found).IsTrue();
            await Assert.That(result.Text).IsEqualTo(Preedit);
            await Assert.That(result.Resets).IsGreaterThan(0);
            await Assert.That(result.RectangleReported).IsTrue();
        }
    }

    /// <summary>A warmed pump of a source window whose content is a focused text box, with no notification waiting, allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AWarmedPumpOfASourceWindowAllocatesNothing()
    {
        const int Pumps = 256;
        var allocated = await OnDispatcherThread(static (_, windows) =>
        {
            var box = new TextBox { Width = Extent, Height = Extent };
            using var source = new HwndSource(new HwndSourceParameters(SourceName, Extent, Extent)) { RootVisual = box };
            FocusOn(box);
            var window = windows.Last!;
            for (var i = 0; i < Pumps; i++)
            {
                window.Pump();
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < Pumps; i++)
            {
                window.Pump();
            }

            return GC.GetAllocatedBytesForCurrentThread() - before;
        });

        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Gives an element the keyboard focus.</summary>
    /// <param name="element">The element.</param>
    private static void FocusOn(IInputElement element) => _ = Keyboard.Focus(element);

    /// <summary>Runs a check on a thread of its own with the window factory of the fake backend, and restores the shared state.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="check">The check, which gets the backend and the factory of the source windows.</param>
    /// <returns>The result of the check.</returns>
    private static Task<T> OnDispatcherThread<T>(Func<Backend, RecordingFactory, T> check)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                // The next test can install its own factory as soon as the task completes.
                completion.SetResult(RunWithFactory());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        thread.Start();
        return completion.Task;

        T RunWithFactory()
        {
            var previousFactory = HwndSourceRuntime.WindowFactory;
            var previousMeasurer = TextServices.Measurer;
            try
            {
                var backend = new Backend();
                var windows = new RecordingFactory(new PlatformHwndSourceWindowFactory(backend, backend));
                HwndSourceRuntime.WindowFactory = windows;
                TextServices.Measurer = new TestTextMeasurer();
                return check(backend, windows);
            }
            finally
            {
                try
                {
                    _ = Keyboard.Focus(null);
                }
                finally
                {
                    HwndSourceRuntime.WindowFactory = previousFactory;
                    TextServices.Measurer = previousMeasurer;
                }
            }
        }
    }

    /// <summary>Creates the windows of the sources through the platform factory and keeps the last one.</summary>
    /// <param name="inner">The platform factory.</param>
    private sealed class RecordingFactory(IHwndSourceWindowFactory inner) : IHwndSourceWindowFactory
    {
        /// <summary>Gets the window that was created last, or null.</summary>
        internal IHwndSourceWindow? Last { get; private set; }

        /// <inheritdoc />
        public IHwndSourceWindow? Create(HwndSourceParameters parameters, IHwndSourceWindowClient client) => Last = inner.Create(parameters, client);
    }

    /// <summary>Provides deterministic text measurements.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc />
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>A backend with one source window and an input method that records the requests and plays back queued notifications.</summary>
    private sealed class Backend : InertWindowBackend, INativeWindowBackend, INativeHwndSourceBackend, INativeTextInputBackend
    {
        /// <inheritdoc/>
        int INativeWindowBackend.SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc/>
        ulong INativeWindowBackend.Create(ReadOnlySpan<byte> title, uint width, uint height) => Identity;

        /// <inheritdoc />
        public bool SupportsWindowMessages => false;

        /// <summary>Gets the notifications that the input method sends.</summary>
        internal Queue<NativeTextInputEvent> Events { get; } = new();

        /// <summary>Gets the requests in order.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets or sets whether the input method accepts the selection.</summary>
        internal bool CanReconvert { get; set; }

        /// <summary>Gets the number of reconversion requests.</summary>
        internal int Reconversions { get; private set; }

        /// <summary>Gets the window of the most recent reconversion.</summary>
        internal ulong ReconversionHandle { get; private set; }

        /// <inheritdoc />
        public override int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public ulong CreateSourceWindow(NativeHwndSourceCreation creation, INativeWindowMessageHook? hook) => Identity;

        /// <inheritdoc />
        public nint GetNativeHandle(ulong identity) => (nint)identity;

        /// <inheritdoc />
        public void SetMessageHook(ulong identity, INativeWindowMessageHook? hook)
        {
            // The fake platform has no window messages.
        }

        /// <inheritdoc />
        public bool ResizeWindow(ulong identity, int pixelWidth, int pixelHeight, bool isClientSize) => false;

        /// <inheritdoc />
        public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose) => Record($"enabled:{handle}:{enabled}:{purpose}");

        /// <inheritdoc />
        public int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height) => Record($"rect:{handle}:{x},{y},{width},{height}");

        /// <inheritdoc />
        public int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor) => Record($"surrounding:{handle}:{text}:{cursor}:{anchor}");

        /// <inheritdoc />
        public bool ReconvertSelection(ulong handle, bool reconvert)
        {
            if (reconvert)
            {
                Reconversions++;
                ReconversionHandle = handle;
            }

            return CanReconvert;
        }

        /// <inheritdoc />
        public int ResetTextInput(ulong handle) => Record($"reset:{handle}");

        /// <inheritdoc />
        public int NextTextInputEvent(ulong handle, out NativeTextInputEvent input)
        {
            if (handle == Identity && Events.TryDequeue(out input))
            {
                return 1;
            }

            input = default;
            return 0;
        }

        /// <summary>Records a request.</summary>
        /// <param name="call">The request.</param>
        /// <returns>Zero, the success status.</returns>
        private int Record(string call)
        {
            Calls.Add(call);
            return 0;
        }
    }
}
