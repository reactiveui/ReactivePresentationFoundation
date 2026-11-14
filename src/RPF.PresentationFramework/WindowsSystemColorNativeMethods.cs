// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;

namespace System.Windows;

/// <summary>Reads the same Win32 colors and WinRT accent shades used by WPF.</summary>
internal static partial class WindowsSystemColorNativeMethods
{
    /// <summary>The HRESULT for a thread already initialized with another apartment model.</summary>
    private const int ChangedApartmentMode = unchecked((int)0x80010106);

    /// <summary>Native SystemColorIndex values.</summary>
    private enum SystemColorIndex
    {
        /// <summary>The ScrollBarColor slot.</summary>
        ScrollBarColor = 0,

        /// <summary>The DesktopColor slot.</summary>
        DesktopColor = 1,

        /// <summary>The ActiveCaptionColor slot.</summary>
        ActiveCaptionColor = 2,

        /// <summary>The InactiveCaptionColor slot.</summary>
        InactiveCaptionColor = 3,

        /// <summary>The MenuColor slot.</summary>
        MenuColor = 4,

        /// <summary>The WindowColor slot.</summary>
        WindowColor = 5,

        /// <summary>The WindowFrameColor slot.</summary>
        WindowFrameColor = 6,

        /// <summary>The MenuTextColor slot.</summary>
        MenuTextColor = 7,

        /// <summary>The WindowTextColor slot.</summary>
        WindowTextColor = 8,

        /// <summary>The ActiveCaptionTextColor slot.</summary>
        ActiveCaptionTextColor = 9,

        /// <summary>The ActiveBorderColor slot.</summary>
        ActiveBorderColor = 10,

        /// <summary>The InactiveBorderColor slot.</summary>
        InactiveBorderColor = 11,

        /// <summary>The AppWorkspaceColor slot.</summary>
        AppWorkspaceColor = 12,

        /// <summary>The HighlightColor slot.</summary>
        HighlightColor = 13,

        /// <summary>The HighlightTextColor slot.</summary>
        HighlightTextColor = 14,

        /// <summary>The ControlColor slot.</summary>
        ControlColor = 15,

        /// <summary>The ControlDarkColor slot.</summary>
        ControlDarkColor = 16,

        /// <summary>The GrayTextColor slot.</summary>
        GrayTextColor = 17,

        /// <summary>The ControlTextColor slot.</summary>
        ControlTextColor = 18,

        /// <summary>The InactiveCaptionTextColor slot.</summary>
        InactiveCaptionTextColor = 19,

        /// <summary>The ControlLightLightColor slot.</summary>
        ControlLightLightColor = 20,

        /// <summary>The ControlDarkDarkColor slot.</summary>
        ControlDarkDarkColor = 21,

        /// <summary>The ControlLightColor slot.</summary>
        ControlLightColor = 22,

        /// <summary>The InfoTextColor slot.</summary>
        InfoTextColor = 23,

        /// <summary>The InfoColor slot.</summary>
        InfoColor = 24,

        /// <summary>The HotTrackColor slot.</summary>
        HotTrackColor = 26,

        /// <summary>The GradientActiveCaptionColor slot.</summary>
        GradientActiveCaptionColor = 27,

        /// <summary>The GradientInactiveCaptionColor slot.</summary>
        GradientInactiveCaptionColor = 28,

        /// <summary>The MenuHighlightColor slot.</summary>
        MenuHighlightColor = 29,

        /// <summary>The MenuBarColor slot.</summary>
        MenuBarColor = 30,

        /// <summary>An unsupported slot.</summary>
        Unknown = -1,
    }

    /// <summary>Native AccentColorType values.</summary>
    private enum AccentColorType
    {
        /// <summary>The AccentColorDark3 slot.</summary>
        AccentColorDark3 = 2,

        /// <summary>The AccentColorDark2 slot.</summary>
        AccentColorDark2 = 3,

        /// <summary>The AccentColorDark1 slot.</summary>
        AccentColorDark1 = 4,

        /// <summary>The AccentColor slot.</summary>
        AccentColor = 5,

        /// <summary>The AccentColorLight1 slot.</summary>
        AccentColorLight1 = 6,

        /// <summary>The AccentColorLight2 slot.</summary>
        AccentColorLight2 = 7,

        /// <summary>The AccentColorLight3 slot.</summary>
        AccentColorLight3 = 8,

        /// <summary>An unsupported slot.</summary>
        Unknown = -1,
    }

    /// <summary>Reads one Windows palette slot.</summary>
    /// <param name="name">The color name.</param>
    /// <param name="color">The color.</param>
    /// <returns>Whether Windows supplies the slot.</returns>
    [SupportedOSPlatform("windows")]
    internal static bool TryGetColor(string name, out Color color)
    {
        var index = name switch
        {
            "ScrollBarColor" => SystemColorIndex.ScrollBarColor,
            "DesktopColor" => SystemColorIndex.DesktopColor,
            "ActiveCaptionColor" => SystemColorIndex.ActiveCaptionColor,
            "InactiveCaptionColor" => SystemColorIndex.InactiveCaptionColor,
            "MenuColor" => SystemColorIndex.MenuColor,
            "WindowColor" => SystemColorIndex.WindowColor,
            "WindowFrameColor" => SystemColorIndex.WindowFrameColor,
            "MenuTextColor" => SystemColorIndex.MenuTextColor,
            "WindowTextColor" => SystemColorIndex.WindowTextColor,
            "ActiveCaptionTextColor" => SystemColorIndex.ActiveCaptionTextColor,
            "ActiveBorderColor" => SystemColorIndex.ActiveBorderColor,
            "InactiveBorderColor" => SystemColorIndex.InactiveBorderColor,
            "AppWorkspaceColor" => SystemColorIndex.AppWorkspaceColor,
            "HighlightColor" => SystemColorIndex.HighlightColor,
            "HighlightTextColor" => SystemColorIndex.HighlightTextColor,
            "ControlColor" => SystemColorIndex.ControlColor,
            "ControlDarkColor" => SystemColorIndex.ControlDarkColor,
            "GrayTextColor" => SystemColorIndex.GrayTextColor,
            "ControlTextColor" => SystemColorIndex.ControlTextColor,
            "InactiveCaptionTextColor" => SystemColorIndex.InactiveCaptionTextColor,
            "ControlLightLightColor" => SystemColorIndex.ControlLightLightColor,
            "ControlDarkDarkColor" => SystemColorIndex.ControlDarkDarkColor,
            "ControlLightColor" => SystemColorIndex.ControlLightColor,
            "InfoTextColor" => SystemColorIndex.InfoTextColor,
            "InfoColor" => SystemColorIndex.InfoColor,
            "HotTrackColor" => SystemColorIndex.HotTrackColor,
            "GradientActiveCaptionColor" => SystemColorIndex.GradientActiveCaptionColor,
            "GradientInactiveCaptionColor" => SystemColorIndex.GradientInactiveCaptionColor,
            "MenuHighlightColor" => SystemColorIndex.MenuHighlightColor,
            "MenuBarColor" => SystemColorIndex.MenuBarColor,
            _ => SystemColorIndex.Unknown,
        };
        if (index >= 0)
        {
            var rgb = NativeMethods.GetSysColor((int)index);
            color = Color.FromRgb((byte)rgb, (byte)(rgb >> 8), (byte)(rgb >> 16));
            return true;
        }

        var accent = name switch
        {
            "AccentColorDark3" => AccentColorType.AccentColorDark3,
            "AccentColorDark2" => AccentColorType.AccentColorDark2,
            "AccentColorDark1" => AccentColorType.AccentColorDark1,
            "AccentColor" => AccentColorType.AccentColor,
            "AccentColorLight1" => AccentColorType.AccentColorLight1,
            "AccentColorLight2" => AccentColorType.AccentColorLight2,
            "AccentColorLight3" => AccentColorType.AccentColorLight3,
            _ => AccentColorType.Unknown,
        };
        color = default;
        return accent >= 0 && TryGetAccent((int)accent, out color);
    }

    /// <summary>Reads UISettings3 through its native ABI, without runtime COM-generated code.</summary>
    /// <param name="kind">The UIColorType value.</param>
    /// <param name="color">The returned Windows.UI.Color.</param>
    /// <returns>Whether activation and the query succeeded.</returns>
    [SupportedOSPlatform("windows")]
    private static unsafe bool TryGetAccent(int kind, out Color color)
    {
        color = default;
        var initialized = NativeMethods.RoInitialize(1);
        if (initialized == ChangedApartmentMode)
        {
            initialized = NativeMethods.RoInitialize(0);
        }

        nint name = 0;
        nint instance = 0;
        nint settings = 0;
        try
        {
            const string runtimeClass = "Windows.UI.ViewManagement.UISettings";
            fixed (char* chars = runtimeClass)
            {
                if (NativeMethods.WindowsCreateString(chars, runtimeClass.Length, out name) < 0 ||
                    NativeMethods.RoActivateInstance(name, out instance) < 0)
                {
                    return false;
                }
            }

            var identity = new Guid("03021BE4-5254-4781-8194-5168F7D06D7B");
            var table = *(nint**)instance;
            if (((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)table[0])(instance, &identity, &settings) < 0)
            {
                return false;
            }

            uint value = 0;
            table = *(nint**)settings;
            if (((delegate* unmanaged[Stdcall]<nint, int, uint*, int>)table[6])(settings, kind, &value) < 0)
            {
                return false;
            }

            color = Color.FromArgb((byte)value, (byte)(value >> 8), (byte)(value >> 16), (byte)(value >> 24));
            return true;
        }
        finally
        {
            Release(settings);
            Release(instance);
            if (name != 0)
            {
                _ = NativeMethods.WindowsDeleteString(name);
            }

            if (initialized >= 0)
            {
                NativeMethods.RoUninitialize();
            }
        }
    }

    /// <summary>Releases a native COM reference if present.</summary>
    /// <param name="instance">The interface reference.</param>
    private static unsafe void Release(nint instance)
    {
        if (instance == 0)
        {
            return;
        }

        _ = ((delegate* unmanaged[Stdcall]<nint, uint>)(*(nint**)instance)[2])(instance);
    }

    /// <summary>Contains only operating-system imports.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads a Win32 COLORREF.</summary>
        /// <param name="index">The COLOR index.</param>
        /// <returns>The COLORREF.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial uint GetSysColor(int index);

        /// <summary>Initializes the Windows Runtime for this thread.</summary>
        /// <param name="kind">The apartment kind.</param>
        /// <returns>The HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("combase.dll")]
        internal static partial int RoInitialize(uint kind);

        /// <summary>Balances successful Windows Runtime initialization.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("combase.dll")]
        internal static partial void RoUninitialize();

        /// <summary>Creates a Windows Runtime string.</summary>
        /// <param name="value">The characters.</param>
        /// <param name="length">The character count.</param>
        /// <param name="result">The string handle.</param>
        /// <returns>The HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("combase.dll")]
        internal static unsafe partial int WindowsCreateString(char* value, int length, out nint result);

        /// <summary>Releases a Windows Runtime string.</summary>
        /// <param name="value">The string handle.</param>
        /// <returns>The HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("combase.dll")]
        internal static partial int WindowsDeleteString(nint value);

        /// <summary>Activates the UISettings runtime class.</summary>
        /// <param name="name">The runtime class name.</param>
        /// <param name="instance">The inspectable instance.</param>
        /// <returns>The HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("combase.dll")]
        internal static partial int RoActivateInstance(nint name, out nint instance);
    }
}
