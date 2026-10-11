// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Tests;

/// <summary>Verifies native Windows desktop broadcasts refresh the managed palette.</summary>
[NotInParallel]
public sealed partial class WindowsSystemColorNotificationsTests
{
    /// <summary>The hidden window's client dimensions.</summary>
    private const uint WindowExtent = 40;

    /// <summary>Each native settings signal refreshes colors even when high contrast is unchanged.</summary>
    /// <param name="message">The Win32 broadcast identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Win32.WmSysColorChange)]
    [Arguments(Win32.WmSettingChange)]
    [Arguments(Win32.WmThemeChanged)]
    [Arguments(Win32.WmDwmColorizationColorChanged)]
    public async Task NativeSettingsSignalsRefreshThePalette(uint message)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires native Windows desktop messages.");
            return;
        }

        var actual = ObserveNativeNotification(message);
        await Assert.That(actual).IsEqualTo(Colors.Blue);
    }

    /// <summary>Creates, signals and closes the HWND on the same thread.</summary>
    /// <param name="message">The Win32 broadcast identifier.</param>
    /// <returns>The captured window color after dispatching the native signal.</returns>
    private static Color ObserveNativeNotification(uint message)
    {
        var previous = PresentationRuntime.SystemColorSource;
        try
        {
            var source = new PaletteSource { Window = Colors.Red };
            PresentationRuntime.SystemColorSource = source;
            using var backend = new WindowsNativeWindowBackend();
            var identity = backend.CreateHidden("palette notification"u8, WindowExtent, WindowExtent);
            var window = backend.GetWindowHandle(identity);
            source.Window = Colors.Blue;
            _ = NativeMethods.SendMessage(window, message, 0, 0);
            return SystemColors.WindowColor;
        }
        finally
        {
            PresentationRuntime.SystemColorSource = previous;
        }
    }

    /// <summary>Provides native message dispatch for the test window.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Synchronously delivers a window message.</summary>
        /// <param name="window">The receiving HWND.</param>
        /// <param name="message">The message identifier.</param>
        /// <param name="wordParameter">The first native argument.</param>
        /// <param name="longParameter">The second native argument.</param>
        /// <returns>The native message result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        internal static partial nint SendMessage(nint window, uint message, nuint wordParameter, nint longParameter);
    }

    /// <summary>A mutable palette independent of actual OS settings.</summary>
    private sealed class PaletteSource : ISystemColorSource
    {
        /// <summary>Gets or sets the desktop window color.</summary>
        public Color Window { get; set; }

        /// <inheritdoc/>
        public bool TryGetColor(string name, out Color color)
        {
            color = Window;
            return name == nameof(SystemColors.WindowColor);
        }
    }
}
