// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.Tracing;
using System.Runtime.CompilerServices;
using System.Windows.Controls.Primitives;
using BenchmarkDotNet.Attributes;
using RPF.Platform.Tests;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures native preedit routing through the window pump, including reentrant focus loss.</summary>
public class ImeFocusBenchmarks
{
    /// <summary>Number of independent editors used once per measured invocation.</summary>
    internal const int BatchSize = 16;

    /// <summary>Window dimensions for the benchmark.</summary>
    private const uint Extent = 40;

    /// <summary>The independent cases in the current batch.</summary>
    private readonly Case?[] _cases = new Case[BatchSize];

    /// <summary>The host factory to restore after the benchmark.</summary>
    private IPresentationHostFactory? _previousFactory;

    /// <summary>The text measurer to restore after the benchmark.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The number of measured batch invocations.</summary>
    private int _batchesPumped;

    /// <summary>Gets or sets whether to use a rich text editor.</summary>
    [Params(false, true)]
    public bool Rich { get; set; }

    /// <summary>Gets or sets the event in which focus is cleared, or none.</summary>
    [Params(FocusLoss.None, FocusLoss.Start, FocusLoss.Update, FocusLoss.Restore)]
    public FocusLoss Loss { get; set; }

    /// <summary>Installs services and verifies a complete batch before measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previousFactory = PresentationRuntime.HostFactory;
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
        try
        {
            SetupBatch();
            PumpPreedit();
            CleanupBatch();
        }
        catch
        {
            Cleanup();
            throw;
        }
    }

    /// <summary>Creates fresh hosts outside the measured operation.</summary>
    [IterationSetup]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void SetupBatch()
    {
        ImeTrace.Log.Phase("setup", true);
        _batchesPumped = 0;
        try
        {
            for (var i = 0; i < _cases.Length; i++)
            {
                var item = new Case(Rich, Loss);
                _cases[i] = item;
                PresentationRuntime.HostFactory = new HostFactory(item.Backend);
                item.Show();
            }

            _ = Keyboard.Focus(null);
        }
        finally
        {
            ImeTrace.Log.Phase("setup", false);
        }
    }

    /// <summary>Focuses each editor and pumps its preedit notifications exactly once.</summary>
    [Benchmark(OperationsPerInvoke = BatchSize)]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void PumpPreedit()
    {
        ImeTrace.Log.Phase("pump", true);
        try
        {
            for (var i = 0; i < _cases.Length; i++)
            {
                var item = _cases[i]!;
                _ = Keyboard.Focus(item.Editor);
                item.Backend.Events.Enqueue(NativeTextInputEvent.Preedit("n"));
                item.Host.Pump();
                if (Loss != FocusLoss.Start)
                {
                    item.Backend.Events.Enqueue(NativeTextInputEvent.Preedit("ni"));
                    item.Host.Pump();
                }

                if (Loss == FocusLoss.Restore)
                {
                    _ = Keyboard.Focus(null);
                }
            }

            _batchesPumped++;
        }
        finally
        {
            ImeTrace.Log.Phase("pump", false);
        }
    }

    /// <summary>Validates routing and retires all hosts outside the measured operation.</summary>
    [IterationCleanup]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void CleanupBatch()
    {
        ImeTrace.Log.Phase("cleanup", true);
        try
        {
            if (_batchesPumped != 1)
            {
                throw new InvalidOperationException($"Expected one invocation per batch, got {_batchesPumped}.");
            }

            for (var i = 0; i < _cases.Length; i++)
            {
                _cases[i]!.Validate();
            }

            var expectedFocus = Loss is FocusLoss.None or FocusLoss.Restore ? _cases[^1]!.Editor : null;
            if (!ReferenceEquals(Keyboard.FocusedElement, expectedFocus))
            {
                throw new InvalidOperationException("The batch ended with unexpected keyboard focus.");
            }
        }
        finally
        {
            ReleaseBatch();
            ImeTrace.Log.Phase("cleanup", false);
        }
    }

    /// <summary>Restores focus and process-global services.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        try
        {
            ReleaseBatch();
        }
        finally
        {
            PresentationRuntime.HostFactory = _previousFactory;
            TextServices.Measurer = _previousMeasurer;
        }
    }

    /// <summary>Closes the current batch and clears keyboard focus.</summary>
    private void ReleaseBatch()
    {
        _ = Keyboard.Focus(null);
        for (var i = 0; i < _cases.Length; i++)
        {
            _cases[i]?.Close();
            _cases[i] = null;
        }

        if (Keyboard.FocusedElement is not null)
        {
            throw new InvalidOperationException("Keyboard focus leaked after retiring the batch.");
        }
    }

    /// <summary>Owns an independent editor and window.</summary>
    private sealed class Case
    {
        /// <summary>The requested reentrant focus loss.</summary>
        private readonly FocusLoss _loss;

        /// <summary>The case window.</summary>
        private readonly Window _window;

        /// <summary>The number of start events.</summary>
        private int _starts;

        /// <summary>The number of update events.</summary>
        private int _updates;

        /// <summary>Whether a handler successfully cleared focus.</summary>
        private bool _lostFocusInHandler;

        /// <summary>Initializes a new instance of the <see cref="Case"/> class.</summary>
        /// <param name="rich">Whether to use a rich editor.</param>
        /// <param name="loss">The reentrant focus loss point.</param>
        public Case(bool rich, FocusLoss loss)
        {
            _loss = loss;
            Editor = rich ? new RichTextBox() : new TextBox();
            ((TextBoxBase)Editor).IsUndoEnabled = false;
            Editor.Width = Extent;
            Editor.Height = Extent;
            TextCompositionManager.AddPreviewTextInputStartHandler(Editor, OnStart);
            TextCompositionManager.AddPreviewTextInputUpdateHandler(Editor, OnUpdate);
            if (loss == FocusLoss.Restore)
            {
                Editor.AddHandler(UIElement.TextInputEvent, new TextCompositionEventHandler(OnComplete), true);
            }

            _window = new Window { Content = Editor, Width = Extent, Height = Extent };
        }

        /// <summary>Gets the case native backend.</summary>
        public Backend Backend { get; } = new();

        /// <summary>Gets the editor.</summary>
        public FrameworkElement Editor { get; }

        /// <summary>Gets the presentation host.</summary>
        public PlatformWpfWindow Host { get; private set; } = null!;

        /// <summary>Shows the case window.</summary>
        public void Show()
        {
            _window.Show();
            Host = (PlatformWpfWindow)_window.NativeHost!;
        }

        /// <summary>Checks the expected composition events.</summary>
        public void Validate()
        {
            if (_starts != 1 || _updates != (_loss == FocusLoss.Start ? 0 : 1)
                || _lostFocusInHandler != (_loss != FocusLoss.None) || Backend.Events.Count != 0)
            {
                throw new InvalidOperationException("The native preedit did not reach the expected composition handlers.");
            }
        }

        /// <summary>Detaches handlers and closes the window.</summary>
        public void Close()
        {
            TextCompositionManager.RemovePreviewTextInputStartHandler(Editor, OnStart);
            TextCompositionManager.RemovePreviewTextInputUpdateHandler(Editor, OnUpdate);
            if (_loss == FocusLoss.Restore)
            {
                Editor.RemoveHandler(UIElement.TextInputEvent, new TextCompositionEventHandler(OnComplete));
            }

            _window.Close();
        }

        /// <summary>Records composition start and optionally clears focus.</summary>
        /// <param name="sender">The event source.</param>
        /// <param name="e">The event arguments.</param>
        private void OnStart(object sender, TextCompositionEventArgs e)
        {
            _starts++;
            if (_loss == FocusLoss.Start)
            {
                _ = Keyboard.Focus(null);
                _lostFocusInHandler = !ReferenceEquals(Keyboard.FocusedElement, Editor);
            }
        }

        /// <summary>Records composition update and optionally clears focus.</summary>
        /// <param name="sender">The event source.</param>
        /// <param name="e">The event arguments.</param>
        private void OnUpdate(object sender, TextCompositionEventArgs e)
        {
            _updates++;
            if (_loss == FocusLoss.Update)
            {
                _ = Keyboard.Focus(null);
                _lostFocusInHandler = !ReferenceEquals(Keyboard.FocusedElement, Editor);
            }
        }

        /// <summary>Restores focus synchronously during completion.</summary>
        /// <param name="sender">The event source.</param>
        /// <param name="e">The event arguments.</param>
        private void OnComplete(object sender, TextCompositionEventArgs e)
        {
            _ = Keyboard.Focus(Editor);
            _lostFocusInHandler = ReferenceEquals(Keyboard.FocusedElement, Editor);
        }
    }

    /// <summary>Creates a host backed by the supplied backend.</summary>
    /// <param name="backend">The native backend.</param>
    private sealed class HostFactory(Backend backend) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }

    /// <summary>Provides deterministic text measurement.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Provides queued native input events.</summary>
    private sealed class Backend : InertWindowBackend, INativeWindowBackend, INativeTextInputBackend
    {
        /// <summary>Gets the queued native input events.</summary>
        public Queue<NativeTextInputEvent> Events { get; } = new();

        /// <inheritdoc/>
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

        /// <inheritdoc/>
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        public override int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc/>
        public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose) => 0;

        /// <inheritdoc/>
        public int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height) => 0;

        /// <inheritdoc/>
        public int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor) => 0;

        /// <inheritdoc/>
        public int ResetTextInput(ulong handle) => 0;

        /// <inheritdoc/>
        public int NextTextInputEvent(ulong handle, out NativeTextInputEvent input) => Events.TryDequeue(out input) ? 1 : 0;
    }

    /// <summary>Marks measured and unmeasured phases in EventPipe traces.</summary>
    [EventSource(Name = "RPF-ImeBenchmark")]
    private sealed class ImeTrace : EventSource
    {
        /// <summary>The shared phase event source.</summary>
        public static readonly ImeTrace Log = new();

        /// <summary>Writes a phase boundary when tracing is enabled.</summary>
        /// <param name="phase">The phase name.</param>
        /// <param name="starting">Whether the phase is starting.</param>
        [Event(1)]
        public void Phase(string phase, bool starting)
        {
            if (IsEnabled())
            {
                WriteEvent(1, phase, starting);
            }
        }
    }
}
