// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.GtkInterop;

/// <summary>Provides GTK 3 theme-color ABI calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Creates an unmapped top-level widget for theme resolution.</summary>
    /// <param name="type">The window kind.</param>
    /// <returns>The owned GTK widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_new")]
    internal static partial nint CreateWindow(int type);

    /// <summary>Gets a widget's borrowed style context.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The style context.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_style_context")]
    internal static partial nint GetStyleContext(nint widget);

    /// <summary>Resolves an optional symbolic theme color.</summary>
    /// <param name="context">The style context.</param>
    /// <param name="name">The symbolic color name.</param>
    /// <param name="color">The resolved normalized channels.</param>
    /// <returns>Nonzero when the theme defines the color.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_style_context_lookup_color", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int LookupColor(nint context, string name, out Rgba color);

    /// <summary>The native GdkRGBA layout.</summary>
    /// <param name="Red">The red channel.</param>
    /// <param name="Green">The green channel.</param>
    /// <param name="Blue">The blue channel.</param>
    /// <param name="Alpha">The alpha channel.</param>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Rgba(double Red, double Green, double Blue, double Alpha);
}
