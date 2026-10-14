// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust;

/// <summary>Defines the fixed-width version-one native screen geometry packet.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeWindowGeometry
{
    /// <summary>Gets or sets the Version packet value.</summary>
    internal uint Version { get; set; }

    /// <summary>Gets or sets the Reserved packet value.</summary>
    internal uint Reserved { get; set; }

    /// <summary>Gets or sets the ClientX packet value.</summary>
    internal double ClientX { get; set; }

    /// <summary>Gets or sets the ClientY packet value.</summary>
    internal double ClientY { get; set; }

    /// <summary>Gets or sets the ClientWidth packet value.</summary>
    internal double ClientWidth { get; set; }

    /// <summary>Gets or sets the ClientHeight packet value.</summary>
    internal double ClientHeight { get; set; }

    /// <summary>Gets or sets the WorkX packet value.</summary>
    internal double WorkX { get; set; }

    /// <summary>Gets or sets the WorkY packet value.</summary>
    internal double WorkY { get; set; }

    /// <summary>Gets or sets the WorkWidth packet value.</summary>
    internal double WorkWidth { get; set; }

    /// <summary>Gets or sets the WorkHeight packet value.</summary>
    internal double WorkHeight { get; set; }

    /// <summary>Gets or sets the Scale packet value.</summary>
    internal double Scale { get; set; }
}
