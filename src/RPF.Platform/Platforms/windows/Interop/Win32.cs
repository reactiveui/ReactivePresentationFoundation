// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Win32 constants, with values from the Windows SDK 10.0.26100 headers.</summary>
internal static class Win32
{
    /// <summary>The WM_SYSCOLORCHANGE constant.</summary>
    internal const uint WmSysColorChange = 0x0015;

    /// <summary>The WM_SETTINGCHANGE constant.</summary>
    internal const uint WmSettingChange = 0x001A;

    /// <summary>The WM_THEMECHANGED constant.</summary>
    internal const uint WmThemeChanged = 0x031A;

    /// <summary>The WM_DISPLAYCHANGE constant.</summary>
    internal const uint WmDisplayChange = 0x007E;

    /// <summary>The WM_INPUTLANGCHANGE constant.</summary>
    internal const uint WmInputLangChange = 0x0051;

    /// <summary>The WM_DWMCOLORIZATIONCOLORCHANGED constant.</summary>
    internal const uint WmDwmColorizationColorChanged = 0x0320;

    /// <summary>The WM_SIZE constant.</summary>
    internal const uint WmSize = 0x0005;

    /// <summary>The WM_ACTIVATE constant.</summary>
    internal const uint WmActivate = 0x0006;

    /// <summary>The WM_PAINT constant.</summary>
    internal const uint WmPaint = 0x000F;

    /// <summary>The WM_CLOSE constant.</summary>
    internal const uint WmClose = 0x0010;

    /// <summary>The WM_QUERYENDSESSION constant.</summary>
    internal const uint WmQueryEndSession = 0x0011;

    /// <summary>The ENDSESSION_LOGOFF bit of the parameter of WM_QUERYENDSESSION.</summary>
    internal const nuint EndSessionLogoff = 0x80000000;

    /// <summary>The WM_GETMINMAXINFO constant.</summary>
    internal const uint WmGetMinMaxInfo = 0x0024;

    /// <summary>The WM_ERASEBKGND constant.</summary>
    internal const uint WmEraseBackground = 0x0014;

    /// <summary>The WM_SETCURSOR constant.</summary>
    internal const uint WmSetCursor = 0x0020;

    /// <summary>The WM_MOUSEACTIVATE constant.</summary>
    internal const uint WmMouseActivate = 0x0021;

    /// <summary>The WM_SETICON constant.</summary>
    internal const uint WmSetIcon = 0x0080;

    /// <summary>The WM_KEYDOWN constant.</summary>
    internal const uint WmKeyDown = 0x0100;

    /// <summary>The WM_KEYUP constant.</summary>
    internal const uint WmKeyUp = 0x0101;

    /// <summary>The WM_CHAR constant.</summary>
    internal const uint WmChar = 0x0102;

    /// <summary>The WM_DEADCHAR constant.</summary>
    internal const uint WmDeadChar = 0x0103;

    /// <summary>The WM_SYSKEYDOWN constant.</summary>
    internal const uint WmSysKeyDown = 0x0104;

    /// <summary>The WM_SYSKEYUP constant.</summary>
    internal const uint WmSysKeyUp = 0x0105;

    /// <summary>The WM_MOUSEMOVE constant.</summary>
    internal const uint WmMouseMove = 0x0200;

    /// <summary>The WM_LBUTTONDOWN constant.</summary>
    internal const uint WmLeftButtonDown = 0x0201;

    /// <summary>The WM_LBUTTONUP constant.</summary>
    internal const uint WmLeftButtonUp = 0x0202;

    /// <summary>The WM_RBUTTONDOWN constant.</summary>
    internal const uint WmRightButtonDown = 0x0204;

    /// <summary>The WM_RBUTTONUP constant.</summary>
    internal const uint WmRightButtonUp = 0x0205;

    /// <summary>The WM_MBUTTONDOWN constant.</summary>
    internal const uint WmMiddleButtonDown = 0x0207;

    /// <summary>The WM_MBUTTONUP constant.</summary>
    internal const uint WmMiddleButtonUp = 0x0208;

    /// <summary>The WM_XBUTTONDOWN constant.</summary>
    internal const uint WmExtraButtonDown = 0x020B;

    /// <summary>The WM_XBUTTONUP constant.</summary>
    internal const uint WmExtraButtonUp = 0x020C;

    /// <summary>The WM_MOUSEWHEEL constant.</summary>
    internal const uint WmMouseWheel = 0x020A;

    /// <summary>The WM_MOUSEHWHEEL constant.</summary>
    internal const uint WmMouseHorizontalWheel = 0x020E;

    /// <summary>The WM_CAPTURECHANGED constant.</summary>
    internal const uint WmCaptureChanged = 0x0215;

    /// <summary>The WM_POINTERUPDATE constant.</summary>
    internal const uint WmPointerUpdate = 0x0245;

    /// <summary>The WM_POINTERDOWN constant.</summary>
    internal const uint WmPointerDown = 0x0246;

    /// <summary>The WM_POINTERUP constant.</summary>
    internal const uint WmPointerUp = 0x0247;

    /// <summary>The WM_POINTERENTER constant.</summary>
    internal const uint WmPointerEnter = 0x0249;

    /// <summary>The WM_POINTERLEAVE constant.</summary>
    internal const uint WmPointerLeave = 0x024A;

    /// <summary>The WM_POINTERCAPTURECHANGED constant.</summary>
    internal const uint WmPointerCaptureChanged = 0x024C;

    /// <summary>The WM_MOUSELEAVE constant.</summary>
    internal const uint WmMouseLeave = 0x02A3;

    /// <summary>The WM_DPICHANGED constant.</summary>
    internal const uint WmDpiChanged = 0x02E0;

    /// <summary>The WM_NCCREATE constant.</summary>
    internal const uint WmNonClientCreate = 0x0081;

    /// <summary>The WM_NCDESTROY constant.</summary>
    internal const uint WmNonClientDestroy = 0x0082;

    /// <summary>WS_OVERLAPPEDWINDOW: caption, system menu, sizing frame and both caption buttons.</summary>
    internal const uint OverlappedWindow = 0x00CF0000;

    /// <summary>The WS_POPUP constant.</summary>
    internal const uint Popup = 0x80000000;

    /// <summary>The WS_EX_TOPMOST constant.</summary>
    internal const uint ExTopmost = 0x00000008;

    /// <summary>The WS_EX_TOOLWINDOW constant.</summary>
    internal const uint ExToolWindow = 0x00000080;

    /// <summary>The WS_EX_NOACTIVATE constant.</summary>
    internal const uint ExNoActivate = 0x08000000;

    /// <summary>CS_HREDRAW | CS_VREDRAW | CS_DBLCLKS: redraw on resize and report double clicks.</summary>
    internal const uint ClassStyle = 0x0001 | 0x0002 | 0x0008;

    /// <summary>CW_USEDEFAULT as an int.</summary>
    internal const int UseDefault = unchecked((int)0x80000000);

    /// <summary>The SW_SHOWNORMAL constant.</summary>
    internal const int ShowNormal = 1;

    /// <summary>The SW_SHOWNOACTIVATE constant.</summary>
    internal const int ShowNoActivate = 4;

    /// <summary>The SWP_NOSIZE constant.</summary>
    internal const uint SwpNoSize = 0x0001;

    /// <summary>The SWP_NOMOVE constant.</summary>
    internal const uint SwpNoMove = 0x0002;

    /// <summary>The SWP_NOZORDER constant.</summary>
    internal const uint SwpNoZOrder = 0x0004;

    /// <summary>The SWP_NOACTIVATE constant.</summary>
    internal const uint SwpNoActivate = 0x0010;

    /// <summary>The HWND_TOPMOST constant.</summary>
    internal const nint HwndTopmost = -1;

    /// <summary>The HWND_NOTOPMOST constant.</summary>
    internal const nint HwndNoTopmost = -2;

    /// <summary>The PM_REMOVE constant.</summary>
    internal const uint RemoveMessage = 0x0001;

    /// <summary>The MA_NOACTIVATE constant.</summary>
    internal const nint MouseNoActivate = 3;

    /// <summary>The WA_INACTIVE constant.</summary>
    internal const nuint ActivateInactive = 0;

    /// <summary>The wheel delta for one notch (WHEEL_DELTA).</summary>
    internal const int WheelDelta = 120;

    /// <summary>The TME_LEAVE constant.</summary>
    internal const uint TrackLeave = 0x00000002;

    /// <summary>IDC_ARROW as a resource id.</summary>
    internal const nint CursorArrow = 32_512;

    /// <summary>The MONITOR_DEFAULTTONEAREST constant.</summary>
    internal const uint MonitorNearest = 2;

    /// <summary>The USER_DEFAULT_SCREEN_DPI constant.</summary>
    internal const double DefaultDpi = 96.0;

    /// <summary>The DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 constant.</summary>
    internal const nint PerMonitorAwareV2 = -4;

    /// <summary>The BI_RGB constant.</summary>
    internal const uint BiRgb = 0;

    /// <summary>The DIB_RGB_COLORS constant.</summary>
    internal const uint DibRgbColors = 0;

    /// <summary>The SRCCOPY constant.</summary>
    internal const uint SrcCopy = 0x00CC0020;

    /// <summary>The MAPVK_VSC_TO_VK_EX constant.</summary>
    internal const uint MapScanCodeToVirtualKeyEx = 3;

    /// <summary>The ICON_SMALL constant.</summary>
    internal const nuint IconSmall = 0;

    /// <summary>The ICON_BIG constant.</summary>
    internal const nuint IconBig = 1;

    /// <summary>The CF_UNICODETEXT constant.</summary>
    internal const uint ClipboardUnicodeText = 13;

    /// <summary>The CF_DIB constant.</summary>
    internal const uint ClipboardDib = 8;

    /// <summary>The CF_HDROP constant.</summary>
    internal const uint ClipboardHDrop = 15;

    /// <summary>The CF_DIBV5 constant.</summary>
    internal const uint ClipboardDibV5 = 17;

    /// <summary>The GMEM_MOVEABLE constant.</summary>
    internal const uint GlobalMoveable = 0x0002;

    /// <summary>The virtual key for Shift.</summary>
    internal const int VkShift = 0x10;

    /// <summary>The virtual key for Control.</summary>
    internal const int VkControl = 0x11;

    /// <summary>The virtual key for Alt.</summary>
    internal const int VkMenu = 0x12;

    /// <summary>The virtual key for the left Windows key.</summary>
    internal const int VkLeftWindows = 0x5B;

    /// <summary>The virtual key for the right Windows key.</summary>
    internal const int VkRightWindows = 0x5C;
}
