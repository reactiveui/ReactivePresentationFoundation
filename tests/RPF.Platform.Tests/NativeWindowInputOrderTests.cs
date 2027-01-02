// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Presentation;

namespace RPF.Platform.Tests;

/// <summary>Verifies that the native window pump preserves keyboard and pointer message order.</summary>
[NotInParallel]
public sealed partial class NativeWindowInputOrderTests
{
    /// <summary>The Win32 left-button-down message.</summary>
    private const uint LeftButtonDown = 0x0201;

    /// <summary>The Win32 left-button-up message.</summary>
    private const uint LeftButtonUp = 0x0202;

    /// <summary>The Win32 character-input message.</summary>
    private const uint Character = 0x0102;

    /// <summary>The Win32 physical-key-down message.</summary>
    private const uint KeyDown = 0x0100;

    /// <summary>The Win32 physical-key-up message.</summary>
    private const uint KeyUp = 0x0101;

    /// <summary>The Win32 activation-change message.</summary>
    private const int ActivationChanged = 0x0006;

    /// <summary>The Win32 virtual-key identity for Home.</summary>
    private const uint VirtualKeyHome = 0x24;

    /// <summary>A Home scan code whose extended-key bit was omitted by an input injector.</summary>
    private const int HomeScanCodeWithoutExtendedBit = 0x00470001;

    /// <summary>The released-key state combined with the same incomplete scan code.</summary>
    private const uint ReleasedHomeScanCodeWithoutExtendedBit = 0xC0470001;

    /// <summary>The left-button state included with a down message.</summary>
    private const int LeftButtonState = 0x0001;

    /// <summary>The test click position inside the text box.</summary>
    private const int ClickCoordinate = 20;

    /// <summary>The expected committed character.</summary>
    private const string ExpectedText = "x";

    /// <summary>The requested host client width.</summary>
    private const int HostWidth = 160;

    /// <summary>The requested host client height.</summary>
    private const int HostHeight = 80;

    /// <summary>The text box width.</summary>
    private const int EditorWidth = 120;

    /// <summary>The text box height.</summary>
    private const int EditorHeight = 40;

    /// <summary>A click followed by text in one pump focuses the editor before inserting text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpClickBeforeCharacterFocusesAndInsertsText()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Native window message ordering is exercised through the Win32 host.");
            return;
        }

        var result = PumpInputSequence(pointerBeforeText: true);
        await Assert.That(result.WindowFound).IsTrue();
        await Assert.That(result.WindowBelongsToCurrentProcess).IsTrue();
        await Assert.That(result.MessagesPosted).IsTrue();
        await Assert.That(result.EditorFocused).IsTrue();
        await Assert.That(result.Text).IsEqualTo(ExpectedText);
    }

    /// <summary>Text queued before a click in one pump is ignored before the editor receives focus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpCharacterBeforeClickDoesNotInsertText()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Native window message ordering is exercised through the Win32 host.");
            return;
        }

        var result = PumpInputSequence(pointerBeforeText: false);
        await Assert.That(result.WindowFound).IsTrue();
        await Assert.That(result.WindowBelongsToCurrentProcess).IsTrue();
        await Assert.That(result.MessagesPosted).IsTrue();
        await Assert.That(result.EditorFocused).IsTrue();
        await Assert.That(result.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Restores the extended bit for injected navigation keys that already contain a base scan code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpHomeWithoutExtendedBitRoutesCanonicalNavigationKey()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Win32 key-message normalization is exercised through the Windows host.");
            return;
        }

        var title = $"RPF extended-key {Guid.NewGuid():N}";
        var combo = new ComboBox();
        _ = combo.Items.Add("first");
        _ = combo.Items.Add("second");
        combo.SelectedIndex = 1;
        var observed = Key.None;
        combo.KeyUp += (_, args) => observed = args.Key;
        var window = new Window { Title = title, Width = HostWidth, Height = HostHeight, Content = combo, Visibility = Visibility.Visible };
        var host = new PlatformWpfWindow(window, new RPF.Platform.Windows.WindowsNativeWindowBackend());
        var previousMeasurer = System.Windows.Media.TextServices.Measurer;
        try
        {
            System.Windows.Media.TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();

            // Another process can take the foreground between showing and pumping, which clears focus before the queued key is routed.
            ((IHwndMessageHookWindowHost)host).SetMessageHook(IgnoreActivationChanges);
            host.Show();
            _ = combo.Focus();
            var nativeWindow = NativeWindowMethods.FindWindow(null, title);
            var downPosted = NativeWindowMethods.PostMessage(nativeWindow, KeyDown, VirtualKeyHome, HomeScanCodeWithoutExtendedBit);
            var upParameter = unchecked((nint)(int)ReleasedHomeScanCodeWithoutExtendedBit);
            var upPosted = NativeWindowMethods.PostMessage(nativeWindow, KeyUp, VirtualKeyHome, upParameter);
            host.Pump();
            await Assert.That(nativeWindow).IsNotEqualTo(nint.Zero);
            await Assert.That(downPosted).IsTrue();
            await Assert.That(upPosted).IsTrue();
            await Assert.That(observed).IsEqualTo(Key.Home);
            await Assert.That(combo.SelectedIndex).IsEqualTo(0);
        }
        finally
        {
            host.Dispose();
            System.Windows.Media.TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Keeps the activation state of the desktop session away from the host; every other message reaches it unchanged.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="message">The message identifier.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="handled">Whether the host must not see the message.</param>
    /// <returns>Zero, the result for a processed activation message.</returns>
    private static nint IgnoreActivationChanges(nint window, int message, nint wordParameter, nint longParameter, ref bool handled)
    {
        handled = message == ActivationChanged;
        return 0;
    }

    /// <summary>Posts an ordered Win32 input sequence to a uniquely titled native window and pumps it once.</summary>
    /// <param name="pointerBeforeText">Whether the click precedes the character message.</param>
    /// <returns>The observed native-window input result.</returns>
    private static PumpResult PumpInputSequence(bool pointerBeforeText)
    {
        var title = $"RPF input-order {Guid.NewGuid():N}";
        var editor = new TextBox { Width = EditorWidth, Height = EditorHeight };
        var window = new Window { Title = title, Width = HostWidth, Height = HostHeight, Content = editor, Visibility = Visibility.Visible };
        var host = new PlatformWpfWindow(window, new RPF.Platform.Windows.WindowsNativeWindowBackend());
        var previousMeasurer = System.Windows.Media.TextServices.Measurer;
        try
        {
            System.Windows.Media.TextServices.Measurer = new RPF.Wpf.Skia.SkiaTextMeasurer();
            host.Show();
            var nativeWindow = NativeWindowMethods.FindWindow(null, title);
            var found = nativeWindow != nint.Zero;
            var belongsToCurrentProcess = found && NativeWindowMethods.GetWindowThreadProcessId(nativeWindow, out var processId) != 0 && processId == (uint)Environment.ProcessId;
            var messagesPosted = false;
            if (belongsToCurrentProcess)
            {
                var downPosted = false;
                var upPosted = false;
                var characterPosted = false;
                if (pointerBeforeText)
                {
                    downPosted = NativeWindowMethods.PostMessage(nativeWindow, LeftButtonDown, (nuint)LeftButtonState, ClickPosition());
                    upPosted = NativeWindowMethods.PostMessage(nativeWindow, LeftButtonUp, 0, ClickPosition());
                    characterPosted = NativeWindowMethods.PostMessage(nativeWindow, Character, (nuint)ExpectedText[0], 0);
                }
                else
                {
                    characterPosted = NativeWindowMethods.PostMessage(nativeWindow, Character, (nuint)ExpectedText[0], 0);
                    downPosted = NativeWindowMethods.PostMessage(nativeWindow, LeftButtonDown, (nuint)LeftButtonState, ClickPosition());
                    upPosted = NativeWindowMethods.PostMessage(nativeWindow, LeftButtonUp, 0, ClickPosition());
                }

                messagesPosted = downPosted && upPosted && characterPosted;
            }

            host.Pump();
            return new(found, belongsToCurrentProcess, messagesPosted, editor.IsKeyboardFocused, editor.Text);
        }
        finally
        {
            host.Dispose();
            System.Windows.Media.TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Packs the client-local click coordinates into a Win32 message parameter.</summary>
    /// <returns>The packed coordinate value.</returns>
    private static nint ClickPosition() => (nint)((ClickCoordinate & 0xFFFF) | (ClickCoordinate << 16));

    /// <summary>Stores the native window input observations.</summary>
    /// <param name="WindowFound">Whether the uniquely titled native window was found.</param>
    /// <param name="WindowBelongsToCurrentProcess">Whether the handle belongs to this test process.</param>
    /// <param name="MessagesPosted">Whether every requested input message was queued.</param>
    /// <param name="EditorFocused">Whether the pointer sequence focused the text box.</param>
    /// <param name="Text">The text inserted by the pump.</param>
    /// <returns>The captured result values.</returns>
    private readonly record struct PumpResult(bool WindowFound, bool WindowBelongsToCurrentProcess, bool MessagesPosted, bool EditorFocused, string Text);

    /// <summary>Provides the Win32 functions needed to post test input to the host window.</summary>
    private static partial class NativeWindowMethods
    {
        /// <summary>Finds a window by its exact title.</summary>
        /// <param name="className">An optional window class name.</param>
        /// <param name="windowName">The exact window title.</param>
        /// <returns>The native window handle or zero.</returns>
        [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint FindWindow(string? className, string windowName);

        /// <summary>Gets the process that owns a native window.</summary>
        /// <param name="window">The native window handle.</param>
        /// <param name="processId">The owning process identifier.</param>
        /// <returns>The owning thread identifier, or zero on failure.</returns>
        [LibraryImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetWindowThreadProcessId(nint window, out uint processId);

        /// <summary>Posts a message to a native window queue.</summary>
        /// <param name="window">The destination window.</param>
        /// <param name="message">The message identifier.</param>
        /// <param name="wParam">The first message value.</param>
        /// <param name="lParam">The second message value.</param>
        /// <returns>Whether the message was queued.</returns>
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, uint message, nuint wParam, nint lParam);
    }
}
