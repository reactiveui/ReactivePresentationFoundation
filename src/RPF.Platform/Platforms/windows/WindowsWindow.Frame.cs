// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs.
using System.Windows.Shell;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Answers the frame messages of a window that has a <see cref="WindowChrome"/>, as <c>WindowChromeWorker</c> of WPF does.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>The <c>WS_VISIBLE</c> style, which is removed while the system sets text or icon so that it does not redraw the caption.</summary>
    private const uint VisibleStyle = 0x10000000;

    /// <summary>The frame values of the chrome, or null for a window with the standard frame.</summary>
    private NativeWindowFrame? _customFrame;

    /// <summary>Whether the desktop composition is on and the chrome asks for glass.</summary>
    private bool _glassEnabled;

    /// <summary>Gets whether the window has a <see cref="WindowChrome"/>, whose frame the host draws instead of the system.</summary>
    internal bool HasCustomFrame => _customFrame is not null;

    /// <summary>Applies the frame values of the chrome of the window.</summary>
    /// <param name="frame">The frame values; null restores the standard frame.</param>
    internal void SetFrame(NativeWindowFrame? frame)
    {
        if (Equals(_customFrame, frame))
        {
            return;
        }

        var wasCustom = _customFrame is not null;
        _customFrame = frame;
        if (Handle == 0)
        {
            return;
        }

        if (frame is not null)
        {
            _systemMenu.Update(Handle, State());
            UpdateFrameState(force: true);
            return;
        }

        if (!wasCustom)
        {
            return;
        }

        RestoreStandardFrame();
    }

    /// <summary>Gets the sizing border that the window keeps on the flagged edges of its chrome.</summary>
    /// <returns>The border in device-independent units.</returns>
    internal Thickness NonClientFrameBorder()
    {
        var scale = Scale;
        var border = SizingBorder(scale);
        return new(border.Left / scale, border.Top / scale, border.Right / scale, border.Bottom / scale);
    }

    /// <summary>Tells whether the desktop composition is on.</summary>
    /// <returns>Whether it is on.</returns>
    private static bool IsCompositionEnabled()
    {
        int enabled;
        return UnsafeNativeMethods.DwmIsCompositionEnabled(&enabled) >= 0 && enabled != 0;
    }

    /// <summary>Reads the sizing border of a window for a scale.</summary>
    /// <param name="scale">The device pixels per device-independent unit.</param>
    /// <returns>The border in device pixels.</returns>
    private static DwmMargins SizingBorder(double scale)
    {
        var dpi = (uint)Math.Round(scale * Win32.DefaultDpi);
        return WindowsChromeFrame.Border(
            UnsafeNativeMethods.GetSystemMetricsForDpi(WindowsChromeFrame.MetricSizeFrameWidth, dpi),
            UnsafeNativeMethods.GetSystemMetricsForDpi(WindowsChromeFrame.MetricSizeFrameHeight, dpi),
            UnsafeNativeMethods.GetSystemMetricsForDpi(WindowsChromeFrame.MetricPaddedBorder, dpi));
    }

    /// <summary>Handles one of the messages in <see cref="WindowsChromeFrame.IsFrameMessage"/> for a window with a chrome.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The message result.</returns>
    private nint FrameMessage(nint window, uint message, nuint wordParameter, nint longParameter) => message switch
    {
        WindowsChromeFrame.NonClientCalcSize => CalcSize(wordParameter, longParameter),
        WindowsChromeFrame.NonClientHitTest => HitTest(window, message, wordParameter, longParameter),
        WindowsChromeFrame.NonClientActivate => Default(window, message, wordParameter, -1),
        WindowsChromeFrame.CompositionChanged => CompositionChanged(window, message, wordParameter, longParameter),
        WindowsChromeFrame.WindowPositionChanged => WindowPositionChanged(window, message, wordParameter, longParameter),
        WindowsChromeFrame.SizeChanged => SizeChanged(window, message, wordParameter, longParameter),
        WindowsChromeFrame.NonClientRightButtonUp => NonClientRightButtonUp(window, message, wordParameter, longParameter),
        _ => SetWithoutRedraw(window, message, wordParameter, longParameter),
    };

    /// <summary>Makes the whole window the client area, except the flagged edges, so the system draws no caption or border.</summary>
    /// <param name="wordParameter">Nonzero when the message carries the rectangles of the window.</param>
    /// <param name="longParameter">A pointer to the rectangle that holds the proposed window rectangle and receives the client rectangle.</param>
    /// <returns>The result the documentation asks for.</returns>
    private nint CalcSize(nuint wordParameter, nint longParameter)
    {
        if (_customFrame is { NonClientFrameEdges: not NonClientFrameEdges.None } frame && longParameter != 0)
        {
            var rect = (NativeRect*)longParameter;
            *rect = WindowsChromeFrame.ClientRect(*rect, frame.NonClientFrameEdges, SizingBorder(Scale));
        }

        return WindowsChromeFrame.CalcSizeResult(wordParameter != 0);
    }

    /// <summary>Answers where a point belongs to: an element that opts out first, then the system caption buttons over glass, then the regions of the chrome.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The screen position of the pointer.</param>
    /// <returns>The hit test code.</returns>
    private nint HitTest(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        NativeRect bounds = default;
        if (_customFrame is not { } frame || UnsafeNativeMethods.GetWindowRect(Handle, &bounds) == 0)
        {
            return Default(window, message, wordParameter, longParameter);
        }

        var (x, y) = WindowsChromeFrame.ScreenPoint(longParameter);
        var scale = Scale;
        Point position = new((x - bounds.Left) / scale, (y - bounds.Top) / scale);
        var tester = frame.HitTester;
        if (tester.ElementDecides(position))
        {
            return WindowsChromeFrame.HitCode(tester.HitTest(position, out var chosen), chosen);
        }

        if (frame.UseAeroCaptionButtons && _glassEnabled)
        {
            nint answer;
            _ = UnsafeNativeMethods.DwmDefWindowProc(window, message, wordParameter, longParameter, &answer);
            if (answer != 0)
            {
                return answer;
            }
        }

        return WindowsChromeFrame.HitCode(tester.HitTest(position, out var direction), direction);
    }

    /// <summary>Applies a change of the desktop composition.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The default result.</returns>
    private nint CompositionChanged(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        UpdateFrameState(force: false);
        return Default(window, message, wordParameter, longParameter);
    }

    /// <summary>Lets the system set the text or the icon without drawing the caption, by hiding the window for the duration of the call.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The default result.</returns>
    private nint SetWithoutRedraw(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        var style = (uint)ReadStyle(StyleIndex);
        var visible = (style & VisibleStyle) != 0;
        if (visible)
        {
            WriteStyle(StyleIndex, style & ~VisibleStyle);
        }

        var result = Default(window, message, wordParameter, longParameter);
        if (visible)
        {
            WriteStyle(StyleIndex, (uint)ReadStyle(StyleIndex) | VisibleStyle);
        }

        return result;
    }

    /// <summary>Extends or withdraws the glass when the composition or the chrome changed, and asks the system to calculate the frame again.</summary>
    /// <param name="force">Whether to apply even when the composition did not change.</param>
    private void UpdateFrameState(bool force)
    {
        var composition = IsCompositionEnabled();
        if (!force && composition == _glassEnabled)
        {
            return;
        }

        _glassEnabled = composition && _customFrame is { } frame && frame.GlassFrameThickness != default;
        if (_glassEnabled)
        {
            ClearRoundingRegion();
            ExtendGlass(SizingBorder(Scale));
        }
        else
        {
            ApplyRoundingRegion(null);
        }

        RecalculateFrame();
    }

    /// <summary>Extends the glass frame into the client area.</summary>
    /// <param name="border">The thickness of the sizing border in device pixels.</param>
    private void ExtendGlass(DwmMargins border)
    {
        if (_customFrame is not { } frame)
        {
            return;
        }

        var scale = Scale;
        var margins = _backdrop == WindowBackdropKind.None
            ? WindowsChromeFrame.GlassMargins(frame.GlassFrameThickness, scale, scale, frame.NonClientFrameEdges, border)
            : DwmMargins.SheetOfGlass;
        _ = UnsafeNativeMethods.DwmExtendFrameIntoClientArea(Handle, &margins);
    }

    /// <summary>Withdraws the glass and lets the system draw the standard frame again.</summary>
    private void RestoreStandardFrame()
    {
        ClearRoundingRegion();
        if (_glassEnabled)
        {
            DwmMargins none = default;
            _ = UnsafeNativeMethods.DwmExtendFrameIntoClientArea(Handle, &none);
        }

        _glassEnabled = false;
        RecalculateFrame();
    }

    /// <summary>Asks the system to calculate the non-client area of the window again.</summary>
    private void RecalculateFrame() =>
        _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, 0, 0, 0, 0, Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoZOrder | Win32.SwpNoActivate | SwpFrameChanged);
}
