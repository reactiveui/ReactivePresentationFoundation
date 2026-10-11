// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using BenchmarkDotNet.Attributes;
using RPF.Platform.Tests;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures native mode notifications forwarded from an owner to a focused popup.</summary>
public class ModalTextInputBenchmarks
{
    /// <summary>The surface extent.</summary>
    private const uint Extent = 40;

    /// <summary>The shared fake input backend.</summary>
    private Backend _backend = null!;

    /// <summary>The source window.</summary>
    private Window _owner = null!;

    /// <summary>The focused popup.</summary>
    private Popup _popup = null!;

    /// <summary>The host whose pump receives native input.</summary>
    private PlatformWpfWindow _ownerHost = null!;

    /// <summary>The dispatcher input method.</summary>
    private InputMethod _method = null!;

    /// <summary>The input method state before setup.</summary>
    private InputMethodState _previousState;

    /// <summary>The host factory before setup.</summary>
    private IPresentationHostFactory? _previousFactory;

    /// <summary>The text measurer before setup.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The popup input suppression lease.</summary>
    private IDisposable? _lease;

    /// <summary>Gets or sets whether the focused popup has a dialog input suppression lease.</summary>
    [Params(false, true)]
    public bool Suppressed { get; set; }

    /// <summary>Creates the windows and confirms that the owner routes to the focused popup.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previousFactory = PresentationRuntime.HostFactory;
        _previousMeasurer = TextServices.Measurer;
        _method = InputMethod.Current;
        _previousState = _method.ImeState;
        _backend = new();
        PresentationRuntime.HostFactory = new HostFactory(_backend);
        TextServices.Measurer = new TestTextMeasurer();
        try
        {
            SetupWindows();
        }
        catch
        {
            Cleanup();
            throw;
        }
    }

    /// <summary>Queues and pumps one owner notification, including the state reset.</summary>
    [Benchmark]
    public void PumpModeChange()
    {
        _method.ImeState = InputMethodState.Off;
        _backend.Events.Enqueue(NativeTextInputEvent.ModeChanged(1, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));
        _ownerHost.Pump();
    }

    /// <summary>Restores focus, input state, and process-global services.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        try
        {
            _lease?.Dispose();
            if (_popup is not null)
            {
                _popup.IsOpen = false;
            }

            _owner?.Close();
            _ = Keyboard.Focus(null);
            _method.ImeState = _previousState;
        }
        finally
        {
            PresentationRuntime.HostFactory = _previousFactory;
            TextServices.Measurer = _previousMeasurer;
        }
    }

    /// <summary>Creates the owner and popup and checks the real routing path.</summary>
    private void SetupWindows()
    {
        var target = new TextBox { Width = Extent, Height = Extent };
        _owner = new Window { Content = target, Width = Extent, Height = Extent };
        TextBox editor = new() { Width = Extent, Height = Extent };
        _popup = new Popup { PlacementTarget = target, Child = editor };
        _owner.Show();
        _popup.IsOpen = true;
        var popupWindow = _owner.OwnedWindows[0];
        var popupHost = (PlatformWpfWindow)popupWindow.NativeHost!;
        _ownerHost = (PlatformWpfWindow)_owner.NativeHost!;
        _ = Keyboard.Focus(editor);
        if (!ReferenceEquals(PlatformWpfWindow.ResolveKeyboardRecipient(_owner), popupWindow))
        {
            throw new InvalidOperationException("The popup is not the keyboard recipient.");
        }

        // Confirm the notification is consumed and reaches the input method before suppression.
        _method.ImeState = InputMethodState.Off;
        _backend.Events.Enqueue(NativeTextInputEvent.ModeChanged(1, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));
        _ownerHost.Pump();
        if (_method.ImeState != InputMethodState.On || _backend.Events.Count != 0)
        {
            throw new InvalidOperationException("The owner did not route the mode notification.");
        }

        if (Suppressed)
        {
            _lease = ((IDialogInputModalHost)popupHost).EnterDialogInputModal();
            if (!popupHost.IsDialogInputSuppressed)
            {
                throw new InvalidOperationException("The popup was not suppressed.");
            }
        }
    }

    /// <summary>Creates hosts over the fake backend.</summary>
    /// <param name="backend">The fake backend.</param>
    private sealed class HostFactory(Backend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }

    /// <summary>Provides deterministic text sizes.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc />
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Supplies a fake native surface and input queue.</summary>
    private sealed class Backend : InertWindowBackend, INativeWindowBackend, INativeTextInputBackend, IInputSuppressionBackend, IDialogModalBackend
    {
        /// <summary>The owner-relative popup capability.</summary>
        private const int OwnerRelativePopups = 2;

        /// <summary>The next fake handle.</summary>
        private ulong _nextHandle;

        /// <summary>Gets pending input notifications.</summary>
        public Queue<NativeTextInputEvent> Events { get; } = new();

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => ++_nextHandle;

        /// <inheritdoc />
        public new int SupportsPopup(ulong owner) => OwnerRelativePopups;

        /// <inheritdoc />
        public new int CreatePopup(ulong owner, ReadOnlySpan<byte> title, uint version, uint size, NativePopupConfiguration configuration, out ulong handle)
        {
            handle = ++_nextHandle;
            return 0;
        }

        /// <inheritdoc />
        public new int ConfigurePopup(ulong handle, uint version, uint size, NativePopupConfiguration configuration) => 0;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public override int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public void SetInputSuppressed(ulong handle, bool suppressed) { }

        /// <inheritdoc />
        public IDisposable? EnterDialogModal(ulong handle) => null;

        /// <inheritdoc />
        public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose) => 0;

        /// <inheritdoc />
        public int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height) => 0;

        /// <inheritdoc />
        public int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor) => 0;

        /// <inheritdoc />
        public int ResetTextInput(ulong handle) => 0;

        /// <inheritdoc />
        public int NextTextInputEvent(ulong handle, out NativeTextInputEvent input) => Events.TryDequeue(out input) ? 1 : 0;
    }
}
