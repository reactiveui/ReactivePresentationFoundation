// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Supplies the GTK directory-reader library name in the focused fixture.</summary>
internal static partial class NativeMethods
{
    /// <summary>The GLib runtime library.</summary>
    private const string GLib = "libglib-2.0.so.0";

    /// <summary>The GTK runtime library.</summary>
    private const string Gtk = "libgtk-3.so.0";

    /// <summary>The GObject runtime library.</summary>
    private const string GObject = "libgobject-2.0.so.0";
}
