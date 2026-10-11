// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>The <c>UiaPoint</c> of the UI Automation headers: a point with floating point coordinates, which a method receives by value.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct UiaPoint
{
    /// <summary>Gets or sets the horizontal position.</summary>
    internal double X { get; set; }

    /// <summary>Gets or sets the vertical position.</summary>
    internal double Y { get; set; }
}
