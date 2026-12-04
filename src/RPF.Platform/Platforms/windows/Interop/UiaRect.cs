// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the <c>UiaRect</c> of UI Automation: the left and top edge and the width and height, in screen pixels.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct UiaRect
{
    /// <summary>Gets or sets the left edge.</summary>
    internal double Left { get; set; }

    /// <summary>Gets or sets the top edge.</summary>
    internal double Top { get; set; }

    /// <summary>Gets or sets the width.</summary>
    internal double Width { get; set; }

    /// <summary>Gets or sets the height.</summary>
    internal double Height { get; set; }
}
