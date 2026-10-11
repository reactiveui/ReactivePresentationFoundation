// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>WNDCLASSEXW</c> in its documented member order.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct WndClassEx
{
    /// <summary>Gets or sets the structure size in bytes.</summary>
    internal uint Size { get; set; }

    /// <summary>Gets or sets the class style flags.</summary>
    internal uint Style { get; set; }

    /// <summary>Gets or sets the window procedure.</summary>
    internal nint WindowProcedure { get; set; }

    /// <summary>Gets or sets the extra class bytes.</summary>
    internal int ClassExtra { get; set; }

    /// <summary>Gets or sets the extra window bytes.</summary>
    internal int WindowExtra { get; set; }

    /// <summary>Gets or sets the module instance.</summary>
    internal nint Instance { get; set; }

    /// <summary>Gets or sets the large icon.</summary>
    internal nint Icon { get; set; }

    /// <summary>Gets or sets the class cursor.</summary>
    internal nint Cursor { get; set; }

    /// <summary>Gets or sets the background brush.</summary>
    internal nint Background { get; set; }

    /// <summary>Gets or sets the menu resource name.</summary>
    internal nint MenuName { get; set; }

    /// <summary>Gets or sets the pointer to the class name.</summary>
    internal nint ClassName { get; set; }

    /// <summary>Gets or sets the small icon.</summary>
    internal nint SmallIcon { get; set; }
}
