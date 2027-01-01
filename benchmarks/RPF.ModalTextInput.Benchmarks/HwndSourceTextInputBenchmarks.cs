// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using BenchmarkDotNet.Attributes;
using RPF.Platform.Tests;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures the pump of the native window of an <see cref="HwndSource"/> whose content is a focused text box, with and without input method notifications.</summary>
public class HwndSourceTextInputBenchmarks : IDisposable
{
    /// <summary>The size of the window in device pixels.</summary>
    private const int Extent = 64;

    /// <summary>The fake platform.</summary>
    private Backend _backend = null!;

    /// <summary>The source.</summary>
    private HwndSource _source = null!;

    /// <summary>The factory to restore after the benchmark.</summary>
    private IHwndSourceWindowFactory? _previousFactory;

    /// <summary>The text measurer to restore after the benchmark.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Gets or sets the number of input method notifications per pump: none, or a preedit and the empty preedit that cancels it.</summary>
    [Params(0, 2)]
    public int Notifications { get; set; }

    /// <summary>Gets the editor shown by the benchmark source.</summary>
    internal TextBox Editor => (TextBox)_source.RootVisual!;

    /// <summary>Creates the source, focuses its text box and pumps until the first frame is drawn.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previousFactory = HwndSourceRuntime.WindowFactory;
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
        _backend = new();
        HwndSourceRuntime.WindowFactory = new PlatformHwndSourceWindowFactory(_backend, _backend);
        var box = new TextBox { Width = Extent, Height = Extent };
        _source = new(new HwndSourceParameters("benchmark", Extent, Extent)) { RootVisual = box };
        box.UpdateLayout();
        _ = Keyboard.Focus(box);
        for (var i = 0; i < Extent; i++)
        {
            Pump();
        }
    }

    /// <summary>Pumps the windows of the sources once.</summary>
    [Benchmark]
    public void Pump()
    {
        _backend.Script(Notifications);
        HwndSourceRuntime.PumpWindows();
    }

    /// <summary>Disposes the source and restores the services.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the benchmark resources.</summary>
    /// <param name="disposing">Whether managed resources should be released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _ = Keyboard.Focus(null);
        _source.Dispose();
        HwndSourceRuntime.WindowFactory = _previousFactory;
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>Provides deterministic text measurements.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc />
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>A platform with one source window whose input method plays a fixed script of notifications on each pump.</summary>
    private sealed class Backend : InertWindowBackend, INativeHwndSourceBackend, INativeTextInputBackend
    {
        /// <summary>The identity of the source window.</summary>
        private const ulong Identity = 3;

        /// <summary>The preedit notification of the script.</summary>
        private static readonly NativeTextInputEvent PreeditEvent = NativeTextInputEvent.Preedit("ni");

        /// <summary>The notification that cancels the preedit.</summary>
        private static readonly NativeTextInputEvent CancelEvent = NativeTextInputEvent.Preedit(string.Empty);

        /// <summary>The number of notifications of the script that were not read yet.</summary>
        private int _pending;

        /// <summary>The number of notifications of the script.</summary>
        private int _count;

        /// <inheritdoc />
        public bool SupportsWindowMessages => false;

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
        public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose) => 0;

        /// <inheritdoc />
        public int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height) => 0;

        /// <inheritdoc />
        public int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor) => 0;

        /// <inheritdoc />
        public bool ReconvertSelection(ulong handle, bool reconvert) => handle == Identity;

        /// <inheritdoc />
        public int ResetTextInput(ulong handle) => 0;

        /// <inheritdoc />
        public int NextTextInputEvent(ulong handle, out NativeTextInputEvent input)
        {
            if (_pending == 0)
            {
                input = default;
                return 0;
            }

            input = _pending == _count ? PreeditEvent : CancelEvent;
            _pending--;
            return 1;
        }

        /// <summary>Starts the script of the next pump.</summary>
        /// <param name="count">The number of notifications.</param>
        internal void Script(int count)
        {
            _count = count;
            _pending = count;
        }
    }
}
