// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace DesktopParity;

/// <summary>Desktop ink rendering and high-contrast palette checks.</summary>
public sealed partial class DesktopParityTests
{
    /// <summary>The flag indicating that high contrast is enabled.</summary>
    private const int HighContrastOn = 1;

    /// <summary>The stroke's height and center row in the captured bitmap.</summary>
    private const int StrokeRow = 20;

    /// <summary>The highlighter's center row in the captured bitmap.</summary>
    private const int HighlighterRow = 40;

    /// <summary>A column inside both horizontal strokes.</summary>
    private const int SampleColumn = 50;

    /// <summary>Check a stroke against the active system palette.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Ink()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("RPF_SWITCH_CONTRAST"), "1", StringComparison.Ordinal))
        {
            Skip.Test("Requires permission to temporarily switch the desktop palette.");
        }

        const int StrokeWidth = 6;
        const int HighlighterWidth = 8;
        var ink = new InkPresenter();
        ink.Strokes.Add(CreateStroke(StrokeRow, StrokeWidth, Colors.Red, false));
        ink.Strokes.Add(CreateStroke(HighlighterRow, HighlighterWidth, Colors.Yellow, true));
        var result = Show(ink, window => SwitchPalette(ink, window));
        await Assert.That(result.before).IsEqualTo(0xffff0000U);
        await Assert.That(result.active).IsTrue();
        await Assert.That(result.during).IsEqualTo(result.expected);
        await Assert.That(result.hidden).IsTrue();
        await Assert.That(result.after).IsEqualTo(result.before);
    }

    /// <summary>Create a horizontal stroke across the capture area.</summary>
    /// <param name="row">The y-coordinate of the stroke.</param>
    /// <param name="width">The pen width and height.</param>
    /// <param name="color">The stroke color.</param>
    /// <param name="highlighter">Whether the stroke is a highlighter.</param>
    /// <returns>The stroke to render.</returns>
    private static Stroke CreateStroke(int row, int width, Color color, bool highlighter)
    {
        const int Left = 10;
        const int Right = 90;
        StylusPoint[] points = [new(Left, row), new(Right, row)];
        return new(new StylusPointCollection(points))
        {
            DrawingAttributes = new() { Color = color, IsHighlighter = highlighter, Width = width, Height = width },
        };
    }

    /// <summary>Sample the strokes before, during, and after the palette change.</summary>
    /// <param name="ink">The strokes being rendered.</param>
    /// <param name="window">The fixture window receiving setting changes.</param>
    /// <returns>The sampled colors and whether high contrast hid the highlighter.</returns>
    private static unsafe (uint before, bool active, uint during, uint expected, bool hidden, uint after) SwitchPalette(InkPresenter ink, Window window)
    {
        const int StrokePixel = (StrokeRow * CaptureWidth) + SampleColumn;
        const int HighlighterPixel = (HighlighterRow * CaptureWidth) + SampleColumn;
        var original = ReadContrast();
        if ((original.Flags & HighContrastOn) != 0)
        {
            Skip.Test("The desktop already has high contrast enabled.");
        }

        var originalScheme = Marshal.PtrToStringUni(original.Scheme);
        var before = Capture(ink);
        var changed = new Contrast { Size = original.Size, Flags = original.Flags | HighContrastOn };
        uint[] during;
        bool active;
        uint expected;
        try
        {
            SetContrast(changed, window);
            active = SystemParameters.HighContrast;
            expected = HighlightColor();
            during = Capture(ink);
        }
        finally
        {
            fixed (char* scheme = originalScheme)
            {
                original.Scheme = (nint)scheme;
                SetContrast(original, window);
            }
        }

        return (before[StrokePixel], active, during[StrokePixel], expected,
            before[HighlighterPixel] != 0 && during[HighlighterPixel] == 0, Capture(ink)[StrokePixel]);
    }

    /// <summary>Read the current Windows high-contrast settings.</summary>
    /// <returns>The settings reported by Windows.</returns>
    private static Contrast ReadContrast()
    {
        const int GetHighContrast = 0x42;
        var value = new Contrast { Size = Marshal.SizeOf<Contrast>() };
        if (NativeMethods.SystemParametersInfoW(GetHighContrast, value.Size, ref value, 0) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        return value;
    }

    /// <summary>Apply the requested contrast settings and let the window process the change.</summary>
    /// <param name="value">The settings to apply.</param>
    /// <param name="window">The window receiving the setting change.</param>
    private static void SetContrast(Contrast value, Window window)
    {
        const int SetHighContrast = 0x43;
        const int BroadcastChange = 2;
        const int PumpCount = 24;
        const int PumpDelayMilliseconds = 50;
        if (NativeMethods.SystemParametersInfoW(SetHighContrast, value.Size, ref value, BroadcastChange) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        using var pause = new ManualResetEventSlim(false);
        for (var i = 0; i < PumpCount; i++)
        {
            Pump(window.Dispatcher);
#if !WINDOWS
            ((PlatformWpfWindow)window.NativeHost!).Pump();
#endif
            _ = pause.Wait(PumpDelayMilliseconds);
        }

        if ((ReadContrast().Flags & HighContrastOn) != (value.Flags & HighContrastOn))
        {
            throw new InvalidOperationException("The desktop did not apply the requested contrast setting.");
        }
    }

    /// <summary>Pack the current system window text color into a pixel.</summary>
    /// <returns>The opaque system color.</returns>
    private static uint HighlightColor()
    {
        var color = SystemColors.WindowTextColor;
        return 0xff000000U | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
    }

    /// <summary>The native HIGHCONTRASTW structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Contrast
    {
        /// <summary>Gets or sets the structure size in bytes.</summary>
        internal int Size { get; set; }

        /// <summary>Gets or sets the high-contrast flags.</summary>
        internal int Flags { get; set; }

        /// <summary>Gets or sets the pointer to the scheme name.</summary>
        internal nint Scheme { get; set; }
    }
}
