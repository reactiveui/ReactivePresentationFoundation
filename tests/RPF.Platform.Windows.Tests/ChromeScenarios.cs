// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Shell;

namespace RPF.Platform.Windows.Tests;

/// <summary>Hit tests and measures real windows that use a window chrome.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
[SupportedOSPlatform("windows")]
internal static partial class ChromeScenarios
{
    /// <summary>The message <c>WM_NCHITTEST</c>.</summary>
    private const int HitTestMessage = 0x0084;

    /// <summary>The position of the test window.</summary>
    private const int Position = 150;

    /// <summary>The size of the test window.</summary>
    private const int Extent = 400;

    /// <summary>The height of the caption of the chrome.</summary>
    private const double CaptionHeight = 30;

    /// <summary>The thickness of the resize border of the chrome.</summary>
    private const double ResizeThickness = 8;

    /// <summary>The middle of the test window.</summary>
    private const int Middle = Extent / 2;

    /// <summary>The distance of the outside probe from the window.</summary>
    private const int Outside = 40;

    /// <summary>The distance of the probes from the edges.</summary>
    private const int Inset = 3;

    /// <summary>The distance of the caption probe from the top.</summary>
    private const int CaptionProbe = 20;

    /// <summary>The thickness of the glass frame of the second chrome.</summary>
    private const double GlassThickness = 12;

    /// <summary>Runs the scenarios.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        var content = new Grid { Background = System.Windows.Media.Brushes.White };
        var window = new Window { Left = Position, Top = Position, Width = Extent, Height = Extent, ShowInTaskbar = false, Content = content };
        WindowChrome chrome = new()
        {
            CaptionHeight = CaptionHeight,
            ResizeBorderThickness = new(ResizeThickness),
            GlassFrameThickness = default,
            CornerRadius = default,
            UseAeroCaptionButtons = false,
        };
        WindowChrome.SetWindowChrome(window, chrome);
        window.Show();
        window.UpdateLayout();
        var handle = new WindowInteropHelper(window).Handle;
        lines.Add($"outer: {Rectangle(handle, false)}");
        lines.Add($"client: {Rectangle(handle, true)}");
        lines.Add($"content: {Format(content.ActualWidth)}x{Format(content.ActualHeight)}");
        foreach (var (name, x, y) in Probes())
        {
            lines.Add($"hit {name}: {HitTest(handle, Position + x, Position + y)}");
        }

        lines.Add($"hit outside: {HitTest(handle, Position - Outside, Position - Outside)}");
        chrome.GlassFrameThickness = new(GlassThickness);
        window.UpdateLayout();
        lines.Add($"glass client: {Rectangle(handle, true)}");
        lines.Add($"glass hit caption: {HitTest(handle, Position + Middle, Position + CaptionProbe)}");
        chrome.CaptionHeight = 0;
        lines.Add($"no caption hit: {HitTest(handle, Position + Middle, Position + CaptionProbe)}");
        WindowChrome.SetIsHitTestVisibleInChrome(content, true);
        lines.Add($"hit test visible: {WindowChrome.GetIsHitTestVisibleInChrome(content)}");
        window.Close();
        return lines;
    }

    /// <summary>Gives the places at which the window is hit tested.</summary>
    /// <returns>The names and the offsets from the top left corner of the window.</returns>
    private static (string Name, int X, int Y)[] Probes() =>
    [
        ("top left", Inset, Inset),
        ("top", Middle, Inset),
        ("top right", Extent - Inset, Inset),
        ("left", Inset, Middle),
        ("right", Extent - Inset, Middle),
        ("bottom left", Inset, Extent - Inset),
        ("bottom", Middle, Extent - Inset),
        ("bottom right", Extent - Inset, Extent - Inset),
        ("caption", Middle, CaptionProbe),
        ("client", Middle, Middle),
    ];

    /// <summary>Sends <c>WM_NCHITTEST</c> to a window.</summary>
    /// <param name="handle">The window.</param>
    /// <param name="x">The x coordinate on the screen.</param>
    /// <param name="y">The y coordinate on the screen.</param>
    /// <returns>The hit test code.</returns>
    private static nint HitTest(nint handle, int x, int y) =>
        NativeMethods.SendMessage(handle, HitTestMessage, 0, (nint)((x & 0xFFFF) | (y << 16)));

    /// <summary>Reads the outer or the client rectangle of a window.</summary>
    /// <param name="handle">The window.</param>
    /// <param name="client">Whether to read the client rectangle.</param>
    /// <returns>The size of the rectangle.</returns>
    private static string Rectangle(nint handle, bool client)
    {
        var read = client ? NativeMethods.GetClientRect(handle, out var rect) : NativeMethods.GetWindowRect(handle, out rect);
        return read ? $"{(rect.Right - rect.Left).ToString(CultureInfo.InvariantCulture)}x{(rect.Bottom - rect.Top).ToString(CultureInfo.InvariantCulture)}" : "none";
    }

    /// <summary>Formats a size.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string Format(double value) => Math.Round(value).ToString(CultureInfo.InvariantCulture);

    /// <summary>The rectangle of a window.</summary>
    /// <param name="Left">The left edge.</param>
    /// <param name="Top">The top edge.</param>
    /// <param name="Right">The right edge.</param>
    /// <param name="Bottom">The bottom edge.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Rect32(int Left, int Top, int Right, int Bottom);

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sends a message to a window and waits for the result.</summary>
        /// <param name="window">The window.</param>
        /// <param name="message">The message.</param>
        /// <param name="wide">The first parameter.</param>
        /// <param name="narrow">The second parameter.</param>
        /// <returns>The result.</returns>
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SendMessage(nint window, int message, nint wide, nint narrow);

        /// <summary>Gets the outer rectangle of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="rectangle">Receives the rectangle.</param>
        /// <returns>True when it succeeded.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetWindowRect(nint window, out Rect32 rectangle);

        /// <summary>Gets the client rectangle of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="rectangle">Receives the rectangle.</param>
        /// <returns>True when it succeeded.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetClientRect(nint window, out Rect32 rectangle);
    }
}
