// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemParameters.cs.
using System.Buffers.Binary;
using System.Text;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Maps the metrics to the calls of Windows that answer them, and the answers to the values of WPF. It makes no call itself.</summary>
internal static partial class WindowsMetricMapping
{
    /// <summary>The number of device-independent units per inch.</summary>
    internal const int StandardDpi = 96;

    /// <summary>The size of a LOGFONTW structure.</summary>
    internal const int LogFontSize = 92;

    /// <summary>The size of a NONCLIENTMETRICSW structure that has the padded border.</summary>
    internal const int NonClientMetricsSize = 504;

    /// <summary>The largest weight of OpenType.</summary>
    private const int FontWeightLimit = 999;

    /// <summary>The size WPF uses when the resolution of the system is not known.</summary>
    private const double FallbackFontSize = 11;

    /// <summary>The value GetCaretBlinkTime returns when the caret does not blink.</summary>
    private const uint NoBlink = uint.MaxValue;

    /// <summary>The offset of lfWeight in a LOGFONTW.</summary>
    private const int WeightOffset = 16;

    /// <summary>The offset of lfItalic in a LOGFONTW.</summary>
    private const int ItalicOffset = 20;

    /// <summary>The offset of lfUnderline in a LOGFONTW.</summary>
    private const int UnderlineOffset = 21;

    /// <summary>The offset of lfStrikeOut in a LOGFONTW.</summary>
    private const int StrikeOutOffset = 22;

    /// <summary>The offset of lfFaceName in a LOGFONTW.</summary>
    private const int FaceNameOffset = 28;

    /// <summary>The number of UTF-16 characters of lfFaceName.</summary>
    private const int FaceNameLength = 32;

    /// <summary>The offset of lfCaptionFont in a NONCLIENTMETRICSW.</summary>
    private const int CaptionFontOffset = 24;

    /// <summary>The offset of lfSmCaptionFont in a NONCLIENTMETRICSW.</summary>
    private const int SmallCaptionFontOffset = 124;

    /// <summary>The offset of lfMenuFont in a NONCLIENTMETRICSW.</summary>
    private const int MenuFontOffset = 224;

    /// <summary>The offset of lfStatusFont in a NONCLIENTMETRICSW.</summary>
    private const int StatusFontOffset = 316;

    /// <summary>The offset of lfMessageFont in a NONCLIENTMETRICSW.</summary>
    private const int MessageFontOffset = 408;

    /// <summary>Gets the call that answers a metric.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="call">The call.</param>
    /// <returns>True when Windows has the metric; the work area, the double click time and the caret blink time are special calls the source makes itself.</returns>
    internal static bool TryGetCall(SystemMetric metric, out WindowsMetricCall call)
    {
        call = metric switch
        {
            SystemMetric.PrimaryScreenWidth => new(WindowsMetricKind.Pixels, SM.CXScreen),
            SystemMetric.PrimaryScreenHeight => new(WindowsMetricKind.Pixels, SM.CYScreen),
            SystemMetric.VirtualScreenLeft => new(WindowsMetricKind.Pixels, SM.XVirtualScreen),
            SystemMetric.VirtualScreenTop => new(WindowsMetricKind.Pixels, SM.YVirtualScreen),
            SystemMetric.VirtualScreenWidth => new(WindowsMetricKind.Pixels, SM.CXVirtualScreen),
            SystemMetric.VirtualScreenHeight => new(WindowsMetricKind.Pixels, SM.CYVirtualScreen),
            SystemMetric.FullPrimaryScreenWidth => new(WindowsMetricKind.Pixels, SM.CXFullScreen),
            SystemMetric.FullPrimaryScreenHeight => new(WindowsMetricKind.Pixels, SM.CYFullScreen),
            SystemMetric.MaximizedPrimaryScreenWidth => new(WindowsMetricKind.Pixels, SM.CXMaximized),
            SystemMetric.MaximizedPrimaryScreenHeight => new(WindowsMetricKind.Pixels, SM.CYMaximized),
            SystemMetric.DoubleClickWidth => new(WindowsMetricKind.Pixels, SM.CXDoubleClick),
            SystemMetric.DoubleClickHeight => new(WindowsMetricKind.Pixels, SM.CYDoubleClick),
            SystemMetric.MinimumHorizontalDragDistance => new(WindowsMetricKind.Pixels, SM.CXDrag),
            SystemMetric.MinimumVerticalDragDistance => new(WindowsMetricKind.Pixels, SM.CYDrag),
            SystemMetric.SwapButtons => new(WindowsMetricKind.MetricFlag, SM.SwapButton),
            SystemMetric.IsMousePresent => new(WindowsMetricKind.MetricFlag, SM.MousePresent),
            SystemMetric.IsMouseWheelPresent => new(WindowsMetricKind.MetricFlag, SM.MouseWheelPresent),
            SystemMetric.IsPenWindows => new(WindowsMetricKind.MetricFlag, SM.PenWindows),
            SystemMetric.IsTabletPC => new(WindowsMetricKind.MetricFlag, SM.TabletPC),
            SystemMetric.WindowCaptionHeight => new(WindowsMetricKind.Pixels, SM.WindowCaptionHeight),
            SystemMetric.WindowCaptionButtonWidth => new(WindowsMetricKind.Pixels, SM.WindowCaptionButtonWidth),
            SystemMetric.WindowCaptionButtonHeight => new(WindowsMetricKind.Pixels, SM.WindowCaptionButtonHeight),
            SystemMetric.SmallWindowCaptionButtonWidth => new(WindowsMetricKind.Pixels, SM.SmallWindowCaptionButtonWidth),
            SystemMetric.SmallWindowCaptionButtonHeight => new(WindowsMetricKind.Pixels, SM.SmallWindowCaptionButtonHeight),
            SystemMetric.FixedFrameHorizontalBorderHeight => new(WindowsMetricKind.Pixels, SM.FixedFrameHorizontalBorderHeight),
            SystemMetric.FixedFrameVerticalBorderWidth => new(WindowsMetricKind.Pixels, SM.FixedFrameVerticalBorderWidth),
            SystemMetric.ResizeFrameHorizontalBorderHeight => new(WindowsMetricKind.Pixels, SM.ResizeFrameHorizontalBorderHeight),
            SystemMetric.ResizeFrameVerticalBorderWidth => new(WindowsMetricKind.Pixels, SM.ResizeFrameVerticalBorderWidth),
            SystemMetric.ThickHorizontalBorderHeight => new(WindowsMetricKind.Pixels, SM.ThickHorizontalBorderHeight),
            SystemMetric.ThickVerticalBorderWidth => new(WindowsMetricKind.Pixels, SM.ThickVerticalBorderWidth),
            SystemMetric.ThinHorizontalBorderHeight => new(WindowsMetricKind.Pixels, SM.ThinHorizontalBorderHeight),
            SystemMetric.ThinVerticalBorderWidth => new(WindowsMetricKind.Pixels, SM.ThinVerticalBorderWidth),
            SystemMetric.HorizontalScrollBarButtonWidth => new(WindowsMetricKind.Pixels, SM.HorizontalScrollBarButtonWidth),
            SystemMetric.HorizontalScrollBarHeight => new(WindowsMetricKind.Pixels, SM.HorizontalScrollBarHeight),
            SystemMetric.HorizontalScrollBarThumbWidth => new(WindowsMetricKind.Pixels, SM.HorizontalScrollBarThumbWidth),
            SystemMetric.VerticalScrollBarButtonHeight => new(WindowsMetricKind.Pixels, SM.VerticalScrollBarButtonHeight),
            SystemMetric.VerticalScrollBarThumbHeight => new(WindowsMetricKind.Pixels, SM.VerticalScrollBarThumbHeight),
            SystemMetric.VerticalScrollBarWidth => new(WindowsMetricKind.Pixels, SM.VerticalScrollBarWidth),
            _ => GetShellMetricCall(metric),
        };

        return call.Kind != WindowsMetricKind.None;
    }

    /// <summary>Converts the answer of a call to the value of a metric.</summary>
    /// <param name="kind">The kind of the call.</param>
    /// <param name="raw">The answer.</param>
    /// <param name="dpi">The resolution of the system in dots per inch; zero when it is not known.</param>
    /// <returns>The value in the unit the metric names.</returns>
    internal static double ToValue(WindowsMetricKind kind, int raw, int dpi) => kind switch
    {
        WindowsMetricKind.Pixels or WindowsMetricKind.ParameterPixels or WindowsMetricKind.NonClientPixels => ToDeviceIndependent(raw, dpi),
        WindowsMetricKind.MetricFlag or WindowsMetricKind.ParameterBoolean => raw != 0 ? 1 : 0,
        _ => raw,
    };

    /// <summary>Converts pixels to device-independent units as WPF does: relative to the resolution of the system.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="dpi">The resolution of the system in dots per inch; zero when it is not known, in which case the pixels are kept.</param>
    /// <returns>The device-independent units.</returns>
    internal static double ToDeviceIndependent(int pixels, int dpi) => dpi > 0 ? (double)pixels * StandardDpi / dpi : pixels;

    /// <summary>Converts the answer of GetCaretBlinkTime.</summary>
    /// <param name="raw">The answer.</param>
    /// <returns>The time of one blink in milliseconds; zero when the caret does not blink.</returns>
    internal static double ToCaretBlinkTime(uint raw) => raw == NoBlink ? 0 : raw;

    /// <summary>Reads a font of a NONCLIENTMETRICSW structure.</summary>
    /// <param name="metrics">The structure.</param>
    /// <param name="role">The font.</param>
    /// <param name="dpi">The resolution that converts the heights of the fonts to sizes.</param>
    /// <param name="font">The font read from the structure.</param>
    /// <returns>True when the structure is big enough and the font has a name.</returns>
    internal static bool TryReadNonClientFont(ReadOnlySpan<byte> metrics, SystemFontRole role, int dpi, out SystemFontDescription font)
    {
        var offset = role switch
        {
            SystemFontRole.Caption => CaptionFontOffset,
            SystemFontRole.SmallCaption => SmallCaptionFontOffset,
            SystemFontRole.Menu => MenuFontOffset,
            SystemFontRole.Status => StatusFontOffset,
            _ => MessageFontOffset,
        };

        font = default;
        return metrics.Length >= offset + LogFontSize && TryReadLogFont(metrics.Slice(offset, LogFontSize), dpi, out font);
    }

    /// <summary>Reads a LOGFONTW structure.</summary>
    /// <param name="logFont">The structure.</param>
    /// <param name="dpi">The resolution of the system in dots per inch.</param>
    /// <param name="font">The font; the size is the height of the em square in device-independent units, with the integer arithmetic WPF uses.</param>
    /// <returns>True when the structure is big enough and the font has a name.</returns>
    internal static bool TryReadLogFont(ReadOnlySpan<byte> logFont, int dpi, out SystemFontDescription font)
    {
        font = default;
        if (logFont.Length < LogFontSize)
        {
            return false;
        }

        var face = Encoding.Unicode.GetString(logFont.Slice(FaceNameOffset, FaceNameLength * sizeof(char)));
        var end = face.IndexOf('\0', StringComparison.Ordinal);
        face = end >= 0 ? face[..end] : face;
        if (face.Length == 0)
        {
            return false;
        }

        var height = BinaryPrimitives.ReadInt32LittleEndian(logFont);
        var weight = BinaryPrimitives.ReadInt32LittleEndian(logFont[WeightOffset..]);
        font = new(
            face,
            ConvertFontHeight(height, dpi),
            FontWeight.FromOpenTypeWeight(Math.Clamp(weight, 1, FontWeightLimit)),
            logFont[ItalicOffset] != 0 ? FontStyles.Italic : FontStyles.Normal,
            logFont[UnderlineOffset] != 0,
            logFont[StrikeOutOffset] != 0);
        return true;
    }

    /// <summary>Gets the call of a metric that GetSystemMetrics answers with the size of the cursor or of an icon.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The call; the call of SystemParametersInfo for a metric that is not a size.</returns>
    private static WindowsMetricCall GetShellMetricCall(SystemMetric metric) => metric switch
    {
        SystemMetric.CursorWidth => new(WindowsMetricKind.Pixels, SM.CXCursor),
        SystemMetric.CursorHeight => new(WindowsMetricKind.Pixels, SM.CYCursor),
        SystemMetric.IconWidth => new(WindowsMetricKind.Pixels, SM.CXIcon),
        SystemMetric.IconHeight => new(WindowsMetricKind.Pixels, SM.CYIcon),
        SystemMetric.SmallIconWidth => new(WindowsMetricKind.Pixels, SM.CXSmallIcon),
        SystemMetric.SmallIconHeight => new(WindowsMetricKind.Pixels, SM.CYSmallIcon),
        _ => GetNonClientMetricCall(metric),
    };

    /// <summary>Gets the call of a metric that SystemParametersInfo answers.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The call; none for a metric Windows has no call for.</returns>
    private static WindowsMetricCall GetParameterCall(SystemMetric metric) => metric switch
    {
        SystemMetric.WheelScrollLines => new(WindowsMetricKind.ParameterInteger, SPI.GetWheelScrollLines),
        SystemMetric.KeyboardDelay => new(WindowsMetricKind.ParameterInteger, SPI.GetKeyboardDelay),
        SystemMetric.KeyboardSpeed => new(WindowsMetricKind.ParameterInteger, SPI.GetKeyboardSpeed),
        SystemMetric.KeyboardCues => new(WindowsMetricKind.ParameterBoolean, SPI.GetKeyboardCues),
        SystemMetric.MouseHoverTime => new(WindowsMetricKind.ParameterInteger, SPI.GetMouseHoverTime),
        SystemMetric.MouseHoverWidth => new(WindowsMetricKind.ParameterPixels, SPI.GetMouseHoverWidth),
        SystemMetric.MouseHoverHeight => new(WindowsMetricKind.ParameterPixels, SPI.GetMouseHoverHeight),
        SystemMetric.MenuShowDelay => new(WindowsMetricKind.ParameterInteger, SPI.GetMenuShowDelay),
        SystemMetric.CaretWidth => new(WindowsMetricKind.ParameterInteger, SPI.GetCaretWidth),
        SystemMetric.MenuDropAlignment => new(WindowsMetricKind.ParameterBoolean, SPI.GetMenuDropAlignment),
        _ => GetAnimationCall(metric),
    };

    /// <summary>Gets the call of an animation switch that SystemParametersInfo answers.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The call; none for a metric Windows has no call for.</returns>
    private static WindowsMetricCall GetAnimationCall(SystemMetric metric) => metric switch
    {
        SystemMetric.ClientAreaAnimation => new(WindowsMetricKind.ParameterBoolean, SPI.GetClientAreaAnimation),
        SystemMetric.MenuAnimation => new(WindowsMetricKind.ParameterBoolean, SPI.GetMenuAnimation),
        SystemMetric.ToolTipAnimation => new(WindowsMetricKind.ParameterBoolean, SPI.GetToolTipAnimation),
        SystemMetric.ComboBoxAnimation => new(WindowsMetricKind.ParameterBoolean, SPI.GetComboBoxAnimation),
        SystemMetric.MenuFade => new(WindowsMetricKind.ParameterBoolean, SPI.GetMenuFade),
        SystemMetric.ToolTipFade => new(WindowsMetricKind.ParameterBoolean, SPI.GetToolTipFade),
        SystemMetric.SelectionFade => new(WindowsMetricKind.ParameterBoolean, SPI.GetSelectionFade),
        SystemMetric.ListBoxSmoothScrolling => new(WindowsMetricKind.ParameterBoolean, SPI.GetListBoxSmoothScrolling),
        SystemMetric.UIEffects => new(WindowsMetricKind.ParameterBoolean, SPI.GetUIEffects),
        _ => default,
    };

    /// <summary>Converts the height of a logical font as WPF does.</summary>
    /// <param name="height">The height, which Windows gives negative for the height of the em square.</param>
    /// <param name="dpi">The dots per inch the height is converted with; zero when the resolution is not known.</param>
    /// <returns>The size in device-independent units; the fallback size when the resolution is not known.</returns>
    private static double ConvertFontHeight(int height, int dpi)
    {
        // WPF divides whole numbers here, so the size is a whole number of units.
        return dpi <= 0 ? FallbackFontSize : Math.DivRem(Math.Abs(height) * StandardDpi, dpi).Quotient;
    }

    /// <summary>The system metric indices of GetSystemMetrics.</summary>
    internal static class SM
    {
        /// <summary>The index SM_CXSCREEN of GetSystemMetrics.</summary>
        internal const int CXScreen = 0;

        /// <summary>The Win32 system metric index for WindowCaptionHeight.</summary>
        internal const int WindowCaptionHeight = 4;

        /// <summary>The Win32 system metric index for WindowCaptionButtonWidth.</summary>
        internal const int WindowCaptionButtonWidth = 30;

        /// <summary>The Win32 system metric index for WindowCaptionButtonHeight.</summary>
        internal const int WindowCaptionButtonHeight = 31;

        /// <summary>The Win32 system metric index for SmallWindowCaptionButtonWidth.</summary>
        internal const int SmallWindowCaptionButtonWidth = 52;

        /// <summary>The Win32 system metric index for SmallWindowCaptionButtonHeight.</summary>
        internal const int SmallWindowCaptionButtonHeight = 53;

        /// <summary>The Win32 system metric index for FixedFrameHorizontalBorderHeight.</summary>
        internal const int FixedFrameHorizontalBorderHeight = 8;

        /// <summary>The Win32 system metric index for FixedFrameVerticalBorderWidth.</summary>
        internal const int FixedFrameVerticalBorderWidth = 7;

        /// <summary>The Win32 system metric index for ResizeFrameHorizontalBorderHeight.</summary>
        internal const int ResizeFrameHorizontalBorderHeight = 33;

        /// <summary>The Win32 system metric index for ResizeFrameVerticalBorderWidth.</summary>
        internal const int ResizeFrameVerticalBorderWidth = 32;

        /// <summary>The Win32 system metric index for ThickHorizontalBorderHeight.</summary>
        internal const int ThickHorizontalBorderHeight = 46;

        /// <summary>The Win32 system metric index for ThickVerticalBorderWidth.</summary>
        internal const int ThickVerticalBorderWidth = 45;

        /// <summary>The Win32 system metric index for ThinHorizontalBorderHeight.</summary>
        internal const int ThinHorizontalBorderHeight = 6;

        /// <summary>The Win32 system metric index for ThinVerticalBorderWidth.</summary>
        internal const int ThinVerticalBorderWidth = 5;

        /// <summary>The Win32 system metric index for HorizontalScrollBarButtonWidth.</summary>
        internal const int HorizontalScrollBarButtonWidth = 21;

        /// <summary>The Win32 system metric index for HorizontalScrollBarHeight.</summary>
        internal const int HorizontalScrollBarHeight = 3;

        /// <summary>The Win32 system metric index for HorizontalScrollBarThumbWidth.</summary>
        internal const int HorizontalScrollBarThumbWidth = 10;

        /// <summary>The Win32 system metric index for VerticalScrollBarButtonHeight.</summary>
        internal const int VerticalScrollBarButtonHeight = 20;

        /// <summary>The Win32 system metric index for VerticalScrollBarThumbHeight.</summary>
        internal const int VerticalScrollBarThumbHeight = 9;

        /// <summary>The Win32 system metric index for VerticalScrollBarWidth.</summary>
        internal const int VerticalScrollBarWidth = 2;

        /// <summary>The index SM_CYSCREEN of GetSystemMetrics.</summary>
        internal const int CYScreen = 1;

        /// <summary>The index SM_CXICON of GetSystemMetrics.</summary>
        internal const int CXIcon = 11;

        /// <summary>The index SM_CYICON of GetSystemMetrics.</summary>
        internal const int CYIcon = 12;

        /// <summary>The index SM_CXCURSOR of GetSystemMetrics.</summary>
        internal const int CXCursor = 13;

        /// <summary>The index SM_CYCURSOR of GetSystemMetrics.</summary>
        internal const int CYCursor = 14;

        /// <summary>The index SM_CXSMICON of GetSystemMetrics.</summary>
        internal const int CXSmallIcon = 49;

        /// <summary>The index SM_CYSMICON of GetSystemMetrics.</summary>
        internal const int CYSmallIcon = 50;

        /// <summary>The index SM_MOUSEPRESENT of GetSystemMetrics.</summary>
        internal const int MousePresent = 19;

        /// <summary>The index SM_CXFULLSCREEN of GetSystemMetrics.</summary>
        internal const int CXFullScreen = 16;

        /// <summary>The index SM_CYFULLSCREEN of GetSystemMetrics.</summary>
        internal const int CYFullScreen = 17;

        /// <summary>The index SM_SWAPBUTTON of GetSystemMetrics.</summary>
        internal const int SwapButton = 23;

        /// <summary>The index SM_CXDOUBLECLK of GetSystemMetrics.</summary>
        internal const int CXDoubleClick = 36;

        /// <summary>The index SM_CYDOUBLECLK of GetSystemMetrics.</summary>
        internal const int CYDoubleClick = 37;

        /// <summary>The index SM_PENWINDOWS of GetSystemMetrics.</summary>
        internal const int PenWindows = 41;

        /// <summary>The index SM_CXMAXIMIZED of GetSystemMetrics.</summary>
        internal const int CXMaximized = 61;

        /// <summary>The index SM_CYMAXIMIZED of GetSystemMetrics.</summary>
        internal const int CYMaximized = 62;

        /// <summary>The index SM_CXDRAG of GetSystemMetrics.</summary>
        internal const int CXDrag = 68;

        /// <summary>The index SM_CYDRAG of GetSystemMetrics.</summary>
        internal const int CYDrag = 69;

        /// <summary>The index SM_MOUSEWHEELPRESENT of GetSystemMetrics.</summary>
        internal const int MouseWheelPresent = 75;

        /// <summary>The index SM_XVIRTUALSCREEN of GetSystemMetrics.</summary>
        internal const int XVirtualScreen = 76;

        /// <summary>The index SM_YVIRTUALSCREEN of GetSystemMetrics.</summary>
        internal const int YVirtualScreen = 77;

        /// <summary>The index SM_CXVIRTUALSCREEN of GetSystemMetrics.</summary>
        internal const int CXVirtualScreen = 78;

        /// <summary>The index SM_CYVIRTUALSCREEN of GetSystemMetrics.</summary>
        internal const int CYVirtualScreen = 79;

        /// <summary>The index SM_TABLETPC of GetSystemMetrics.</summary>
        internal const int TabletPC = 86;
    }

    /// <summary>The actions of SystemParametersInfo that read a setting.</summary>
    internal static class SPI
    {
        /// <summary>The action SPI_GETKEYBOARDSPEED of SystemParametersInfo.</summary>
        internal const uint GetKeyboardSpeed = 0x000A;

        /// <summary>The action SPI_GETKEYBOARDDELAY of SystemParametersInfo.</summary>
        internal const uint GetKeyboardDelay = 0x0016;

        /// <summary>The action SPI_GETKEYBOARDCUES of SystemParametersInfo.</summary>
        internal const uint GetKeyboardCues = 0x100A;

        /// <summary>The action SPI_GETMENUDROPALIGNMENT of SystemParametersInfo.</summary>
        internal const uint GetMenuDropAlignment = 0x001B;

        /// <summary>The action SPI_GETICONTITLELOGFONT of SystemParametersInfo.</summary>
        internal const uint GetIconTitleLogFont = 0x001F;

        /// <summary>The action SPI_GETWORKAREA of SystemParametersInfo.</summary>
        internal const uint GetWorkArea = 0x0030;

        /// <summary>The action SPI_GETNONCLIENTMETRICS of SystemParametersInfo.</summary>
        internal const uint GetNonClientMetrics = 0x0029;

        /// <summary>The action SPI_GETANIMATION of SystemParametersInfo.</summary>
        internal const uint GetAnimation = 0x0048;

        /// <summary>The action SPI_GETMOUSEHOVERWIDTH of SystemParametersInfo.</summary>
        internal const uint GetMouseHoverWidth = 0x0062;

        /// <summary>The action SPI_GETMOUSEHOVERHEIGHT of SystemParametersInfo.</summary>
        internal const uint GetMouseHoverHeight = 0x0064;

        /// <summary>The action SPI_GETMOUSEHOVERTIME of SystemParametersInfo.</summary>
        internal const uint GetMouseHoverTime = 0x0066;

        /// <summary>The action SPI_GETWHEELSCROLLLINES of SystemParametersInfo.</summary>
        internal const uint GetWheelScrollLines = 0x0068;

        /// <summary>The action SPI_GETMENUSHOWDELAY of SystemParametersInfo.</summary>
        internal const uint GetMenuShowDelay = 0x006A;

        /// <summary>The action SPI_GETMENUANIMATION of SystemParametersInfo.</summary>
        internal const uint GetMenuAnimation = 0x1002;

        /// <summary>The action SPI_GETCOMBOBOXANIMATION of SystemParametersInfo.</summary>
        internal const uint GetComboBoxAnimation = 0x1004;

        /// <summary>The action SPI_GETLISTBOXSMOOTHSCROLLING of SystemParametersInfo.</summary>
        internal const uint GetListBoxSmoothScrolling = 0x1006;

        /// <summary>The action SPI_GETMENUFADE of SystemParametersInfo.</summary>
        internal const uint GetMenuFade = 0x1012;

        /// <summary>The action SPI_GETSELECTIONFADE of SystemParametersInfo.</summary>
        internal const uint GetSelectionFade = 0x1014;

        /// <summary>The action SPI_GETTOOLTIPANIMATION of SystemParametersInfo.</summary>
        internal const uint GetToolTipAnimation = 0x1016;

        /// <summary>The action SPI_GETTOOLTIPFADE of SystemParametersInfo.</summary>
        internal const uint GetToolTipFade = 0x1018;

        /// <summary>The action SPI_GETUIEFFECTS of SystemParametersInfo.</summary>
        internal const uint GetUIEffects = 0x103E;

        /// <summary>The action SPI_GETCLIENTAREAANIMATION of SystemParametersInfo.</summary>
        internal const uint GetClientAreaAnimation = 0x1042;

        /// <summary>The action SPI_GETCARETWIDTH of SystemParametersInfo.</summary>
        internal const uint GetCaretWidth = 0x2006;
    }
}
