// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Platform.Tests;

/// <summary>Checks text input forwarded from an owner to a modal-suppressed popup.</summary>
[NotInParallel]
public sealed class PopupModalTextInputTests
{
    /// <summary>The test surface extent.</summary>
    private const uint Extent = 40;

    /// <summary>A suppressed focused popup must not let an owner notification change the input method state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuppressedPopupDiscardsOwnerModeChange()
    {
        var result = await ObserveModeChange();
        await Assert.That(result.FocusedPopup).IsTrue();
        await Assert.That(result.Suppressed).IsTrue();
        await Assert.That(result.State).IsEqualTo(InputMethodState.Off);
        await Assert.That(result.Events).IsEqualTo(0);
        await Assert.That(result.StateAfterRelease).IsEqualTo(InputMethodState.On);
    }

    /// <summary>Runs the popup and hosts on their own dispatcher thread.</summary>
    /// <returns>The captured admission state.</returns>
    private static Task<(bool FocusedPopup, bool Suppressed, InputMethodState State, int Events, InputMethodState StateAfterRelease)> ObserveModeChange()
    {
        var completion = new TaskCompletionSource<(bool, bool, InputMethodState, int, InputMethodState)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previousFactory = PresentationRuntime.HostFactory;
            var previousMeasurer = TextServices.Measurer;
            var method = InputMethod.Current;
            var previousState = method.ImeState;
            (bool, bool, InputMethodState, int, InputMethodState) result = default;
            try
            {
                var backend = new Backend();
                PresentationRuntime.HostFactory = new HostFactory(backend);
                TextServices.Measurer = new TestTextMeasurer();
                result = ObserveWindows(backend, method);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
            finally
            {
                _ = Keyboard.Focus(null);
                method.ImeState = previousState;
                PresentationRuntime.HostFactory = previousFactory;
                TextServices.Measurer = previousMeasurer;
            }

            _ = completion.TrySetResult(result);
        });
        thread.Start();
        return completion.Task;
    }

    /// <summary>Observes notifications while a popup is suppressed and after release.</summary>
    /// <param name="backend">The fake input backend.</param>
    /// <param name="method">The dispatcher input method.</param>
    /// <returns>The captured admission state.</returns>
    private static (bool FocusedPopup, bool Suppressed, InputMethodState State, int Events, InputMethodState StateAfterRelease) ObserveWindows(Backend backend, InputMethod method)
    {
        var target = new TextBox { Width = Extent, Height = Extent };
        var owner = new Window { Content = target, Width = Extent, Height = Extent };
        var editor = new TextBox { Width = Extent, Height = Extent };
        var popup = new Popup { PlacementTarget = target, Child = editor };
        InputMethodStateChangedEventHandler? handler = null;
        try
        {
            owner.Show();
            popup.IsOpen = true;
            var popupWindow = owner.OwnedWindows[0];
            var popupHost = (PlatformWpfWindow)popupWindow.NativeHost!;
            var ownerHost = (PlatformWpfWindow)owner.NativeHost!;
            _ = Keyboard.Focus(editor);
            using var lease = ((IDialogInputModalHost)popupHost).EnterDialogInputModal();
            var focusedPopup = ReferenceEquals(PlatformWpfWindow.ResolveKeyboardRecipient(owner), popupWindow);
            var suppressed = popupHost.IsDialogInputSuppressed;
            method.ImeState = InputMethodState.Off;
            var events = 0;
            handler = (_, _) => events++;
            method.StateChanged += handler;
            backend.Events.Enqueue(NativeTextInputEvent.ModeChanged(1, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));
            ownerHost.Pump();
            var state = method.ImeState;
            var eventCount = events;
            lease?.Dispose();
            method.ImeState = InputMethodState.Off;
            backend.Events.Enqueue(NativeTextInputEvent.ModeChanged(1, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));
            ownerHost.Pump();
            return (focusedPopup, suppressed, state, eventCount, method.ImeState);
        }
        finally
        {
            if (handler is not null)
            {
                method.StateChanged -= handler;
            }

            popup.IsOpen = false;
            owner.Close();
        }
    }

    /// <summary>Creates platform hosts over the fake backend.</summary>
    /// <param name="backend">The fake backend shared by the hosts.</param>
    private sealed class HostFactory(Backend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }

    /// <summary>Provides deterministic text measurements.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc />
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Supplies native surface, text input, and modal capabilities without desktop windows.</summary>
    private sealed class Backend : InertWindowBackend, INativeWindowBackend, INativeTextInputBackend, IInputSuppressionBackend, IDialogModalBackend
    {
        /// <summary>The backend capability for owner-relative popup coordinates.</summary>
        private const int OwnerRelativePopups = 2;

        /// <summary>The last allocated fake native handle.</summary>
        private ulong _nextHandle;

        /// <summary>Gets pending input method notifications.</summary>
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
